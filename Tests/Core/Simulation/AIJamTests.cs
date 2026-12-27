using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// AI against AI on every bundled map (#200): the armies must not jam, like they did on
	/// "Air ace!" (#177), where nothing moved and money piled up from about day 30.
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

		// TEMPORARY (#200): reports what each map does and how long it takes; removed in the next commit.
		[TestMethod]
		public void Temporary_ReportEveryMap()
		{
			var lines = new List<string>();
			foreach (var map in EveryMap.Select(m => (string)m[0]))
			foreach (var money in Enumerable.Range(0, 16).Select(i => i * 5000))
			{
				var watch = System.Diagnostics.Stopwatch.StartNew();
				var game = AIGame.OnBundledMap(map, money);
				game.Play(100, JamDays);
				watch.Stop();
				var outcome = !game.Session.IsAITurn ? "over"
					: game.IsJammedFor(JamDays) ? $"jammed from day {game.LastProgressDay + 1}"
					: "still going";
				lines.Add($"{map} {money}: day {game.Session.Turn}, {outcome}, {watch.Elapsed.TotalSeconds:0.0} s");
			}
			Assert.Fail(string.Join(" | ", lines));
		}

		/// <summary>What each player has, to see where the armies are stuck.</summary>
		private static string Armies(AIGame game) => string.Join("\n", game.Session.Players.Select(p =>
			$"player {p.Number}: {p.Units.Count} units, money {p.Money}, " +
			string.Join(", ", p.Units.Select(u => $"{u.Type} ({u.Position.X}, {u.Position.Y}) life {u.Life} ammo {u.Ammo}"))));
	}
}
