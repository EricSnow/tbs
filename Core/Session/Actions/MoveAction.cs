namespace TBS.Core.Session.Actions
{
	/// <summary>Moves to the tile.</summary>
	internal sealed class MoveAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionMove;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.UnitUnder == null;
	}
}
