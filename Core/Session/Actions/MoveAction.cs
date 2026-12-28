using TBS.Core.Localization;

namespace TBS.Core.Session.Actions
{
	/// <summary>Moves to the tile.</summary>
	internal sealed class MoveAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionMove;

		/// <inheritdoc/>
		public string Label => Strings.Action_Move;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.UnitUnder == null;

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			context.Unit.MoveTo(context.Tile, context.Session.Battlefield);
			context.Session.FinishSelectedUnit();
			return null;
		}
	}
}
