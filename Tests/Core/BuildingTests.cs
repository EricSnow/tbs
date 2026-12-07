using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class BuildingTests
	{
		private Player _red;
		private Player _blue;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
		}

		[TestMethod]
		public void Constructor_RegistersTheBuildingWithItsOwner()
		{
			var city = new Building("City", _red, new Vector2(3, 4));

			Assert.AreEqual("City", city.Type);
			Assert.AreEqual(new Vector2(3, 4), city.Position);
			Assert.AreSame(_red, city.Player);
			CollectionAssert.Contains(_red.Buildings, city);
			Assert.IsNull(_red.Headquarter);
			Assert.AreEqual(20, city.CaptureStatus);
		}

		[TestMethod]
		public void Constructor_SetsThePlayersHeadquarters()
		{
			var hq = new Building("Headquarter", _red, Vector2.Zero);

			Assert.AreSame(hq, _red.Headquarter);
		}

		[TestMethod]
		public void Constructor_Neutral()
		{
			var city = new Building("City", null, Vector2.Zero);

			Assert.IsNull(city.Player);
		}

		[TestMethod]
		public void ChangingOwner_MovesTheBuildingBetweenPlayers()
		{
			var city = new Building("City", _red, Vector2.Zero);

			city.Player = _blue;

			CollectionAssert.DoesNotContain(_red.Buildings, city);
			CollectionAssert.Contains(_blue.Buildings, city);
			Assert.IsFalse(_red.Defeated);
		}

		[TestMethod]
		public void ChangingOwner_ToTheSameOwner_DoesNothing()
		{
			var city = new Building("City", _red, Vector2.Zero);

			city.Player = _red;

			Assert.AreEqual(1, _red.Buildings.Count);
		}

		[TestMethod]
		public void LosingTheHeadquartersToAnotherPlayer_DefeatsTheOwner()
		{
			var hq = new Building("Headquarter", _red, Vector2.Zero);

			hq.Player = _blue;

			Assert.IsTrue(_red.Defeated);
			Assert.AreEqual("Player 2 captured Player 1's HQ.", _red.DefeatReason);
			Assert.IsNull(_red.Headquarter);
		}

		[TestMethod]
		public void MakingTheHeadquartersNeutral_DoesntDefeatTheOwner()
		{
			var hq = new Building("Headquarter", _red, Vector2.Zero);

			hq.Player = null;

			Assert.IsFalse(_red.Defeated);
			Assert.IsNull(_red.Headquarter);
		}

		[TestMethod]
		public void Capture_ReducesTheCaptureStatusByTheCapturersHitPoints()
		{
			var city = new Building("City", _blue, Vector2.Zero);
			var infantry = UnitCreator.Unit("Infantry", _red, Vector2.Zero);
			infantry.Life = 45; // 5 hit points

			city.Capture(infantry);

			Assert.AreEqual(15, city.CaptureStatus);
			Assert.AreSame(_blue, city.Player);
		}

		[TestMethod]
		public void Capture_ToZero_ChangesTheOwnerAndResetsTheStatus()
		{
			var city = new Building("City", _blue, Vector2.Zero);
			var infantry = UnitCreator.Unit("Infantry", _red, Vector2.Zero);

			city.Capture(infantry);
			city.Capture(infantry);

			Assert.AreSame(_red, city.Player);
			Assert.AreEqual(20, city.CaptureStatus);
		}

		[TestMethod]
		public void StopCapture_ResetsTheStatus()
		{
			var city = new Building("City", _blue, Vector2.Zero);
			city.Capture(UnitCreator.Unit("Infantry", _red, Vector2.Zero));

			city.StopCapture();

			Assert.AreEqual(20, city.CaptureStatus);
		}

		[TestMethod]
		public void NextTurn_KeepsCaptureProgress()
		{
			var city = new Building("City", _blue, Vector2.Zero);
			city.Capture(UnitCreator.Unit("Infantry", _red, Vector2.Zero));

			city.NextTurn();

			Assert.AreEqual(10, city.CaptureStatus);
		}

		[TestMethod]
		public void NextTurn_WithoutCapture_StaysAtFull()
		{
			var city = new Building("City", _blue, Vector2.Zero);

			city.NextTurn();

			Assert.AreEqual(20, city.CaptureStatus);
		}
	}
}
