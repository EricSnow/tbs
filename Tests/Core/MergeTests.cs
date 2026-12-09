using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Merging two units of the same type (#49).</summary>
	[TestClass]
	public class MergeTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(9, 9, _red, _blue);
		}

		private Unit Add(string type, Player player, int x, int y, int life)
		{
			var unit = _board.AddUnit(type, player, x, y);
			unit.Life = life;
			return unit;
		}

		// ----- Who can merge

		[TestMethod]
		public void CanMergeInto_ADamagedFriendOfTheSameType()
		{
			var moving = Add("Infantry", _red, 0, 0, 100);

			Assert.IsTrue(moving.CanMergeInto(Add("Infantry", _red, 1, 0, 99)));
		}

		[TestMethod]
		public void CanMergeInto_NotAUnitAtFullLife()
		{
			Assert.IsFalse(Add("Infantry", _red, 0, 0, 40).CanMergeInto(Add("Infantry", _red, 1, 0, 100)));
		}

		[TestMethod]
		public void CanMergeInto_NotAnotherTypeAnEnemyOrItself()
		{
			var moving = Add("Infantry", _red, 0, 0, 50);

			Assert.IsFalse(moving.CanMergeInto(Add("Mech", _red, 1, 0, 50)));
			Assert.IsFalse(moving.CanMergeInto(Add("Infantry", _blue, 2, 0, 50)));
			Assert.IsFalse(moving.CanMergeInto(moving));
		}

		[TestMethod]
		public void CanMergeInto_NotWhenEitherCarriesUnits()
		{
			var recon = Add("Recon", _red, 0, 0, 50);
			var other = Add("Recon", _red, 1, 0, 50);
			_board.AddUnit("Infantry", _red, 0, 0).Board(recon);

			Assert.IsFalse(recon.CanMergeInto(other));
			Assert.IsFalse(other.CanMergeInto(recon));
		}

		// ----- Merging

		[TestMethod]
		public void MergeInto_AddsTheLife_AndLeavesTheGame()
		{
			var moving = Add("Infantry", _red, 0, 0, 30);
			var other = Add("Infantry", _red, 1, 0, 40);

			var refund = moving.MergeInto(other);

			Assert.AreEqual(70, other.Life);
			Assert.AreEqual(0, refund);
			CollectionAssert.DoesNotContain(_red.Units, moving);
			CollectionAssert.Contains(_red.Units, other);
		}

		[TestMethod]
		public void MergeInto_LifeOverFull_IsCappedAndRefunded()
		{
			// 70 + 60 = 130: full life, and 30 points (30% of 1,500) back.
			var moving = Add("Infantry", _red, 0, 0, 70);
			var other = Add("Infantry", _red, 1, 0, 60);
			_red.Money = 1000;

			var refund = moving.MergeInto(other);

			Assert.AreEqual(100, other.Life);
			Assert.AreEqual(450, refund);
			Assert.AreEqual(1450, _red.Money);
		}

		[TestMethod]
		public void MergeInto_AddsAmmoAndGas_PastTheStartingAmounts()
		{
			var moving = Add("Tank", _red, 0, 0, 50);
			var other = Add("Tank", _red, 1, 0, 50);
			var ammo = other.Ammo;
			var gas = other.Gas;

			moving.MergeInto(other);

			Assert.AreEqual(ammo * 2, other.Ammo);
			Assert.AreEqual(gas * 2, other.Gas);
			Assert.IsTrue(other.Ammo > UnitCreator.Definition("Tank").Ammo);
		}

		[TestMethod]
		public void MergeInto_AWeaponWithoutAmmo_StaysWithout()
		{
			// Infantry's machine gun never runs out: its ammo is -1.
			var moving = Add("Infantry", _red, 0, 0, 50);
			var other = Add("Infantry", _red, 1, 0, 50);

			moving.MergeInto(other);

			Assert.AreEqual(-1, other.Ammo);
		}

		[TestMethod]
		public void AddWithoutOverflow_StopsAtTheLargestInt()
		{
			Assert.AreEqual(7, Unit.AddWithoutOverflow(3, 4));
			Assert.AreEqual(int.MaxValue, Unit.AddWithoutOverflow(int.MaxValue, 1));
			Assert.AreEqual(int.MaxValue, Unit.AddWithoutOverflow(int.MaxValue - 5, int.MaxValue));
		}

		[TestMethod]
		public void MergeInto_EndsTheMergedUnitsTurn()
		{
			var moving = Add("Tank", _red, 0, 0, 50);
			var other = Add("Tank", _red, 1, 0, 50);
			other.Defend();
			other.Moved = false;

			moving.MergeInto(other);

			Assert.IsTrue(other.Moved);
			Assert.IsFalse(other.Defending);
		}

		[TestMethod]
		public void MergeInto_StopsTheMovingUnitsCapture_ButNotTheOthers()
		{
			var city = _board.AddBuilding("City", null, 0, 0);
			var hq = _board.AddBuilding("City", null, 1, 0);
			var moving = Add("Infantry", _red, 0, 0, 50);
			var other = Add("Infantry", _red, 1, 0, 50);
			moving.Capture(city);
			other.Capture(hq);

			moving.MergeInto(other);

			Assert.AreEqual(20, city.CaptureStatus);
			Assert.IsTrue(hq.CaptureStatus < 20);
			Assert.AreSame(hq, other.Capturing);
		}

		[TestMethod]
		public void MergeInto_WhenNotAllowed_Throws()
		{
			var moving = Add("Infantry", _red, 0, 0, 50);
			var full = Add("Infantry", _red, 1, 0, 100);

			Assert.ThrowsExactly<InvalidOperationException>(() => moving.MergeInto(full));
			CollectionAssert.Contains(_red.Units, moving);
		}

		// ----- Through the game session

		[TestMethod]
		public void Menu_OffersMergeOnlyOntoADamagedFriendOfTheSameType()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			Add("Infantry", _red, 1, 0, 60);
			Add("Infantry", _red, 0, 1, 100);
			var moving = _board.AddUnit("Infantry", _red, 0, 0);
			var session = _board.Session();
			session.Select(moving);

			Assert.AreEqual(GameSession.ContextMerge, session.MenuForSelectedUnit(new Vector2(1, 0)).Context);
			Assert.IsNull(session.MenuForSelectedUnit(new Vector2(0, 1)), "full life");
		}

		[TestMethod]
		public void Menu_NoMergeOntoAnEnemyOfTheSameType()
		{
			// Artillery can't move and attack, so before #49 this fell through to Merge.
			Add("Artillery", _blue, 1, 0, 50);
			var moving = _board.AddUnit("Artillery", _red, 0, 0);
			var session = _board.Session();
			session.Select(moving);

			Assert.IsNull(session.MenuForSelectedUnit(new Vector2(1, 0)));
		}

		[TestMethod]
		public void Execute_Merge_JoinsTheUnitsAndRefunds()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var other = Add("Infantry", _red, 1, 0, 60);
			var moving = Add("Infantry", _red, 0, 0, 70);
			_red.Money = 0;
			var session = _board.Session();
			session.Select(moving);

			session.Execute(GameSession.ContextMerge, GameSession.ActionMerge, new Vector2(1, 0));

			CollectionAssert.DoesNotContain(session.Units, moving);
			Assert.AreEqual(100, other.Life);
			Assert.AreEqual(450, _red.Money);
			Assert.IsNull(session.SelectedUnit);
			Assert.AreSame(other, session.UnitAt(new Vector2(1, 0)));
		}

		[TestMethod]
		public void Execute_Merge_WhenNotAllowed_ChangesNothing()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var full = Add("Infantry", _red, 1, 0, 100);
			var moving = Add("Infantry", _red, 0, 0, 70);
			var session = _board.Session();
			session.Select(moving);

			session.Execute(GameSession.ContextMerge, GameSession.ActionMerge, new Vector2(1, 0));
			session.Execute(GameSession.ContextMerge, GameSession.ActionMerge, new Vector2(5, 5));

			CollectionAssert.Contains(session.Units, moving);
			Assert.AreSame(moving, session.SelectedUnit);
			Assert.IsFalse(moving.Moved);
			Assert.AreEqual(100, full.Life);
		}
	}
}
