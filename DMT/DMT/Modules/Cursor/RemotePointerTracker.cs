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
	using System.Collections.Generic;
	using System.Drawing;

	/// <summary>
	/// Decides when the pointer of someone controlling this computer remotely has strayed onto a screen they can't see.
	/// <para />
	/// While the pointer is visible, Parsec sends positions on the screen that it is showing them, which tells us which one it is.
	/// While it is hidden, it only sends how far the mouse has moved, and that can take the pointer onto another screen.
	/// </summary>
	class RemotePointerTracker
	{
		Rectangle? _shownScreen;
		bool _wasOnShownScreen;
		bool _triedPrimary;

		/// <summary>
		/// Forgets which screen is being shown (when a session starts, or the screens change)
		/// </summary>
		public void Forget()
		{
			_shownScreen = null;
			_wasOnShownScreen = false;
			_triedPrimary = false;
		}

		/// <summary>
		/// The remote mouse was moved to a position, which must be on the screen being shown
		/// </summary>
		public void MovedTo(Point position, IEnumerable<Rectangle> screens)
		{
			foreach (Rectangle screen in screens)
			{
				if (screen.Contains(position))
				{
					_shownScreen = screen;
					_wasOnShownScreen = true;
					return;
				}
			}
		}

		/// <summary>
		/// The mouse on the desk was moved, which is free to go to any screen
		/// </summary>
		public void MovedLocally()
		{
			_wasOnShownScreen = false;
		}

		/// <summary>
		/// The remote mouse was moved by a distance
		/// </summary>
		/// <param name="cursor">Where the pointer is now</param>
		/// <param name="primary">The primary screen</param>
		/// <param name="result">Where the pointer needs to be put</param>
		/// <returns>True if it needs to be moved</returns>
		public bool MovedBy(Point cursor, Rectangle primary, out Point result)
		{
			result = cursor;
			if (_shownScreen == null)
			{
				// The primary screen is the best guess, but only try it once:
				// if it's wrong, they must be able to get to the right one.
				bool tryPrimary = !_triedPrimary && !primary.Contains(cursor);
				_triedPrimary = true;
				if (tryPrimary)
				{
					result = Centre(primary);
				}

				return tryPrimary;
			}

			Rectangle shown = _shownScreen.Value;
			if (shown.Contains(cursor))
			{
				_wasOnShownScreen = true;
				return false;
			}

			// if it's just going over the edge then stop it there, otherwise it's lost so put it where it's easily seen
			result = _wasOnShownScreen
				? new Point(Math.Clamp(cursor.X, shown.Left, shown.Right - 1), Math.Clamp(cursor.Y, shown.Top, shown.Bottom - 1))
				: Centre(shown);
			return true;
		}

		/// <summary>
		/// Converts the 0 to 65535 position used by raw input to pixels
		/// </summary>
		public static Point FromNormalised(int x, int y, Rectangle area)
		{
			return new Point(
				area.Left + (int)((long)Math.Clamp(x, 0, 65535) * area.Width / 65536),
				area.Top + (int)((long)Math.Clamp(y, 0, 65535) * area.Height / 65536));
		}

		static Point Centre(Rectangle rect)
		{
			return new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
		}
	}
}
