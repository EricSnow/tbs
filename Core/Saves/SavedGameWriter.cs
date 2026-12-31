using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Core.Saves
{
	/// <summary>
	/// Turns a game in progress into a <see cref="SavedGame"/>. Orders are kept (who plays,
	/// buys or is attacked first depends on them), so the AI plays a loaded game as it
	/// would have played the original.
	/// </summary>
	internal static class SavedGameWriter
	{
		/// <param name="session">The game.</param>
		/// <param name="terrainTypes">The terrain table from <see cref="GameData.CreateTerrains"/>.</param>
		/// <exception cref="InvalidOperationException">The game can't be saved now (see <see cref="GameSession.CanSave"/>).</exception>
		internal static SavedGame Write(GameSession session, Terrain[] terrainTypes)
		{
			if (!session.CanSave)
				throw new InvalidOperationException("A game can only be saved during a human player's turn.");

			var units = session.Players.SelectMany(p => p.Units).ToList();
			var indexes = units.Select((unit, index) => (unit, index)).ToDictionary(u => u.unit, u => u.index);
			var buildings = session.Players.SelectMany(p => p.Buildings)
				.Concat(session.Buildings.Cast<Building>().Where(b => b != null && b.Player == null));

			return new SavedGame(
				SavedGame.CurrentVersion,
				session.MapName,
				session.Turn,
				session.CurrentPlayerNumber,
				session.Players.Select(Save).ToList(),
				Rows(session.Terrains, terrainTypes),
				buildings.Select(Save).ToList(),
				units.Select(u => Save(u, indexes)).ToList(),
				session.Units.Select(u => indexes[u]).ToList(),
				session.Catalog.AllowsEverything ? null : session.Catalog.AllowedTypes.ToList(),
				session.IsFoggy,
				session.Rules.DayLimit,
				session.Rules.CaptureLimit);
		}

		private static SavedPlayer Save(Player player) => new SavedPlayer(
			player.Version,
			player.Money,
			player.IsAI,
			player is PlayerAI ai && ai.BoughtCaptureUnitThisTurn,
			player.Defeated ? player.DefeatReason : null,
			player.Team == Team.None ? null : player.Team.ToString());

		private static SavedBuilding Save(Building building) => new SavedBuilding(
			building.Type.ToString(),
			building.Position.X,
			building.Position.Y,
			NumberOf(building.Player),
			NumberOf(building.HomePlayer),
			NumberOf(building.NeutralizedBy));

		private static SavedUnit Save(Unit unit, Dictionary<Unit, int> indexes) => new SavedUnit(
			unit.Type,
			unit.Player.Number,
			unit.Position.X,
			unit.Position.Y,
			unit.Life,
			unit.Ammo,
			unit.Gas,
			unit.Moved,
			unit.Defending,
			unit.Cargo.Select(u => indexes[u]).ToList(),
			unit.Rank);

		private static int NumberOf(Player player) => player?.Number ?? 0;

		private static List<string> Rows(Terrain[,] terrains, Terrain[] terrainTypes) =>
			Enumerable.Range(0, terrains.GetLength(0))
				.Select(y => new string(Enumerable.Range(0, terrains.GetLength(1))
					.Select(x => TerrainCodes.CodeOf(terrainTypes, terrains[y, x]))
					.ToArray()))
				.ToList();
	}
}
