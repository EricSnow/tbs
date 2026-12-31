using System;
using System.Collections.Generic;
using System.Linq;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>A player controlled by the computer: moves its units, then buys new ones.</summary>
	public class PlayerAI : Player
	{
		private readonly DecisionFactory _decisions;

		/// <summary>Chooses each unit's attack (#176); created from <see cref="_decisions"/> when the first unit plays.</summary>
		private IDecision<AttackRequest, AttackResponse> _attack;

		/// <summary>Decides which units go back for repairs and ammo (#201); created like <see cref="_attack"/>.</summary>
		private IDecision<ServiceRequest, ServiceResponse> _service;

		/// <summary>
		/// The AI's units as they were when it started playing them this turn, so a unit
		/// leaving <see cref="Player.Units"/> mid-turn can't make it skip another; null
		/// until the first unit of the turn plays.
		/// </summary>
		private List<Unit> _turnUnits;

		/// <summary>Index in <see cref="_turnUnits"/> of the next unit to play this turn.</summary>
		private int _nextUnit;

		/// <summary>
		/// Whether the AI bought a unit that can capture this turn (#50), or on its last
		/// turn while others play. Only a loaded game (#95) sets it from outside.
		/// </summary>
		internal bool BoughtCaptureUnitThisTurn { get; set; }

		/// <summary>Whether the AI bought a unit that can capture on its previous turn (#50).</summary>
		private bool _boughtCaptureUnitLastTurn;

		/// <summary>Buildings a unit that can capture is heading for this turn, one unit each (#50).</summary>
		private readonly HashSet<Building> _claimedBuildings = new HashSet<Building>();

		/// <summary>Creates a computer player with a number, a colour and starting money.</summary>
		public PlayerAI(int number, int version, int money = 0)
			: this(number, version, money, DecisionFactory.CreateDefault())
		{
		}

		/// <summary>Creates a computer player whose decisions come from <paramref name="decisions"/>.</summary>
		/// <param name="number">Player number, starting at 1.</param>
		/// <param name="version">Colour, starting at 1.</param>
		/// <param name="money">Starting money.</param>
		/// <param name="decisions">Where the AI's decisions come from, such as what to buy.</param>
		public PlayerAI(int number, int version, int money, DecisionFactory decisions)
			: base(number, version, money)
		{
			IsAI = true;
			_decisions = decisions ?? throw new ArgumentNullException(nameof(decisions));
		}

		/// <summary>
		/// Plays the AI's turn all at once: moves, attacks and captures with its units,
		/// then buys new units with its free production buildings.
		/// </summary>
		internal void Think(Battlefield battlefield, UnitCatalog catalog)
		{
			StartTurn();
			while (PlayNextUnit(battlefield, catalog) != null)
			{
			}
			FinishTurn(battlefield, catalog);
		}

		/// <summary>
		/// Starts the AI's turn: <see cref="PlayNextUnit"/> starts again from its first
		/// unit, and this turn's purchases become last turn's.
		/// </summary>
		internal void StartTurn()
		{
			_turnUnits = null;
			_nextUnit = 0;
			_boughtCaptureUnitLastTurn = BoughtCaptureUnitThisTurn;
			BoughtCaptureUnitThisTurn = false;
			_claimedBuildings.Clear();
		}

		/// <summary>
		/// Whether the AI bought a unit that can capture this turn or on its own
		/// previous turn, so it buys at most one every other turn (#50).
		/// </summary>
		internal bool BoughtCaptureUnitRecently => BoughtCaptureUnitThisTurn || _boughtCaptureUnitLastTurn;

		/// <summary>Remembers a unit the AI bought this turn, for <see cref="BoughtCaptureUnitRecently"/>.</summary>
		internal void RecordPurchase(Unit unit)
		{
			if (unit.CanCapture)
				BoughtCaptureUnitThisTurn = true;
		}

		/// <summary>
		/// Plays the next of the AI's units that can still act this turn, so the turn can
		/// be shown one unit at a time (#22).
		/// </summary>
		/// <param name="battlefield">The map the unit plays on.</param>
		/// <param name="catalog">The unit types of the game, for which buildings make units (#202).</param>
		/// <returns>The unit and the way it went, or null once every unit has played.</returns>
		internal AIStep PlayNextUnit(Battlefield battlefield, UnitCatalog catalog)
		{
			// Taken here rather than in StartTurn, which a game that starts with the AI doesn't call.
			_turnUnits ??= Units.ToList();
			while (_nextUnit < _turnUnits.Count)
			{
				var u = _turnUnits[_nextUnit++];

				// Units destroyed or merged away earlier this turn are gone; units aboard a
				// carrier go where it goes; units that boarded or were dropped this turn are done.
				if (!Units.Contains(u) || u.Carrier != null || u.Moved)
					continue;

				var route = new MoveRoute(battlefield, u);
				_attack ??= _decisions.Create<AttackRequest, AttackResponse>(AttackDecision.DecisionName);
				_service ??= _decisions.Create<ServiceRequest, ServiceResponse>(ServiceDecision.DecisionName);
				new AIUnitTurn(u, battlefield, catalog, _claimedBuildings, _attack, _service).Play();
				return new AIStep(u, route.To(u.Position));
			}
			return null;
		}

		/// <summary>
		/// Ends the AI's turn once its units have played: buys new units with its free
		/// production buildings.
		/// </summary>
		internal void FinishTurn(Battlefield battlefield, UnitCatalog catalog)
		{
			// Buy after moving, so new units wait until next turn and units that
			// stood on a factory no longer block it. A carrier for units that want a
			// lift comes first (#47).
			var carrier = AITransport.BuyCarrier(this, battlefield, catalog);
			if (carrier != null)
				RecordPurchase(carrier);
			AIPurchasing.BuyUnits(this, battlefield, _decisions, catalog);
		}
	}
}
