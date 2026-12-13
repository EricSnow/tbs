using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The AI buys and plays units that can capture (#50).</summary>
	[TestClass]
	public class AICaptureUnitTests
	{
		private Player _human;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_human = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(9, 9, _human, _ai);
		}

		// ---- Step 1: purchase history ----

		[TestMethod]
		public void ANewAI_HasNotBoughtACaptureUnit()
		{
			Assert.IsFalse(_ai.BoughtCaptureUnitRecently);
		}

		[TestMethod]
		public void ACaptureUnitBought_CountsThisTurnAndTheNext_ButNotAfter()
		{
			_ai.RecordPurchase(UnitCreator.Unit("Infantry", _ai, Vector2.Zero));
			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "this turn");

			_ai.StartTurn();
			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "its previous turn");

			_ai.StartTurn();
			Assert.IsFalse(_ai.BoughtCaptureUnitRecently, "two turns ago");
		}

		[TestMethod]
		public void OtherUnitsBought_DontCount()
		{
			_ai.RecordPurchase(UnitCreator.Unit("Tank", _ai, Vector2.Zero));

			Assert.IsFalse(_ai.BoughtCaptureUnitRecently);
		}

		[TestMethod]
		public void BuyingAgain_KeepsItRecent()
		{
			_ai.RecordPurchase(UnitCreator.Unit("Mech", _ai, Vector2.Zero));
			_ai.StartTurn();
			_ai.RecordPurchase(UnitCreator.Unit("Bike", _ai, Vector2.Zero));
			_ai.StartTurn();

			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "the bike was bought on its previous turn");
		}

		[TestMethod]
		public void BuyUnits_RemembersACaptureUnitBought()
		{
			_board.AddBuilding("Factory", _ai, 4, 4);
			_board.AddUnit("Infantry", _human, 0, 0);
			_ai.Money = 1500;

			AIPurchasing.BuyUnits(_ai, _board.Buildings, _board.Units, DecisionFactory.CreateDefault());

			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "it bought infantry");
		}

		[TestMethod]
		public void PlayingTurnsInAGame_MovesTheHistoryOn()
		{
			// The AI's only building is its factory, so it earns 1000 a turn: enough
			// for infantry on its first turn (500 + 1000), not on its second.
			var ai = new PlayerAI(2, 2, 500);
			var board = new Board(9, 9, _human, ai);
			board.AddUnit("Infantry", _human, 0, 0);
			board.AddBuilding("Factory", ai, 8, 8);
			var session = board.Session();

			session.EndTurn(); // the AI gets 1000 income, has 1500 and buys infantry
			Assert.IsTrue(ai.BoughtCaptureUnitRecently, "bought on this turn");

			session.EndTurn(); // the AI's next turn: its own previous turn still counts
			Assert.IsTrue(ai.BoughtCaptureUnitRecently, "bought on its previous turn");
		}
	}
}
