#region copyright
// This file is part of Dual Monitor Tools which is a set of tools to assist
// users with multiple monitor setups.
// Copyright (C) 2026  Benjamin DAVOULT
// 
// Dual Monitor Tools is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.
#endregion

namespace DMT.Modules.Cursor
{
	using System;
	using System.Drawing;
	using System.Linq;
	using System.Runtime.InteropServices;
	using System.Windows.Forms;

	using DMT.Library.Environment;
	using DMT.Library.GuiUtils;
	using DMT.Library.PInvoke;

	/// <summary>
	/// While someone is controlling this computer with Parsec, keeps the pointer on the screen that they can see.
	/// Everything here runs on the hooks thread, except where noted.
	/// </summary>
	class RemotePointerGuard : NativeWindow
	{
		static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);
		static readonly uint HeaderSize = (uint)Marshal.SizeOf<NativeMethods.RAWINPUTHEADER>();

		readonly RemotePointerTracker _tracker = new RemotePointerTracker();
		readonly Action<string> _log;

		// The device that Parsec's movements come from. Windows gives none for the ones made by a program.
		IntPtr _remoteDevice = IntPtr.Zero;

		/// <param name="log">Used to record when the pointer had to be brought back</param>
		public RemotePointerGuard(Action<string> log)
		{
			_log = log;
			CreateHandle(new CreateParams { Parent = HWND_MESSAGE });
		}

		/// <summary>
		/// Gets a value indicating whether someone is connected (and we are looking after their pointer)
		/// </summary>
		public bool Active { get; private set; }

		public void SetActive(bool active)
		{
			if (active == Active)
			{
				return;
			}

			_tracker.Forget();
			_remoteDevice = IntPtr.Zero;

			// only listen while it's needed, as we get a message for every movement
			NativeMethods.RAWINPUTDEVICE device = new NativeMethods.RAWINPUTDEVICE
			{
				usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC,
				usUsage = NativeMethods.HID_USAGE_GENERIC_MOUSE,
				dwFlags = active ? NativeMethods.RIDEV_INPUTSINK : NativeMethods.RIDEV_REMOVE,
				hwndTarget = active ? Handle : IntPtr.Zero
			};
			bool registered = NativeMethods.RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf<NativeMethods.RAWINPUTDEVICE>());
			_log(active
				? "Parsec session started" + (registered ? string.Empty : ", but unable to listen to the mouse")
				: "Parsec session ended");
			Active = active;
		}

		/// <summary>
		/// The screens have changed, so what we know about them is out of date
		/// </summary>
		public void ScreensChanged()
		{
			_tracker.Forget();
		}

		/// <summary>
		/// Checks if a movement seen by the mouse hook was made by the remote mouse
		/// </summary>
		public bool IsRemote(uint hookFlags)
		{
			return Active && ((hookFlags & NativeMethods.LLMHF_INJECTED) != 0 || _remoteDevice != IntPtr.Zero);
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == NativeMethods.WM_INPUT && Active)
			{
				uint size = (uint)Marshal.SizeOf<NativeMethods.RAWINPUTMOUSE>();
				NativeMethods.RAWINPUTMOUSE input;
				uint read = NativeMethods.GetRawInputData(m.LParam, NativeMethods.RID_INPUT, out input, ref size, HeaderSize);
				if (read != uint.MaxValue && read > 0 && input.header.dwType == NativeMethods.RIM_TYPEMOUSE)
				{
					OnMouse(input);
				}
			}

			base.WndProc(ref m);
		}

		void OnMouse(NativeMethods.RAWINPUTMOUSE input)
		{
			if ((input.usFlags & NativeMethods.MOUSE_MOVE_ABSOLUTE) != 0)
			{
				_remoteDevice = input.header.hDevice;
				Rectangle area = (input.usFlags & NativeMethods.MOUSE_VIRTUAL_DESKTOP) != 0
					? ScreenHelper.GetVitrualDesktopRect()
					: Monitor.AllMonitors.PrimaryMonitor.Bounds;
				_tracker.MovedTo(RemotePointerTracker.FromNormalised(input.lLastX, input.lLastY, area), Monitor.AllMonitors.Select(m => m.Bounds));
				return;
			}

			if (input.lLastX == 0 && input.lLastY == 0)
			{
				// just a button or the wheel
				return;
			}

			if (input.header.hDevice != _remoteDevice)
			{
				_tracker.MovedLocally();
				return;
			}

			NativeMethods.POINT cursor;
			Point result;
			if (NativeMethods.GetCursorPos(out cursor) &&
				_tracker.MovedBy(new Point(cursor.x, cursor.y), Monitor.AllMonitors.PrimaryMonitor.Bounds, out result))
			{
				MoveTo(new Point(cursor.x, cursor.y), result);
			}
		}

		void MoveTo(Point from, Point to)
		{
			NativeMethods.SetCursorPos(to.X, to.Y);

			NativeMethods.POINT now;
			if (NativeMethods.GetCursorPos(out now) && (now.x != to.X || now.y != to.Y))
			{
				// a program on the other screen is holding the pointer there
				NativeMethods.ClipCursor(IntPtr.Zero);
				NativeMethods.SetCursorPos(to.X, to.Y);
			}

			// don't fill the log up when it's just being stopped at an edge
			if (Math.Abs(from.X - to.X) > 200 || Math.Abs(from.Y - to.Y) > 200)
			{
				_log(string.Format("Pointer brought back from {0},{1} to {2},{3}", from.X, from.Y, to.X, to.Y));
			}
		}
	}
}
