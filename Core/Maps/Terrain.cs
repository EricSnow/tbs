using System.Collections.Generic;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>A terrain type, such as plains or sea, with its defence and movement costs.</summary>
	public class Terrain
	{
		/// <summary>Terrain type name, such as "Plain" or "Sea".</summary>
		public string Type { get; private set; }
		/// <summary>Defence bonus for a unit standing on it.</summary>
		public int Defense { get; private set; }
		internal bool Hiding { get; private set; }
		internal Dictionary<MoveType, int> MoveCosts { get; private set; }

		internal Terrain(string type, bool hiding, int defense, params int[] costs)
		{
			Type = type;
			Defense = defense;
			Hiding = hiding;
			MoveCosts = new Dictionary<MoveType, int>
			{
				{ MoveType.Infantry, costs[0] },
				{ MoveType.Bazooka, costs[1] },
				{ MoveType.TireA, costs[2] },
				{ MoveType.TireB, costs[3] },
				{ MoveType.Tank, costs[4] },
				{ MoveType.Air, costs[5] },
				{ MoveType.Ship, costs[6] },
				{ MoveType.Transport, costs[7] }
			};
		}

		/// <summary>Whether this counts as sea: open or rough sea, reefs, beaches, sea bridges and mist.</summary>
		public bool IsSea()
		{
			return (Type == "Sea"
				|| Type == "BridgeSea"
				|| Type == "Beach"
				|| Type == "Rough Sea"
				|| Type == "Reef"
				|| Type == "Mist");
		}
		/// <summary>Whether this is a river, or a bridge over one.</summary>
		public bool IsRiver()
		{
			return (Type == "River"
				|| Type == "BridgeRiver");
		}
		/// <summary>Whether this is a road, or a bridge.</summary>
		public bool IsRoad()
		{
			return (Type == "Road"
				|| Type == "BridgeSea"
				|| Type == "BridgeRiver");
		}
	}
}
