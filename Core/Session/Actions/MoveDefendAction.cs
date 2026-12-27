using TBS.Core.Localization;

namespace TBS.Core.Session.Actions
{
	/// <summary>Moves to the tile and defends there (#51).</summary>
	internal sealed class MoveDefendAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionMoveDefend;

		/// <inheritdoc/>
		public string Label => Strings.Action_MoveDefend;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.UnitUnder == null;

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			if (context.Session.MoveSelectedUnit(context.Tile))
				context.Unit.Defend();
			context.Session.FinishSelectedUnit();
			return null;
		}
	}
}
