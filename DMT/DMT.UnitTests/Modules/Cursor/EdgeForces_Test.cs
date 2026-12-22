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
using System.Drawing;

using DMT.Modules.Cursor;

namespace DMT.UnitTests.Modules.Cursor
{
	[TestFixture]
	public class EdgeForces_Test
	{
		static readonly Rectangle Left = new Rectangle(-1000, 0, 1000, 800);
		static readonly Rectangle Main = new Rectangle(0, 0, 2560, 1440);
		static readonly Rectangle Right = new Rectangle(2560, -941, 1600, 2560);

		static void AssertForces(EdgeForces forces, int left, int right, int top, int bottom)
		{
			Assert.AreEqual(new[] { left, right, top, bottom }, new[] { forces.Left, forces.Right, forces.Top, forces.Bottom });
		}

		[Test]
		public void AllStickyWithoutParsec()
		{
			AssertForces(new EdgeForces(Main, 390, new Rectangle[0]), 390, 390, 390, 390);
		}

		[Test]
		public void FreeToLeaveTheParsecScreen()
		{
			AssertForces(new EdgeForces(Main, 390, new[] { Main }), 0, 0, 0, 0);
		}

		[Test]
		public void FreeToGoBackToTheParsecScreenButStickyElsewhere()
		{
			AssertForces(new EdgeForces(Right, 390, new[] { Main }), 0, 390, 390, 390);
			AssertForces(new EdgeForces(Left, 390, new[] { Main }), 390, 0, 390, 390);
		}

		[Test]
		public void FreeToGoUpAndDownToTheParsecScreen()
		{
			Rectangle above = new Rectangle(0, -1000, 2560, 1000);
			AssertForces(new EdgeForces(above, 390, new[] { Main }), 390, 390, 390, 0);
			AssertForces(new EdgeForces(Main, 390, new[] { above }), 390, 390, 0, 390);
		}

		[Test]
		public void LockedStaysLocked()
		{
			AssertForces(new EdgeForces(Main, int.MaxValue, new[] { Main }), int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue);
		}

		[Test]
		public void CrossesStraightAway()
		{
			// the first movement past the edge gets through, where it would otherwise need hundreds
			CursorBarrierUpper free = new CursorBarrierUpper(true, 2559, new EdgeForces(Main, 390, new[] { Main }).Right);
			CursorBarrierUpper sticky = new CursorBarrierUpper(true, 2559, new EdgeForces(Main, 390, new Rectangle[0]).Right);
			int x = 2563;
			Assert.IsTrue(free.BrokenThrough(ref x));
			Assert.AreEqual(2563, x);
			Assert.IsFalse(sticky.BrokenThrough(ref x));
			Assert.AreEqual(2559, x);
		}
	}
}
