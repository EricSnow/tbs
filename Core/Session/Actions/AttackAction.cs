namespace TBS.Core.Session.Actions
{
	/// <summary>Attacks the enemy on the tile, first moving next to it if the unit can move and attack.</summary>
	internal sealed class AttackAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionAttack;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextDirectAttack
			|| context.Menu == GameSession.ContextDistanceAttack
			|| context.Menu == GameSession.ContextWait && context.Session.HasTargetInRange();
	}
}
