using System.IO;
using System.Linq;
using TBS.Core.IO;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// Plays a game with AI players only (#200), one AI step at a time, and records the last day
	/// on which the armies made progress: a unit moved or was bought. A game that stops making
	/// progress is jammed, like the AIs on "Air ace!" (#177).
	/// </summary>
	internal sealed class AIGame
	{
		/// <param name="session">A game whose players are all <see cref="AIStandIn"/>s.</param>
		public AIGame(GameSession session)
		{
			Session = session;
		}

		/// <summary>Starts a game on a bundled map, as the game does, with AI players only and the game's AI settings.</summary>
		/// <param name="mapName">The map's file name, without ".txt".</param>
		/// <param name="money">Each player's starting money; the game gives none.</param>
		public static AIGame OnBundledMap(string mapName, int money = 0)
		{
			var decisions = AIRulesFiles.Load(PhysicalFileSystem.Instance, TestData.AIDirectory);
			return new AIGame(new GameSession(Map.Parse(mapName, File.ReadLines(Path.Combine(TestData.MapsDirectory, mapName + ".txt")),
				GameData.CreateTerrains(), TestData.Catalog(),
				(index, version) => new AIStandIn(index + 1, version, decisions, money))));
		}

		public GameSession Session { get; }

		/// <summary>The last day on which a unit moved or was bought; 0 until one has.</summary>
		public int LastProgressDay { get; private set; }

		/// <summary>Whether at least <paramref name="days"/> whole days have gone by without progress.</summary>
		public bool IsJammedFor(int days) => Session.Turn - 1 - LastProgressDay >= days;

		/// <summary>
		/// Plays until the game is over, <paramref name="lastDay"/> has ended, or
		/// <paramref name="jamDays"/> whole days have gone by without progress.
		/// </summary>
		public void Play(int lastDay, int jamDays)
		{
			while (Session.IsAITurn && Session.Turn <= lastDay && !IsJammedFor(jamDays))
				PlayStep();
		}

		private void PlayStep()
		{
			var day = Session.Turn;
			var player = Session.CurrentPlayer;
			var units = player.Units.ToHashSet();
			var step = Session.PlayAIStep();
			var moved = step != null && step.Path.Count > 1;
			// Units are bought once all the others have played, in the step that plays no unit.
			var bought = step == null && player.Units.Any(u => !units.Contains(u));
			if (moved || bought)
				LastProgressDay = day;
		}
	}
}
