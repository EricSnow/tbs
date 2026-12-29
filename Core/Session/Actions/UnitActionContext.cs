using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Session.Actions
{
	/// <summary>What an <see cref="IUnitAction"/> is about: the selected unit and the tile that was clicked.</summary>
	internal sealed class UnitActionContext
	{
		/// <summary>The context for a menu opened earlier.</summary>
		/// <param name="session">The game, with a unit selected.</param>
		/// <param name="tile">The tile the menu was opened for.</param>
		/// <param name="menu">What the menu was opened for: one of the GameSession.Context* constants.</param>
		internal UnitActionContext(GameSession session, Point tile, string menu)
		{
			Session = session;
			Unit = session.SelectedUnit;
			Tile = tile;
			UnitUnder = session.SeenBattlefield.UnitAt(tile);
			Menu = menu;
		}

		/// <summary>The context for opening a menu on a tile the selected unit can move to or attack.</summary>
		internal UnitActionContext(GameSession session, Point tile)
			: this(session, tile, null)
		{
			Menu = FindMenu();
		}

		internal GameSession Session { get; }

		/// <summary>The selected unit.</summary>
		internal Unit Unit { get; }

		internal Point Tile { get; }

		/// <summary>The unit that was on the tile to start with (maybe the selected one), or null; with fog, only one the player sees.</summary>
		internal Unit UnitUnder { get; }

		/// <summary>The building on the tile, or null.</summary>
		internal Building BuildingUnder => Session.BuildingAt(Tile);

		/// <summary>
		/// What the menu is for: one of the GameSession.Context* constants, or null when
		/// the tile offers nothing.
		/// </summary>
		internal string Menu { get; }

		private string FindMenu()
		{
			if (UnitUnder == null)
				return CanCapture ? GameSession.ContextCapture : GameSession.ContextMove;
			if (UnitUnder == Unit)
				return CanCapture ? GameSession.ContextCapture : GameSession.ContextWait;
			if (!Unit.Player.IsFriendOf(UnitUnder.Player))
			{
				if (Unit.CanMoveAndAttack())
					return GameSession.ContextDirectAttack;
				return Session.AvailableAttacks[Tile.Y, Tile.X] == 2 ? GameSession.ContextDistanceAttack : null;
			}
			// Allies only let each other's units through (#127).
			if (UnitUnder.Player != Unit.Player)
				return null;
			if (UnitUnder.Definition.CanCarryType(Unit.Type))
				return GameSession.ContextBoard;
			return Unit.CanMergeInto(UnitUnder) ? GameSession.ContextMerge : null;
		}

		private bool CanCapture => BuildingUnder != null && Unit.CanCapture && BuildingUnder.CanBeCapturedBy(Unit.Player);
	}
}
