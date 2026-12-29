using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// Finds what is wrong in a game after an action (#119). Create it before the action, since
	/// how far units may go depends on the board they started from, then read
	/// <see cref="Broken"/> after it, once <see cref="GameSession.CheckForGameOver"/> has run.
	/// </summary>
	internal sealed class GameRules
	{
		private readonly GameSession _session;

		/// <summary>
		/// Where each unit on the map was before the action, and what it could reach with the
		/// gas it had (#151).
		/// </summary>
		private readonly Dictionary<Unit, MovementRange> _reach;

		public GameRules(GameSession session)
		{
			_session = session;
			_reach = session.Units.ToDictionary(u => u, u => new MovementRange(session.Battlefield, u, CanAct(u) ? u.MoveBudget : 0));
		}

		/// <summary>Every rule the game breaks now, one line each; empty when all is well.</summary>
		public IReadOnlyList<string> Broken() =>
			OnTheMap().Concat(Life()).Concat(Gas()).Concat(UnitLists()).Concat(Cargo()).Concat(BuildingLists()).Concat(PlayerStates()).Concat(Moves()).ToList();

		/// <summary>
		/// What is wrong with the way an AI unit went (#148): it goes from tile to tile next to
		/// each other, through tiles the unit can reach and not through enemies.
		/// </summary>
		public IReadOnlyList<string> BrokenBy(AIStep step)
		{
			var reach = _reach[step.Unit];
			var broken = new List<string>();
			if (step.From != reach.Start || step.Path[^1] != step.Unit.Position)
				broken.Add($"{Name(step.Unit)} went from {At(reach.Start)}, but its path goes from {At(step.From)} to {At(step.Path[^1])}.");
			broken.AddRange(step.Path.Zip(step.Path.Skip(1))
				.Where(s => TileDistance.Steps(s.First, s.Second) != 1)
				.Select(s => $"{Name(step.Unit)} jumped from {At(s.First)} to {At(s.Second)}."));
			broken.AddRange(step.Path
				.Where(t => !reach.CanReach(t) || reach.IsEnemy(t))
				.Select(t => $"{Name(step.Unit)} could not go through {At(t)}."));
			return broken;
		}

		private bool CanAct(Unit unit) => unit.Player.Number == _session.CurrentPlayerNumber && !unit.Moved;

		private IEnumerable<string> OnTheMap()
		{
			foreach (var unit in _session.Units.Where(u => !_session.IsOnMap(u.Position)))
				yield return $"{Name(unit)} is outside the map.";
			foreach (var tile in _session.Units.GroupBy(u => u.Position).Where(g => g.Count() > 1))
				yield return $"{string.Join(" and ", tile.Select(Name))} are on the same tile.";
		}

		/// <summary>
		/// Units on the map are alive: a destroyed one leaves at once, since nothing sweeps them
		/// away at the end of the turn any more (#181).
		/// </summary>
		private IEnumerable<string> Life() =>
			_session.Units.Where(u => u.Life < 1 || u.Life > Unit.MaxLife).Select(u => $"{Name(u)} has {u.Life} life.");

		/// <summary>Gas never goes below 0 (#151), on the map or aboard a carrier.</summary>
		private IEnumerable<string> Gas() =>
			_session.Units.Concat(_session.Units.SelectMany(u => u.Cargo)).Where(u => u.Gas < 0).Select(u => $"{Name(u)} has {u.Gas} gas.");

		private IEnumerable<string> UnitLists()
		{
			var inPlay = _session.Units.Concat(_session.Units.SelectMany(u => u.Cargo)).ToList();
			return _session.Players.SelectMany(p =>
				Differences($"player {p.Number}'s units", inPlay.Where(u => u.Player == p), p.Units, Name));
		}

		private IEnumerable<string> Cargo()
		{
			foreach (var unit in _session.Units.Where(u => u.Carrier != null))
				yield return $"{Name(unit)} is on the map and aboard {Name(unit.Carrier)}.";
			foreach (var carrier in _session.Units)
			{
				foreach (var unit in carrier.Cargo.Where(u => u.Carrier != carrier))
					yield return $"{Name(unit)} is aboard {Name(carrier)}, but its carrier is {(unit.Carrier == null ? "none" : Name(unit.Carrier))}.";
				foreach (var unit in carrier.Cargo.Where(u => u.Position != carrier.Position))
					yield return $"{Name(unit)} is aboard {Name(carrier)}, but not at its position.";
				if (carrier.FreeRoom < 0)
					yield return $"{Name(carrier)} is over capacity by {-carrier.FreeRoom}.";
			}
		}

		private IEnumerable<string> BuildingLists()
		{
			var buildings = _session.Buildings.Cast<Building>().Where(b => b != null).ToList();
			return _session.Players.SelectMany(p =>
				Differences($"player {p.Number}'s buildings", buildings.Where(b => b.Player == p), p.Buildings, Name));
		}

		private IEnumerable<string> PlayerStates()
		{
			foreach (var player in _session.Players)
			{
				if (player.Money < 0)
					yield return $"player {player.Number} has {player.Money} money.";
				if (player.Defeated && player.Units.Count + player.Buildings.Count > 0)
					yield return $"player {player.Number} is defeated, but has {player.Units.Count} units and {player.Buildings.Count} buildings.";
			}
		}

		/// <summary>
		/// Units that are somewhere they couldn't go. A unit that can't act (not its turn, or it
		/// already moved) can only stay. One that boarded is on its carrier's tile, and one that
		/// merged (#151) on the tile of the unit it joined, where neither could have stopped
		/// otherwise. Units that left the game count too: they moved first.
		/// </summary>
		private IEnumerable<string> Moves()
		{
			foreach (var (unit, reach) in _reach)
				if (Joined(unit) ? !reach.CanReach(unit.Position) : !reach.CanStopOn(unit.Position))
					yield return $"{Name(unit)} could not go there from {At(reach.Start)}.";
		}

		/// <summary>Whether a unit boarded a carrier, or merged into another unit and left the game.</summary>
		private bool Joined(Unit unit) =>
			unit.Carrier != null || unit.Life > 0 && !unit.Player.Units.Contains(unit) && !unit.Player.Defeated;

		/// <summary>What a list has too few or too many of, counting duplicates.</summary>
		private static IEnumerable<string> Differences<T>(string list, IEnumerable<T> expected, IEnumerable<T> actual, Func<T, string> name)
		{
			var expectedCounts = expected.CountBy(i => i).ToDictionary();
			var actualCounts = actual.CountBy(i => i).ToDictionary();
			foreach (var item in expectedCounts.Keys.Union(actualCounts.Keys))
			{
				var (wanted, found) = (expectedCounts.GetValueOrDefault(item), actualCounts.GetValueOrDefault(item));
				if (wanted != found)
					yield return $"{list} have {name(item)} {found} times instead of {wanted}.";
			}
		}

		private static string Name(Unit unit) => $"{unit.Type} of player {unit.Player.Number} at {At(unit.Position)}";

		private static string Name(Building building) => $"{building.Type} at {At(building.Position)}";

		private static string At(Point tile) => $"({tile.X}, {tile.Y})";
	}
}
