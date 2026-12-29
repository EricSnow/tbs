using TBS.Core.Localization;
using TBS.Core.Units;

namespace TBS.Core.Session.Actions
{
	/// <summary>Boards the carrier on the tile, leaving the map (#41).</summary>
	internal sealed class BoardAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionBoard;

		/// <inheritdoc/>
		public string Label => Strings.Action_Board;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextBoard;

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			var unit = context.Unit;
			var carrier = context.UnitUnder;
			switch (carrier == null ? BoardCheck.NotCarried : unit.CanBoard(carrier))
			{
				case BoardCheck.NotEmpty:
					return Strings.Board_NotEmpty;
				case BoardCheck.NoRoom:
					return string.Format(Strings.Board_NoRoom, DisplayNames.Unit(carrier.Type), DisplayNames.Unit(unit.Type));
				case BoardCheck.Allowed:
					if (context.Session.MoveSelectedUnit(carrier.Position))
					{
						context.Session.Units.Remove(unit);
						unit.Board(carrier);
					}
					context.Session.FinishSelectedUnit();
					return null;
				default:
					return null;
			}
		}
	}
}
