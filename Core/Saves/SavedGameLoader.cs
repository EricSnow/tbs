using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Core.Saves
{
	/// <summary>
	/// Turns a <see cref="SavedGame"/> back into a game to play on. A file can be edited or
	/// damaged, so everything the game relies on is checked first.
	/// </summary>
	internal static class SavedGameLoader
	{
		/// <param name="saved">The saved game.</param>
		/// <param name="terrainTypes">The terrain table from <see cref="GameData.CreateTerrains"/>.</param>
		/// <param name="catalog">The unit types to play with: a save only names them.</param>
		/// <param name="decisions">Where the computer players' decisions come from.</param>
		/// <exception cref="InvalidDataException">The saved game doesn't make sense; the message says why.</exception>
		internal static GameSession Load(SavedGame saved, Terrain[] terrainTypes, UnitCatalog catalog, DecisionFactory decisions)
		{
			CheckNothingMissing(saved);

			var players = saved.Players.Select((p, index) => CreatePlayer(p, index + 1, decisions)).ToArray();
			Check(saved.Day >= 1, "the day must be 1 or more");
			Check(players.Length >= 1 && players.Length <= MapDocument.MaxPlayers, $"it must have 1 to {MapDocument.MaxPlayers} players");
			Check(saved.CurrentPlayer >= 1 && saved.CurrentPlayer <= players.Length, "the current player doesn't exist");
			Check(!players[saved.CurrentPlayer - 1].IsAI && !players[saved.CurrentPlayer - 1].Defeated,
				"the current player must be a human who is still in the game");
			Check(saved.DayLimit is null or >= 1, "the day limit must be 1 or more");
			Check(!(saved.Day > saved.DayLimit), "the day is past the day limit");
			Check(saved.CaptureLimit is null or >= 1, "the capture limit must be 1 or more");

			var terrains = CreateTerrains(saved.Terrain, terrainTypes);
			var buildings = CreateBuildings(saved.Buildings, players, terrains);
			var units = CreateUnits(saved, players, terrains, catalog);
			return new GameSession(players, terrains, buildings, units, Limit(catalog, saved.AllowedUnits), saved.Day, saved.CurrentPlayer)
			{
				MapName = saved.Map,
				IsFoggy = saved.Fog,
				Rules = new MatchRules(saved.DayLimit, saved.CaptureLimit),
			};
		}

		/// <summary>The unit types to play with, of which only the allowed ones can be bought; null allows them all.</summary>
		private static UnitCatalog Limit(UnitCatalog catalog, IReadOnlyList<string> allowed)
		{
			if (allowed == null)
				return catalog;
			foreach (var type in allowed)
				Check(catalog.IsKnown(type), $"unknown allowed unit \"{type}\"");
			return catalog.AllowingOnly(allowed);
		}

		private static void CheckNothingMissing(SavedGame saved)
		{
			Check(saved.Map != null, "the map's name is missing");
			Check(AllThere(saved.Players), "a player is missing");
			Check(AllThere(saved.Terrain), "a terrain row is missing");
			Check(AllThere(saved.Buildings), "a building is missing");
			Check(AllThere(saved.Units) && saved.Units.All(u => u.Cargo != null), "a unit is missing");
			Check(saved.UnitsOnMap != null, "the units on the map are missing");
		}

		private static bool AllThere<T>(IReadOnlyList<T> items) where T : class => items != null && items.All(i => i != null);

		private static Player CreatePlayer(SavedPlayer saved, int number, DecisionFactory decisions)
		{
			Check(saved.Colour >= 1 && saved.Colour <= MapDocument.ColourCount, $"player {number} has an unknown colour");
			Check(saved.Team == null || Enum.IsDefined(typeof(Team), saved.Team), $"player {number} is on an unknown team \"{saved.Team}\"");
			var player = saved.IsAI
				? new PlayerAI(number, saved.Colour, saved.Money, decisions) { BoughtCaptureUnitThisTurn = saved.BoughtCaptureUnit }
				: new Player(number, saved.Colour, saved.Money);
			if (saved.Team != null)
				player.Team = Enum.Parse<Team>(saved.Team);
			if (saved.DefeatReason != null)
				player.Defeat(saved.DefeatReason);
			return player;
		}

		private static Terrain[,] CreateTerrains(IReadOnlyList<string> rows, Terrain[] terrainTypes)
		{
			Check(rows.Count > 0 && rows[0].Length > 0, "the map is empty");
			Check(rows.All(r => r.Length == rows[0].Length), "the terrain rows must all be as long");

			var terrains = new Terrain[rows.Count, rows[0].Length];
			for (var y = 0; y < rows.Count; ++y)
				for (var x = 0; x < rows[y].Length; ++x)
				{
					Check(TerrainCodes.TryIndex(rows[y][x], terrainTypes.Length, out var index), $"unknown terrain '{rows[y][x]}' at {x}, {y}");
					terrains[y, x] = terrainTypes[index];
				}
			return terrains;
		}

		private static Building[,] CreateBuildings(IReadOnlyList<SavedBuilding> saved, Player[] players, Terrain[,] terrains)
		{
			var types = GameData.BuildingTypes.ToDictionary(t => t.ToString());
			var buildings = new Building[terrains.GetLength(0), terrains.GetLength(1)];
			foreach (var b in saved)
			{
				Check(b.Type != null && types.ContainsKey(b.Type), $"unknown building \"{b.Type}\"");
				CheckOnMap(b.X, b.Y, terrains);
				Check(buildings[b.Y, b.X] == null, $"there are two buildings at {b.X}, {b.Y}");
				buildings[b.Y, b.X] = new Building(types[b.Type], PlayerOrNobody(b.Owner, players), new Point(b.X, b.Y),
					PlayerOrNobody(b.HomePlayer, players), PlayerOrNobody(b.NeutralizedBy, players));
			}
			return buildings;
		}

		/// <summary>Creates every unit, and returns those on the map.</summary>
		private static List<Unit> CreateUnits(SavedGame saved, Player[] players, Terrain[,] terrains, UnitCatalog catalog)
		{
			// Two units on one tile aren't refused: a bug in the rules (#110) can put them
			// there, and that shouldn't cost the player their saved game.
			var units = saved.Units.Select(u =>
			{
				Check(catalog.IsKnown(u.Type), $"unknown unit \"{u.Type}\"");
				Check(u.Owner != 0, $"the {u.Type} at {u.X}, {u.Y} belongs to nobody");
				CheckOnMap(u.X, u.Y, terrains);
				Check(u.Life >= 1 && u.Life <= Unit.MaxLife, $"the {u.Type} at {u.X}, {u.Y} must have a life from 1 to {Unit.MaxLife}");
				Check(u.Rank >= 0, $"the {u.Type} at {u.X}, {u.Y} must have a rank of 0 or more");
				return catalog.Create(u.Type, PlayerOrNobody(u.Owner, players), new Point(u.X, u.Y));
			}).ToList();

			// Each unit is in one place: on the map, or aboard a carrier that is.
			var placed = saved.UnitsOnMap.Concat(saved.Units.SelectMany(u => u.Cargo)).ToList();
			Check(placed.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, units.Count)),
				"each unit must be once on the map or aboard a carrier");
			Check(saved.Units.SelectMany(u => u.Cargo).All(i => saved.Units[i].Cargo.Count == 0), "a unit aboard a carrier can't carry units");
			foreach (var index in saved.UnitsOnMap)
				foreach (var aboard in saved.Units[index].Cargo)
				{
					Check(units[aboard].CanBoard(units[index]) == BoardCheck.Allowed,
						$"the {units[index].Type} can't carry the {units[aboard].Type}");
					units[aboard].Board(units[index]);
				}

			for (var i = 0; i < units.Count; ++i)
			{
				var u = saved.Units[i];
				// Ranks.json may have fewer ranks than when the game was saved (#210).
				units[i].Restore(u.Life, u.Ammo, u.Gas, u.Moved, u.Defending, Math.Min(u.Rank, catalog.Ranks.Highest));
			}
			return saved.UnitsOnMap.Select(i => units[i]).ToList();
		}

		private static Player PlayerOrNobody(int number, Player[] players)
		{
			Check(number >= 0 && number <= players.Length, $"there is no player {number}");
			return number == 0 ? null : players[number - 1];
		}

		private static void CheckOnMap(int x, int y, Terrain[,] terrains) =>
			Check(x >= 0 && y >= 0 && x < terrains.GetLength(1) && y < terrains.GetLength(0), $"{x}, {y} is outside the map");

		/// <param name="valid">What must be true.</param>
		/// <param name="problem">What is wrong otherwise. Not translated: it is for whoever looks into the file.</param>
		private static void Check(bool valid, string problem)
		{
			if (!valid)
				throw new InvalidDataException(string.Format(Strings.SaveError_Invalid, problem));
		}
	}
}
