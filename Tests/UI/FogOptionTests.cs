using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>The "Fog of war" choice when starting a game (#186).</summary>
	[TestClass]
	public class FogOptionTests
	{
		[TestInitialize]
		public void SetUp() => TestData.UseEnglish();

		private static Map TwoPlayerMap()
		{
			var board = new Board(4, 4, new Player(1, 1), new Player(2, 2));
			return Map.FromParts("Test", board.Players, board.Terrains, board.Buildings, new List<Unit>(), board.Catalog);
		}

		[TestMethod]
		public void IsOff_UntilSwitchedOn()
		{
			var option = new FogOption();

			Assert.IsFalse(option.IsOn);
			Assert.AreEqual("Fog of war: Off", option.Line);
		}

		[TestMethod]
		public void Switch_TurnsItOnThenOffAgain()
		{
			var option = new FogOption();

			option.Switch();
			Assert.IsTrue(option.IsOn);
			Assert.AreEqual("Fog of war: On (the AI still sees everything)", option.Line);

			option.Switch();
			Assert.IsFalse(option.IsOn);
		}

		[TestMethod]
		[DataRow(false)]
		[DataRow(true)]
		public void StartOn_StartsAGameWithFogOnlyIfItIsOn(bool on)
		{
			var option = new FogOption();
			if (on)
				option.Switch();

			var rules = new MatchRules(20);

			var session = option.StartOn(TwoPlayerMap(), rules);

			Assert.AreEqual(on, session.IsFoggy);
			Assert.AreEqual("Test", session.MapName);
			Assert.AreSame(rules, session.Rules);
		}
	}
}
