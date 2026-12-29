using System;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>A building on the map, owned by a player or neutral.</summary>
	public class Building
	{
		/// <summary>The type of building.</summary>
		public BuildingType Type { get; set; }
		/// <summary>
		/// Whether an enemy capture made this building neutral during the last round
		/// (#77). It stays marked until the start of that enemy's next turn.
		/// </summary>
		public bool Neutralized => NeutralizedBy != null;

		/// <summary>The player whose capture made the building <see cref="Neutralized"/>, or null.</summary>
		internal Player NeutralizedBy { get; private set; }

		/// <summary>
		/// For a headquarters, the player whose headquarters it is, even while it is
		/// neutral; null for other buildings and for headquarters nobody started with.
		/// </summary>
		internal Player HomePlayer { get; }

		/// <summary>Tile position (x, y).</summary>
		public Point Position { get; private set; }

		/// <summary>
		/// Defence stars for a unit on the building (#85), in place of the terrain's:
		/// the same for every building type, as the HUD has always shown.
		/// </summary>
		public int Defense => 4;
		private Player _player;
		/// <summary>The owner, or null for a neutral building.</summary>
		public Player Player
		{
			get { return _player; }
			set
			{
				if (_player == value)
					return;
				if (_player != null)
					_player.Buildings.Remove(this);
				_player = value;
				if (value != null)
					value.Buildings.Add(this);
			}
		}

		internal Building(BuildingType type, Player player, Point position)
		{
			Type = type;
			_player = player;
			Position = position;
			if (_player != null)
			{
				_player.Buildings.Add(this);
				if (Type == BuildingType.Headquarter)
				{
					_player.Headquarter = this;
					HomePlayer = _player;
				}
			}
		}

		/// <summary>Puts a building back as it was in a saved game (#95), where a headquarters may no longer be its home player's.</summary>
		internal Building(BuildingType type, Player player, Point position, Player homePlayer, Player neutralizedBy)
		{
			Type = type;
			Position = position;
			Player = player;
			HomePlayer = homePlayer;
			NeutralizedBy = neutralizedBy;
			if (homePlayer != null)
				homePlayer.Headquarter = this;
		}

		/// <summary>
		/// Whether a player's units can capture the building: not one of their own side's
		/// (#127), nor the neutral headquarters of an ally who is still playing, since taking
		/// it would defeat them. Only its home player can win that one back.
		/// </summary>
		internal bool CanBeCapturedBy(Player player)
		{
			if (Player != null)
				return !player.IsFriendOf(Player);
			return HomePlayer == null || HomePlayer == player || HomePlayer.Defeated || !player.IsFriendOf(HomePlayer);
		}

		/// <summary>
		/// A unit captures the building (#77). An enemy's building becomes neutral, and
		/// is marked <see cref="Neutralized"/>. A neutral building becomes the unit's
		/// player's, and when it is another player's headquarters, that player is
		/// defeated. A player can take their own neutral headquarters back. Does nothing
		/// when it isn't theirs to capture (see <see cref="CanBeCapturedBy"/>).
		/// </summary>
		internal void Capture(Unit capturing)
		{
			var player = capturing.Player;
			if (!CanBeCapturedBy(player))
				return;
			if (Player != null)
			{
				Player = null;
				NeutralizedBy = player;
				return;
			}

			Player = player;
			NeutralizedBy = null;
			if (HomePlayer != null && HomePlayer != player)
				HomePlayer.Defeat(string.Format(Strings.Defeat_HqCaptured, player.Number, HomePlayer.Number));
		}

		/// <summary>
		/// Puts the building back as it was earlier in the turn (#224), at the end of its
		/// owner's list, which <see cref="Players.Player.Restore"/> has emptied.
		/// </summary>
		internal void Restore(Player owner, Player neutralizedBy)
		{
			_player = owner;
			owner?.Buildings.Add(this);
			NeutralizedBy = neutralizedBy;
		}

		/// <summary>
		/// Takes the neutral mark away if <paramref name="capturer"/> set it: once the
		/// capturer plays again, or when they are out of the game and never will.
		/// </summary>
		internal void ClearNeutralMark(Player capturer)
		{
			if (NeutralizedBy == capturer)
				NeutralizedBy = null;
		}
	}
}
