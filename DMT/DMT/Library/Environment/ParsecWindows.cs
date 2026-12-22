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

namespace DMT.Library.Environment
{
	using System;
	using System.Collections.Generic;
	using System.Diagnostics;
	using System.Drawing;
	using System.Linq;
	using System.Threading;

	using DMT.Library.PInvoke;

	/// <summary>
	/// Watches for screens that are showing another computer, with Parsec filling the screen.
	/// This all happens on a background thread, so it never holds up the mouse.
	/// </summary>
	class ParsecWindows : IDisposable
	{
		const int PollInterval = 1000;	// in ms
		const string ProcessName = "parsecd";

		readonly object _lock = new object();
		readonly Action<Rectangle[]> _changed;
		Timer _timer;
		Rectangle[] _screens = new Rectangle[0];

		/// <param name="changed">Called (on a background thread) with the bounds of the screens that Parsec is filling, when they change</param>
		public ParsecWindows(Action<Rectangle[]> changed)
		{
			_changed = changed;
			_timer = new Timer(Poll, null, 0, Timeout.Infinite);
		}

		public void Dispose()
		{
			lock (_lock)
			{
				if (_timer != null)
				{
					_timer.Dispose();
					_timer = null;
				}
			}
		}

		void Poll(object state)
		{
			lock (_lock)
			{
				if (_timer == null)
				{
					return;
				}

				Rectangle[] screens = FindFilledScreens(Monitor.AllMonitors.Select(m => m.Bounds).ToArray(), IsParsec);
				if (!screens.SequenceEqual(_screens))
				{
					_screens = screens;
					_changed(screens);
				}

				_timer.Change(PollInterval, Timeout.Infinite);
			}
		}

		/// <summary>
		/// Finds the screens that are completely covered by a window belonging to a matching process
		/// </summary>
		public static Rectangle[] FindFilledScreens(Rectangle[] screens, Func<uint, bool> isMatch)
		{
			List<Rectangle> filled = new List<Rectangle>();
			NativeMethods.EnumWindowsProc visitor = (hWnd, lParam) =>
			{
				NativeMethods.RECT rect;
				if (NativeMethods.IsWindowVisible(hWnd) && NativeMethods.GetWindowRect(hWnd, out rect))
				{
					Rectangle bounds = Rectangle.FromLTRB(rect.left, rect.top, rect.right, rect.bottom);
					foreach (Rectangle screen in screens)
					{
						// (looking up the process is the slow part, so leave that until last)
						uint processId;
						if (bounds.Contains(screen) && !filled.Contains(screen) &&
							NativeMethods.GetWindowThreadProcessId(hWnd, out processId) != 0 && isMatch(processId))
						{
							filled.Add(screen);
						}
					}
				}

				return true;
			};
			NativeMethods.EnumWindows(visitor, 0);

			// always in the same order, whichever window is on top
			return screens.Where(filled.Contains).ToArray();
		}

		static bool IsParsec(uint processId)
		{
			try
			{
				using (Process process = Process.GetProcessById((int)processId))
				{
					return string.Equals(process.ProcessName, ProcessName, StringComparison.OrdinalIgnoreCase);
				}
			}
			catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
			{
				// it has just closed
				return false;
			}
		}
	}
}
