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
using System;
using System.Drawing;

using DMT.Modules.Cursor;

namespace DMT.UnitTests.Modules.Cursor
{
	[TestFixture]
	public class RemotePointerTracker_Test
	{
		static readonly Rectangle Main = new Rectangle(0, 0, 1920, 1080);
		static readonly Rectangle Right = new Rectangle(1920, 360, 2560, 1440);
		static readonly Rectangle[] Screens = { Main, Right };

		static RemotePointerTracker Showing(Point position)
		{
			RemotePointerTracker tracker = new RemotePointerTracker();
			tracker.MovedTo(position, Screens);
			return tracker;
		}

		[Test]
		public void LeftAloneOnTheShownScreen()
		{
			Point result;
			Assert.IsFalse(Showing(new Point(900, 500)).MovedBy(new Point(1919, 500), Main, out result));
		}

		[Test]
		public void StoppedAtTheEdge()
		{
			Point result;
			Assert.IsTrue(Showing(new Point(900, 500)).MovedBy(new Point(1935, 500), Main, out result));
			Assert.AreEqual(new Point(1919, 500), result);
		}

		[Test]
		public void BroughtBackToTheMiddleIfLeftElsewhereByTheMouseOnTheDesk()
		{
			RemotePointerTracker tracker = Showing(new Point(900, 500));
			tracker.MovedLocally();

			Point result;
			Assert.IsTrue(tracker.MovedBy(new Point(3000, 1000), Main, out result));
			Assert.AreEqual(new Point(960, 540), result);
		}

		[Test]
		public void FollowsParsecToAnotherScreen()
		{
			RemotePointerTracker tracker = Showing(new Point(900, 500));
			tracker.MovedTo(new Point(3000, 1000), Screens);

			Point result;
			Assert.IsFalse(tracker.MovedBy(new Point(3100, 1000), Main, out result));
			Assert.IsTrue(tracker.MovedBy(new Point(1900, 1000), Main, out result));
			Assert.AreEqual(new Point(1920, 1000), result);
		}

		[Test]
		public void TriesThePrimaryScreenJustOnceIfTheShownOneIsNotKnown()
		{
			RemotePointerTracker tracker = new RemotePointerTracker();
			Point result;
			Assert.IsTrue(tracker.MovedBy(new Point(3000, 1000), Main, out result));
			Assert.AreEqual(new Point(960, 540), result);

			// if that was the wrong one, they must be able to get back
			Assert.IsFalse(tracker.MovedBy(new Point(1950, 540), Main, out result));
		}

		[Test]
		public void ForgetsWhenTheScreensChange()
		{
			RemotePointerTracker tracker = Showing(new Point(3000, 1000));
			tracker.Forget();

			Point result;
			Assert.IsFalse(tracker.MovedBy(new Point(900, 500), Main, out result));
		}

		[Test]
		public void SearchingWithAHiddenPointerNeverLosesIt()
		{
			// the case that the sticky edges made impossible to get out of
			RemotePointerTracker tracker = Showing(new Point(900, 500));
			tracker.MovedLocally();
			Point cursor = new Point(3000, 1000);
			Random random = new Random(1);
			for (int i = 0; i < 20000; i++)
			{
				cursor.Offset(random.Next(-60, 61), random.Next(-60, 61));
				Point result;
				if (tracker.MovedBy(cursor, Main, out result))
				{
					cursor = result;
				}

				Assert.IsTrue(Main.Contains(cursor));
			}
		}

		[Test]
		public void ConvertsNormalisedPositions()
		{
			Rectangle desktop = new Rectangle(-1000, 0, 4000, 1000);
			Assert.AreEqual(new Point(-1000, 0), RemotePointerTracker.FromNormalised(0, 0, desktop));
			Assert.AreEqual(new Point(1000, 500), RemotePointerTracker.FromNormalised(32768, 32768, desktop));
			Assert.AreEqual(new Point(2999, 999), RemotePointerTracker.FromNormalised(65535, 65535, desktop));
		}
	}
}
