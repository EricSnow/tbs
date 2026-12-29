using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// AI against AI on every bundled map (#200): the armies must not jam, like they did on
	/// "Air ace!" (#177), where nothing moved and money piled up. Before the fuel rules (#184)
	/// this test failed there: nothing moved from day 29.
	/// </summary>
	[TestClass]
	public class AIJamTests
	{
		/// <summary>Whole days without a unit moving or being bought, after which a game is jammed.</summary>
		private const int JamDays = 10;

		/// <summary>Long enough for the jam on "Air ace!" (#177) to show, short enough to keep the test quick.</summary>
		private const int LastDay = 60;

		/// <summary>Read from the folder, so that a new map is played too.</summary>
		private static IEnumerable<object[]> EveryMap => Directory.GetFiles(TestData.MapsDirectory, "*.txt")
			.Select(Path.GetFileNameWithoutExtension)
			.Order(StringComparer.Ordinal)
			.Select(m => new object[] { m });

		[TestMethod]
		[DynamicData(nameof(EveryMap))]
		public void AIAgainstAI_DoesNotJam(string mapName)
		{
			var game = AIGame.OnBundledMap(mapName);

			game.Play(LastDay, JamDays);

			Assert.IsFalse(game.IsJammedFor(JamDays),
				$"{mapName}: no unit moved or was bought from day {game.LastProgressDay + 1} to day {game.Session.Turn - 1}.\n{Armies(game)}");
		}

		/// <summary>What each player has, to see where the armies are stuck.</summary>
		private static string Armies(AIGame game) => string.Join("\n", game.Session.Players.Select(p =>
			$"player {p.Number}: {p.Units.Count} units, money {p.Money}, " +
			string.Join(", ", p.Units.Select(u => $"{u.Type} ({u.Position.X}, {u.Position.Y}) life {u.Life} ammo {u.Ammo}"))));
	}
}
