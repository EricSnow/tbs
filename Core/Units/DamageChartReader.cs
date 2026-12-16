using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using TBS.AI;
using TBS.Core.IO;
using TBS.Core.Players;

namespace TBS.Core.Units
{
	/// <summary>
	/// Reads the damage chart from DamageChart.json (#90, #100). The format is described
	/// in the file's header comment.
	/// </summary>
	/// <remarks>
	/// For each attacker, a default per grouping of defenders (land, sea, air) and
	/// overrides for single defenders, so a new unit doesn't need a line against
	/// every other one. A missing, null or empty value falls back to the default, and a
	/// missing default means the attacker can't hit that grouping.
	/// </remarks>
	internal static class DamageChartReader
	{
		private const string FileName = "DamageChart.json";
		private const string Against = "against";

		/// <summary>Can't hit with either weapon.</summary>
		internal static readonly (int Main, int Secondary) None = (-1, -1);

		private static readonly string[] AttackerNames = { "defaultLand", "defaultSea", "defaultAir", Against };

		/// <summary>
		/// The damage every unit does to every unit, defaults and overrides resolved.
		/// </summary>
		/// <exception cref="InvalidDataException">The file isn't valid JSON, names a type that isn't a unit, names one twice, or has a value that can't be read.</exception>
		internal static Dictionary<(string Attacker, string Defender), (int Main, int Secondary)> Read(
			string json, IReadOnlyDictionary<string, UnitDefinition> units) =>
			JsonDataFile.Read(json, FileName, root => Read(root, units));

		private static Dictionary<(string, string), (int, int)> Read(JsonElement root, IReadOnlyDictionary<string, UnitDefinition> units)
		{
			var attackers = ByUnit(root, FileName, units);
			var chart = new Dictionary<(string, string), (int, int)>();
			foreach (var attacker in units.Keys)
			{
				var properties = attackers.TryGetValue(attacker, out var element)
					? new Dictionary<string, JsonElement>(JsonDataFile.Properties(element, $"{FileName}: '{attacker}'", AttackerNames))
					: new Dictionary<string, JsonElement>();
				// Every default is read, even one that no defender ends up using, so a mistake is always reported.
				var defaults = Enum.GetValues<UnitCategory>().ToDictionary(
					grouping => grouping,
					grouping => properties.TryGetValue("default" + grouping, out var value)
						? Value(value, $"'{attacker}', default{grouping}") ?? None
						: None);
				var damage = properties.TryGetValue(Against, out var against)
					? ByUnit(against, $"{FileName}: '{attacker}', {Against}", units)
						.ToDictionary(d => d.Key, d => Value(d.Value, $"'{attacker}' against '{d.Key}'"))
					: new Dictionary<string, (int, int)?>();
				foreach (var defender in units)
					chart.Add((attacker, defender.Key),
						damage.GetValueOrDefault(defender.Key) ?? defaults[AIPurchasing.CategoryOf(defender.Value.MovementType)]);
			}
			return chart;
		}

		/// <summary>An object's values by unit type; refuses a name that isn't a unit.</summary>
		private static Dictionary<string, JsonElement> ByUnit(JsonElement element, string where, IReadOnlyDictionary<string, UnitDefinition> units)
		{
			var byUnit = new Dictionary<string, JsonElement>(JsonDataFile.Properties(element, where));
			var unknown = byUnit.Keys.FirstOrDefault(type => !units.ContainsKey(type));
			if (unknown != null)
				throw new InvalidDataException($"{where} names '{unknown}', which is not a unit in Units.json.");
			return byUnit;
		}

		/// <summary>
		/// Reads "main/secondary", each a whole number or "-", or a lone "-" for
		/// neither. Null for a null or empty value, which falls back.
		/// </summary>
		private static (int Main, int Secondary)? Value(JsonElement value, string where)
		{
			if (value.ValueKind == JsonValueKind.Null)
				return null;
			if (value.ValueKind == JsonValueKind.String)
			{
				var text = value.GetString().Trim();
				if (text == "")
					return null;
				if (text == "-")
					return None;
				var parts = text.Split('/');
				if (parts.Length == 2 && TryPart(parts[0], out var main) && TryPart(parts[1], out var secondary))
					return (main, secondary);
			}
			throw new InvalidDataException($"{FileName}: {where}: {value.GetRawText()} isn't a damage value. "
				+ "Write \"main/secondary\", such as \"55/0\" or \"-/45\", or \"-\" when it can't attack.");
		}

		private static bool TryPart(string text, out int value)
		{
			text = text.Trim();
			if (text == "-")
			{
				value = -1;
				return true;
			}
			return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
		}
	}
}
