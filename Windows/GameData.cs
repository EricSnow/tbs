using System.Collections.Generic;

namespace TBS
{
	/// <summary>
	/// Static game data shared by the gameplay screen and the map editor.
	/// </summary>
	static class GameData
	{
		/// <summary>
		/// Creates the terrain table. The index of each terrain is the character
		/// used for it in map files ('0'-'9', then 'a', 'b', ...).
		/// Move costs are in the order: Infantry, Bazooka, TireA, TireB, Tank, Air, Ship, Transport.
		/// </summary>
		public static Terrain[] CreateTerrains()
		{
			return new[]
			{
				new Terrain("Plains", false, 1, 1, 1, 2, 1, 1, 1, -1, -1),
				new Terrain("Road", false, 0, 1, 1, 1, 1, 1, 1, -1, -1),
				new Terrain("Wood", true, 3, 1, 1, 3, 3, 2, 1, -1, -1),
				new Terrain("Mountain", false, 4, 2, 1, -1, -1, -1, 1, -1, -1),
				new Terrain("Wasteland", false, 2, 1, 1, 3, 3, 2, 1, -1, -1),
				new Terrain("Ruins", true, 1, 1, 1, 2, 1, 1, 1, -1, -1),
				new Terrain("Sea", false, 0, -1, -1, -1, -1, -1, 1, 1, 1),
				new Terrain("BridgeSea", false, 0, 1, 1, 1, 1, 1, 1, 1, 1),
				new Terrain("BridgeRiver", false, 0, 1, 1, 1, 1, 1, 1, 1, 1),
				new Terrain("River", false, 0, 2, 1, -1, -1, -1, 1, -1, -1),
				new Terrain("Beach", false, 0, 1, 1, 2, 2, 1, 1, -1, 1),
				new Terrain("Rough Sea", false, 0, -1, -1, -1, -1, -1, 1, 2, 2),
				new Terrain("Mist", true, 0, -1, -1, -1, -1, -1, 1, 1, 1),
				new Terrain("Reef", true, 0, -1, -1, -1, -1, -1, 1, 2, 2)
			};
		}

		/// <summary>
		/// Building types, in the order of the type index used in map files.
		/// </summary>
		public static readonly string[] BuildingTypes = { "Headquarter", "City", "Factory", "Port", "Airport" };

		/// <summary>
		/// Maps each unit type (as named in Units.xml) to its sprite file name.
		/// </summary>
		public static readonly IReadOnlyDictionary<string, string> UnitSpriteNames = new Dictionary<string, string>
		{
			{ "Anti-Air", "AntiAir" },
			{ "Anti-Tank", "AntiTank" },
			{ "Artillery", "Artillery" },
			{ "Battleship", "Battleship" },
			{ "Mech", "Bazooka1" },
			{ "Bomber", "Bomber" },
			{ "Carrier", "Carrier" },
			{ "Cruiser", "Cruiser" },
			{ "Duster", "Duster" },
			{ "Fighter", "Fighter" },
			{ "Battle Copter", "FightHeli" },
			{ "Flare", "Flare" },
			{ "Gunboat", "Gunboat" },
			{ "Infantry", "Inf1" },
			{ "Lander", "Lander" },
			{ "Medium Tank", "MediumTank" },
			{ "Missiles", "Missiles" },
			{ "Bike", "Moto1" },
			{ "Recon", "Recon" },
			{ "Rig", "Rig" },
			{ "Rockets", "Rockets" },
			{ "Seaplane", "Seaplane" },
			{ "Submarine", "Submarine" },
			{ "Tank", "Tank" },
			{ "Transport Copter", "TransHeli" },
			{ "War Tank", "WarTank" }
		};
	}
}
