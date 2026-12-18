using System.Linq;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Session.Actions;
using TBS.Core.Settings;
using TBS.Core.Units;

namespace TBS.Core.Localization
{
	/// <summary>
	/// Localized names for game data. Units, terrains and buildings are identified
	/// by fixed IDs (in Units.json, the map files and the code); these methods look
	/// up the name to show for an ID in Strings.resx, falling back to the ID itself.
	/// </summary>
	public static class DisplayNames
	{
		/// <summary>Name of a unit type such as "Battle Copter" (key Unit_BattleCopter).</summary>
		public static string Unit(string id)
		{
			return Lookup("Unit_", id);
		}

		/// <summary>Name of a terrain type such as "Rough Sea" (key Terrain_RoughSea).</summary>
		public static string Terrain(string id)
		{
			return Lookup("Terrain_", id);
		}

		/// <summary>Name of a building type such as the headquarters (key Building_Headquarter).</summary>
		public static string Building(BuildingType type)
		{
			return Lookup("Building_", type.ToString());
		}

		/// <summary>Name of an AI speed such as "Fast" (key AISpeed_Fast).</summary>
		public static string AISpeed(AISpeed speed)
		{
			return Lookup("AISpeed_", speed.ToString());
		}

		/// <summary>Name of a team such as "Eagles" (key Team_Eagles).</summary>
		internal static string Team(Team team)
		{
			return Lookup("Team_", team.ToString());
		}

		/// <summary>Text of a menu entry, from its ID: one of the GameSession.Action* constants.</summary>
		public static string Action(string id)
		{
			switch (id)
			{
				case GameSession.ActionCancel: return Strings.Action_Cancel;
				case GameSession.ActionEndTurn: return Strings.Action_EndTurn;
				default: return UnitActions.Find(id)?.Label ?? id;
			}
		}

		/// <summary>Name of a weapon (key Weapon_TankGun).</summary>
		internal static string Weapon(Weapon weapon)
		{
			return Lookup("Weapon_", weapon.ToString());
		}

		private static string Lookup(string prefix, string id)
		{
			var key = prefix + new string(id.Where(char.IsLetterOrDigit).ToArray());
			return Strings.ResourceManager.GetString(key, Strings.Culture) ?? id;
		}
	}
}
