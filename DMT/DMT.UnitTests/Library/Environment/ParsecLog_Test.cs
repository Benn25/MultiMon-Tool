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

using NUnit.Framework;

using DMT.Library.Environment;

namespace DMT.UnitTests.Library.Environment
{
	[TestFixture]
	public class ParsecLog_Test
	{
		static int Connections(params string[] lines)
		{
			ParsecLog log = new ParsecLog();
			foreach (string line in lines)
			{
				log.AddLine(line);
			}

			return log.Connections;
		}

		[Test]
		public void CountsConnections()
		{
			Assert.AreEqual(1, Connections("[I 2026-12-22 22:21:02] Name#1234 connected.\r"));
			Assert.AreEqual(0, Connections("[I 2026-12-22 22:21:02] Name#1234 connected.", "[I 2026-12-22 23:21:02] Name#1234 disconnected."));
		}

		[Test]
		public void FirstIsStillThereAfterASecondComesAndGoes()
		{
			Assert.AreEqual(1, Connections(
				"[I 2026-12-22 22:21:02] Name#1234 connected.",
				"[I 2026-12-23 00:35:19] Name#1234 connected.",
				"[I 2026-12-23 00:36:31] Name#1234 disconnected."));
		}

		[Test]
		public void IgnoresOtherLines()
		{
			Assert.AreEqual(0, Connections(
				"[D 2026-12-14 09:38:26] IPC AS Client Connected.",
				"[I 2026-12-14 23:14:38] Virtual tablet removed due to client disconnect",
				"[D 2026-12-23 01:28:23] [0] FPS:60.0/0, L:5.4/7.2, B:0.5/7.0, N:65/626/6",
				string.Empty));
		}

		[Test]
		public void NeverGoesBelowNone()
		{
			Assert.AreEqual(1, Connections("[I 2026-12-22 22:21:02] Name#1234 disconnected.", "[I 2026-12-22 22:21:02] Name#1234 connected."));
		}
	}
}
