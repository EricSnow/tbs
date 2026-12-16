using System.Collections.Generic;
using System.Linq;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>
	/// Carries out a purchase decision at one building: pays, and puts the new
	/// unit on the building. Like units the player buys, it can't move until next turn.
	/// </summary>
	internal sealed class PurchaseHandler : DecisionHandler<PurchaseResponse>
	{
		private readonly Player _ai;
		private readonly Building _building;
		private readonly List<Unit> _allUnits;
		private readonly UnitCatalog _catalog;

		public PurchaseHandler(Player ai, Building building, List<Unit> allUnits, UnitCatalog catalog)
		{
			_ai = ai;
			_building = building;
			_allUnits = allUnits;
			_catalog = catalog;
		}

		/// <summary>The unit bought, once applied.</summary>
		public Unit Bought { get; private set; }

		/// <summary>The building must still be the AI's and free, the unit made there, and affordable.</summary>
		protected override bool CanApply(PurchaseResponse response) =>
			_building.Player == _ai
			&& response.Unit.Building == _building.Type.ToString()
			&& _ai.Money >= response.Unit.Price
			&& !_allUnits.Any(u => u.Life > 0 && u.Position == _building.Position);

		protected override void Apply(PurchaseResponse response)
		{
			Bought = _catalog.Create(response.Unit.Type, _ai, _building.Position, true);
			Bought.Moved = true;
			_allUnits.Add(Bought);
		}
	}
}
