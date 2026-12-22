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
	using System.Linq;

	/// <summary>
	/// How hard the cursor has to be pushed to get past each edge of the screen that it is on.
	/// <para />
	/// Edges leading to or from a screen that is showing another computer are never sticky.
	/// The cursor on that screen is the other computer's, so there is nothing to show why it won't move.
	/// </summary>
	class EdgeForces
	{
		/// <param name="screen">The screen that the cursor is on</param>
		/// <param name="force">The normal force, or int.MaxValue if the cursor is locked to the screen</param>
		/// <param name="remoteScreens">The screens that are showing another computer</param>
		public EdgeForces(Rectangle screen, int force, IReadOnlyCollection<Rectangle> remoteScreens)
		{
			Left = Right = Top = Bottom = force;

			// being locked to a screen is something that has been asked for, so leave that alone
			if (force == int.MaxValue || remoteScreens.Count == 0)
			{
				return;
			}

			bool onRemote = remoteScreens.Contains(screen);
			Left = onRemote || remoteScreens.Any(r => r.Right <= screen.Left) ? 0 : force;
			Right = onRemote || remoteScreens.Any(r => r.Left >= screen.Right) ? 0 : force;
			Top = onRemote || remoteScreens.Any(r => r.Bottom <= screen.Top) ? 0 : force;
			Bottom = onRemote || remoteScreens.Any(r => r.Top >= screen.Bottom) ? 0 : force;
		}

		public int Left { get; private set; }

		public int Right { get; private set; }

		public int Top { get; private set; }

		public int Bottom { get; private set; }
	}
}
