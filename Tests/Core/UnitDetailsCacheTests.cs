using System;
using System.Collections;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class UnitDetailsCacheTests
	{
		private Board _board;
		private Unit _tank;
		private UnitDetailsCache _cache;

		[TestInitialize]
		public void SetUp()
		{
			_board = new Board(9, 9, new Player(1, 1), new Player(2, 2));
			_tank = _board.AddUnit("Tank", _board.Players[0], 0, 0);
			_cache = new UnitDetailsCache();
		}

		[TestCleanup]
		public void CleanUp()
		{
			TestData.UseEnglish();
		}

		[TestMethod]
		public void Lines_WhileNothingChanges_AreKept()
		{
			var first = _cache.Lines(_tank);

			CollectionAssert.AreEqual((ICollection)UnitDetails.Lines(_tank), (ICollection)first);
			Assert.AreSame(first, _cache.Lines(_tank));
		}

		[TestMethod]
		public void Lines_OfAnotherUnit_AreItsOwn()
		{
			_cache.Lines(_tank);

			AssertRefreshed(_board.AddUnit("Artillery", _board.Players[0], 1, 0));
		}

		[TestMethod]
		public void Lines_FollowTheUnitsLifeRankDefenceAmmoAndGas()
		{
			var target = _board.AddUnit("Tank", _board.Players[1], 1, 0);

			AssertChanges(() => _tank.Life = 42, "life");
			AssertChanges(() => _tank.Restore(_tank.Life, _tank.Ammo, _tank.Gas, false, false, 1), "rank");
			AssertChanges(() => _tank.Defend(), "defending");
			AssertChanges(() => _tank.Attack(target, _board.Battlefield), "ammo");
			AssertChanges(() =>
				{
					_tank.Moved = false; // Defending ended its turn.
					_tank.Move(new Point(0, 1), 1);
				}, "gas");
		}

		[TestMethod]
		public void Lines_FollowTheLanguage()
		{
			var english = _cache.Lines(_tank);

			CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

			Assert.AreNotSame(english, _cache.Lines(_tank));
			AssertRefreshed(_tank);
		}

		private void AssertChanges(Action change, string what)
		{
			var before = string.Join("|", _cache.Lines(_tank));
			change();
			Assert.AreNotEqual(before, string.Join("|", _cache.Lines(_tank)), what);
			AssertRefreshed(_tank);
		}

		private void AssertRefreshed(Unit unit) =>
			CollectionAssert.AreEqual((ICollection)UnitDetails.Lines(unit), (ICollection)_cache.Lines(unit));
	}
}
