using System.Collections.Generic;
using System.Linq;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Session
{
	/// <summary>
	/// Everything a player's orders can change, as it was at one moment of their turn, to go
	/// back to (#224). It puts the same players, buildings and units back as they were,
	/// so whatever refers to one of them stays right.
	/// </summary>
	/// <remarks>
	/// The orders of the lists are kept too: who plays, buys or is attacked first depends on
	/// them, so the AI plays on as if the move had never been made. The day, the
	/// current player and the terrain are left out, because orders don't change them.
	/// </remarks>
	internal sealed class BoardSnapshot
	{
		private readonly GameSession _session;
		private readonly PlayerState[] _players;
		private readonly BuildingState[] _buildings;
		private readonly UnitState[] _units;
		private readonly Unit[] _aboard;
		private readonly Unit[] _onMap;

		/// <summary>Records a game as it is now.</summary>
		internal BoardSnapshot(GameSession session)
		{
			_session = session;
			_players = session.Players.Select(p => new PlayerState(p, p.Money, p.Defeated, p.DefeatReason)).ToArray();
			_buildings = session.Players.SelectMany(p => p.Buildings)
				.Concat(session.Buildings.Cast<Building>().Where(b => b != null && b.Player == null))
				.Select(b => new BuildingState(b, b.Player, b.NeutralizedBy)).ToArray();
			_units = session.Players.SelectMany(p => p.Units)
				.Select(u => new UnitState(u, u.Position, u.Life, u.Ammo, u.Gas, u.Moved, u.Defending, u.Carrier)).ToArray();
			_aboard = _units.SelectMany(u => u.Unit.Cargo).ToArray();
			_onMap = session.Units.ToArray();
		}

		/// <summary>Whether the game is the same in both snapshots.</summary>
		internal bool Matches(BoardSnapshot other) =>
			_players.SequenceEqual(other._players)
			&& _buildings.SequenceEqual(other._buildings)
			&& _units.SequenceEqual(other._units)
			&& _aboard.SequenceEqual(other._aboard)
			&& _onMap.SequenceEqual(other._onMap);

		/// <summary>Puts the game back as it was.</summary>
		internal void Restore()
		{
			foreach (var state in _players)
				state.Player.Restore(state.Money, state.Defeated, state.DefeatReason);
			foreach (var state in _buildings)
				state.Building.Restore(state.Owner, state.NeutralizedBy);
			foreach (var state in _units)
				state.Unit.Restore(state);
			foreach (var unit in _aboard)
				unit.RestoreAboard();

			_session.Units.Clear();
			_session.Units.AddRange(_onMap);
		}
	}
}
