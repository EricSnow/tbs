namespace TBS.Core.Session.Actions
{
	/// <summary>Moves to the tile and defends there (#51).</summary>
	internal sealed class MoveDefendAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionMoveDefend;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.UnitUnder == null;
	}
}
