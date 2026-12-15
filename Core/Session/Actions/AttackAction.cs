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
			|| context.Menu == GameSession.ContextDistanceAttack
			|| context.Menu == GameSession.ContextWait && context.Session.HasTargetInRange();

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			var session = context.Session;
			var unit = context.Unit;
			var target = context.UnitUnder;
			var path = session.MovePath;
			if (path != null && path.Count > 1 && context.Menu == GameSession.ContextDirectAttack)
				unit.Move(path[path.Count - 2].Position.ToVector2());
			unit.Moved = true;
			if (target != null)
			{
				unit.Attack(target, session.Terrains, session.Buildings);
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
