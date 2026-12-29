using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Session;
using TBS.Core.Session.Actions;
using TBS.Tests.Core.Saves;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// Whole games on the bundled maps, checking the rules after every action (#119). When one
	/// fails, don't weaken <see cref="GameRules"/> or change the seeds: the game has a bug. The
	/// message gives the map and seed to replay it.
	/// </summary>
	[TestClass]
	public class WholeGameTests
	{
		/// <summary>Fixed, so a change never fails because of somebody else's bug. Raise it locally to look for more.</summary>
		private const int SeedsPerMap = 10;

		/// <summary>Long enough for most games to end.</summary>
		private const int LastDay = 30;

		/// <summary>Read from the folder, so that a new map is played too.</summary>
		private static readonly string[] Maps = Directory.GetFiles(TestData.MapsDirectory, "*.txt")
			.Select(Path.GetFileNameWithoutExtension)
			.Order(StringComparer.Ordinal)
			.ToArray();

		private static IEnumerable<object[]> EveryMap => Maps.Select(m => new object[] { m });

		private static IEnumerable<object[]> EveryMapAndSeed =>
			from map in Maps
			from seed in Enumerable.Range(1, SeedsPerMap)
			select new object[] { map, seed };

		/// <summary>Player 1 only ends their turns, so the AI can walk all over the map.</summary>
		[TestMethod]
		[DynamicData(nameof(EveryMap))]
		public void AgainstAPlayerWhoDoesNothing_NoRuleIsBroken(string mapName)
		{
			WholeGame.Play(WholeGame.Start(mapName), LastDay, WholeGame.OnlyEndTurn, mapName);
		}

		[TestMethod]
		[DynamicData(nameof(EveryMapAndSeed))]
		public void AgainstARandomPlayer_NoRuleIsBroken(string mapName, int seed)
		{
			Play(mapName, seed, new RandomPlayer(seed));
		}

		[TestMethod]
		public void TheSameSeed_PlaysTheSameGame()
		{
			var first = Play(Maps[0], 1, new RandomPlayer(1));
			var second = Play(Maps[0], 1, new RandomPlayer(1));
			var other = Play(Maps[0], 2, new RandomPlayer(2));

			Assert.AreEqual(GameDescription.Of(first), GameDescription.Of(second));
			Assert.AreNotEqual(GameDescription.Of(first), GameDescription.Of(other));
		}

		/// <summary>The random games are only worth something if they use everything the menus offer.</summary>
		[TestMethod]
		public void TheRandomPlayers_ChooseEveryMenuEntry()
		{
			var chosen = new HashSet<string>();
			foreach (var mapAndSeed in EveryMapAndSeed)
			{
				var player = new RandomPlayer((int)mapAndSeed[1]);
				Play((string)mapAndSeed[0], (int)mapAndSeed[1], player);
				chosen.UnionWith(player.Chosen.Keys);
			}

			var entries = UnitActions.All.Select(a => a.Id)
				.Concat(new[] { GameSession.ContextBuild, GameSession.ActionCancel, GameSession.ActionEndTurn });
			CollectionAssert.IsSubsetOf(entries.ToArray(), chosen.ToArray());
		}

		/// <summary>
		/// Player 1 takes back about half of what they do (#224), and each time the game must be
		/// exactly as it was before. The rest of the game shows whether it can be played on.
		/// One game per map: describing the whole game around every action takes a while.
		/// </summary>
		[TestMethod]
		[DynamicData(nameof(EveryMap))]
		public void TakingBackRandomMoves_PutsEverythingBack(string mapName)
		{
			const int seed = 1;
			var player = new RandomPlayer(seed);
			var coin = new Random(seed);
			var session = WholeGame.Start(mapName);
			var takenBack = 0;

			WholeGame.Play(session, LastDay, PlayTurn, $"{mapName}, seed {seed}, taking moves back");

			Assert.AreNotEqual(0, takenBack);

			IEnumerable<string> PlayTurn(GameSession game)
			{
				var before = GameDescription.Of(game);
				foreach (var action in player.PlayTurn(game))
				{
					// As the screen does before the player can take anything back.
					var changed = GameDescription.Of(game) != before && !game.CheckForGameOver() && !game.IsAITurn;
					if (changed && coin.Next(2) == 0)
					{
						Assert.IsTrue(game.CanTakeBack, action);
						game.TakeBack();
						Assert.AreEqual(before, GameDescription.Of(game), $"{mapName}, seed {seed}, taking back \"{action}\"");
						++takenBack;
					}
					before = GameDescription.Of(game);
					yield return action;
				}
			}
		}

		private static GameSession Play(string mapName, int seed, RandomPlayer player)
		{
			var session = WholeGame.Start(mapName);
			WholeGame.Play(session, LastDay, player.PlayTurn, $"{mapName}, seed {seed}");
			return session;
		}
	}
}
