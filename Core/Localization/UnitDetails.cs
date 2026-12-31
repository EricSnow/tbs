using System.Collections.Generic;
using System.Linq;
using TBS.Core.Units;

namespace TBS.Core.Localization
{
	/// <summary>
	/// What the information box says about a unit (#33): its life, rank, movement and
	/// gas, weapons and range, in the current language.
	/// </summary>
	internal static class UnitDetails
	{
		/// <summary>
		/// The lines to show, in order: life (with its rank as a veteran, #210, and whether
		/// it defends), movement and gas
		/// (#151), weapons, range. Gas shares the movement line, since the box has room
		/// for four lines.
		/// </summary>
		public static IReadOnlyList<string> Lines(Unit unit)
		{
			var life = string.Format(Strings.UnitInfo_Life, unit.ShownLife, Unit.MaxShownLife);
			if (unit.Rank > 0)
				life += Strings.UnitInfo_Separator + string.Format(Strings.UnitInfo_Rank, unit.Rank);
			if (unit.Defending)
				life += Strings.UnitInfo_Separator + Strings.UnitInfo_Defending;

			var lines = new List<string>
			{
				life,
				string.Format(Strings.UnitInfo_Move, unit.MovingDistance)
					+ Strings.UnitInfo_Separator + string.Format(Strings.UnitInfo_Gas, unit.Gas, unit.Definition.Gas),
				Weapons(unit),
			};
			if (unit.MainWeapon != Weapon.None || unit.SecondaryWeapon != Weapon.None)
				lines.Add(unit.RangeMin == unit.RangeMax
					? string.Format(Strings.UnitInfo_Range, unit.RangeMin)
					: string.Format(Strings.UnitInfo_RangeSpan, unit.RangeMin, unit.RangeMax));
			return lines;
		}

		/// <summary>The weapons, the main one with its ammo left when it can run out.</summary>
		private static string Weapons(Unit unit)
		{
			var names = new List<string>();
			if (unit.MainWeapon != Weapon.None)
				names.Add(unit.Ammo >= 0
					? string.Format(Strings.UnitInfo_WeaponAmmo, DisplayNames.Weapon(unit.MainWeapon), unit.Ammo)
					: DisplayNames.Weapon(unit.MainWeapon));
			if (unit.SecondaryWeapon != Weapon.None)
				names.Add(DisplayNames.Weapon(unit.SecondaryWeapon));
			return names.Count == 0 ? Strings.UnitInfo_NoWeapons : string.Join(Strings.UnitInfo_Separator, names.ToArray());
		}
	}
}
