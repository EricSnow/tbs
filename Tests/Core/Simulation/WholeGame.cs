using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// Plays a game on a bundled map, player 1 against the AI, and checks <see cref="GameRules"/>
	/// after every action (#119).
	/// </summary>
	internal static class WholeGame
	{
		/// <summary>Starts a game on a bundled map, as the game does; with fog of war (#186) if <paramref name="foggy"/>.</summary>
		public static GameSession Start(string mapName, bool foggy = false) =>
			new GameSession(Map.Parse(mapName, File.ReadLines(Path.Combine(TestData.MapsDirectory, mapName + ".txt")),
				GameData.CreateTerrains(), TestData.Catalog(),
				(index, version) => index == 0 ? new Player(1, version) : new PlayerAI(index + 1, version)))
			{ IsFoggy = foggy };

		/// <summary>Plays until the game is over or a day has ended, and fails on the first broken rule.</summary>
		/// <param name="session">The game.</param>
		/// <param name="lastDay">The last day to play.</param>
		/// <param name="playHumanTurn">
		/// Plays player 1's turn up to and including "End turn", returning a description of each
		/// action right after carrying it out.
		/// </param>
		/// <param name="game">What to call the game when it fails, to play it again.</param>
		public static void Play(GameSession session, int lastDay, Func<GameSession, IEnumerable<string>> playHumanTurn, string game)
		{
			while (!session.IsGameOver && session.Turn <= lastDay)
			{
				var day = session.Turn;
				var rules = new GameRules(session);
				AIStep step = null;
				foreach (var action in session.IsAITurn ? PlayAITurn(session, s => step = s) : playHumanTurn(session))
				{
					// The screen checks this after every action too.
					session.CheckForGameOver();
					var broken = rules.Broken().ToList();
					if (step != null)
						broken.AddRange(rules.BrokenBy(step));
					if (broken.Count > 0)
						Assert.Fail($"{game}, day {day}, after \"{action}\":\n{string.Join("\n", broken)}");
					if (session.IsGameOver)
						return;
					rules = new GameRules(session);
				}
			}
		}

		/// <summary>The human who does nothing.</summary>
		public static IEnumerable<string> OnlyEndTurn(GameSession session)
		{
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, default);
			yield return "player 1 ends their turn";
		}

		/// <param name="session">The game.</param>
		/// <param name="played">Called with each step played: null when no unit played.</param>
		private static IEnumerable<string> PlayAITurn(GameSession session, Action<AIStep> played)
		{
			var player = session.CurrentPlayerNumber;
			while (session.IsAITurn && session.CurrentPlayerNumber == player)
			{
				var step = session.PlayAIStep();
				played(step);
				yield return step == null
					? $"player {player} buys units and ends their turn"
					: $"player {player} plays {step.Unit.Type} from ({step.From.X}, {step.From.Y})";
			}
		}
	}
}
