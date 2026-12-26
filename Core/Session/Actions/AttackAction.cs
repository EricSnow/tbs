using Microsoft.Xna.Framework;
using TBS.Core.Localization;

namespace TBS.Core.Session.Actions
{
	/// <summary>Attacks the enemy on the tile, first moving next to it if the unit can move and attack.</summary>
	internal sealed class AttackAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionAttack;

		/// <inheritdoc/>
		public string Label => Strings.Action_Attack;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextDirectAttack
			|| context.Menu == GameSession.ContextDistanceAttack;

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			var session = context.Session;
			var unit = context.Unit;
			var target = context.UnitUnder;
			if (context.Menu == GameSession.ContextDirectAttack)
				unit.MoveTo(session.TileToAttackFrom(context.Tile), session.Battlefield);
			unit.Moved = true;
			if (target != null)
			{
				unit.Attack(target, session.Battlefield);
				if (unit.Life <= 0)
					session.Units.Remove(unit);
				if (target.Life <= 0)
					session.Units.Remove(target);
			}
			session.FinishSelectedUnit();
			return null;
		}
	}
}
