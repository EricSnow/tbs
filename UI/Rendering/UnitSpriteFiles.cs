using System.Collections.Generic;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// The sprite file name of each unit type (as named in Units.json), under
	/// <c>Content/Units/Preview</c> and <c>Content/Units/Big</c>.
	/// </summary>
	internal static class UnitSpriteFiles
	{
		public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
		{
			{ "Anti-Air", "AntiAir" },
			{ "Anti-Tank", "AntiTank" },
			{ "Artillery", "Artillery" },
			{ "Battleship", "Battleship" },
			{ "Mech", "Bazooka1" },
			{ "Bomber", "Bomber" },
			{ "Cruise Missile", "CruiseMissile" },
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
			{ "Missile Truck", "Missiles" },
			{ "Bike", "Moto1" },
			{ "Recon", "Recon" },
			{ "Rig", "Rig" },
			{ "Rocket Truck", "Rockets" },
			{ "Seaplane", "Seaplane" },
			{ "Submarine", "Submarine" },
			{ "Tank", "Tank" },
			{ "Transport Copter", "TransHeli" },
			{ "War Tank", "WarTank" }
		};
	}
}
