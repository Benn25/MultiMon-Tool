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
	using System.Text.RegularExpressions;

	/// <summary>
	/// Works out from the lines of Parsec's log how many people are connected to this computer.
	/// They are counted rather than just using the last line, as there can be more than one:
	/// if a second one connects and leaves again, the first is still there.
	/// </summary>
	class ParsecLog
	{
		// "[I 2026-12-22 22:21:02] Name#1234 connected."
		// (the number keeps out "IPC AS Client Connected." and the like)
		static readonly Regex Event = new Regex(@"#\d+ (dis)?connected\.\s*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

		/// <summary>
		/// Gets the number of people connected
		/// </summary>
		public int Connections { get; private set; }

		public void AddLine(string line)
		{
			Match match = Event.Match(line);
			if (!match.Success)
			{
				return;
			}

			if (!match.Groups[1].Success)
			{
				Connections++;
			}
			else if (Connections > 0)
			{
				Connections--;
			}
		}

		public void Clear()
		{
			Connections = 0;
		}
	}
}
