using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TBS.AI;
using TBS.Core.Players;

namespace TBS.Core.Units
{
	/// <summary>
	/// Reads the damage chart from DamageChart.xml (#90). The format is described
	/// in the file's header comment.
	/// </summary>
	/// <remarks>
	/// For each attacker, a default per grouping of defenders (land, sea, air) and
	/// overrides for single defenders, so a new unit doesn't need a line against
	/// every other one. A missing or empty value falls back to the default, and a
	/// missing default means the attacker can't hit that grouping.
	/// </remarks>
	internal static class DamageChart
	{
		private const string FileName = "DamageChart.xml";

		/// <summary>Can't hit with either weapon.</summary>
		internal static readonly (int Main, int Secondary) None = (-1, -1);

		private static readonly string[] AttackerAttributes = { "Type", "DefaultLand", "DefaultSea", "DefaultAir" };
		private static readonly string[] AgainstAttributes = { "Type", "Damage" };

		/// <summary>
		/// The damage every unit does to every unit, defaults and overrides resolved.
		/// </summary>
		/// <exception cref="InvalidDataException">The chart names a type that isn't a unit, names one twice, or has a value that can't be read.</exception>
		public static Dictionary<(string Attacker, string Defender), (int Main, int Secondary)> Read(
			XDocument doc, IReadOnlyDictionary<string, UnitDefinition> units)
		{
			var root = doc.Root;
			if (root == null || root.Name != "DamageChart")
				throw new InvalidDataException(FileName + ": the root must be <DamageChart>.");

			var attackers = new Dictionary<string, XElement>();
			foreach (var element in root.Elements())
			{
				Expect(element, "Attacker", "<DamageChart>");
				CheckAttributes(element, AttackerAttributes);
				var type = UnitType(element, units, "an <Attacker>");
				if (!attackers.TryAdd(type, element))
					throw new InvalidDataException($"{FileName}: '{type}' is an <Attacker> twice.");
			}

			var chart = new Dictionary<(string, string), (int, int)>();
			foreach (var attacker in units.Keys)
			{
				attackers.TryGetValue(attacker, out var element);
				var damage = element == null ? new Dictionary<string, (int, int)?>() : Damage(element, attacker, units);
				// Every default is read, even one that no defender ends up using, so a mistake is always reported.
				var defaults = Enum.GetValues<UnitCategory>().ToDictionary(
					grouping => grouping,
					grouping => Value(element?.Attribute("Default" + grouping)?.Value, $"'{attacker}', Default{grouping}") ?? None);
				foreach (var defender in units)
				{
					var value = damage.TryGetValue(defender.Key, out var own) && own.HasValue
						? own.Value
						: defaults[AIPurchasing.CategoryOf(defender.Value.MovementType)];
					chart.Add((attacker, defender.Key), value);
				}
			}
			return chart;
		}

		/// <summary>An attacker's <c>&lt;Against&gt;</c> lines: defender to value, null where the value is empty.</summary>
		private static Dictionary<string, (int, int)?> Damage(XElement attacker, string type, IReadOnlyDictionary<string, UnitDefinition> units)
		{
			var damage = new Dictionary<string, (int, int)?>();
			foreach (var against in attacker.Elements())
			{
				Expect(against, "Against", $"<Attacker Type=\"{type}\">");
				CheckAttributes(against, AgainstAttributes);
				var defender = UnitType(against, units, $"an <Against> of '{type}'");
				if (!damage.TryAdd(defender, Value(against.Attribute("Damage")?.Value, $"'{type}' against '{defender}'")))
					throw new InvalidDataException($"{FileName}: '{type}' has two <Against> lines for '{defender}'.");
			}
			return damage;
		}

		/// <summary>
		/// Reads "main/secondary", each a whole number or "-", or a lone "-" for
		/// neither. Null for a missing or empty value, which falls back.
		/// </summary>
		internal static (int Main, int Secondary)? Value(string text, string where)
		{
			if (string.IsNullOrWhiteSpace(text))
				return null;
			text = text.Trim();
			if (text == "-")
				return None;
			var parts = text.Split('/');
			if (parts.Length == 2 && TryPart(parts[0], out var main) && TryPart(parts[1], out var secondary))
				return (main, secondary);
			throw new InvalidDataException($"{FileName}: {where}: \"{text}\" isn't a damage value. "
				+ "Write main/secondary, such as \"55/0\" or \"-/45\", or \"-\" when it can't attack.");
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

		private static void Expect(XElement element, string name, string parent)
		{
			if (element.Name != name)
				throw new InvalidDataException($"{FileName}: <{element.Name}> can't be in {parent}; only <{name}>.");
		}

		/// <summary>Unknown attributes are refused, so a misspelt default isn't silently ignored.</summary>
		private static void CheckAttributes(XElement element, string[] allowed)
		{
			var unknown = element.Attributes().FirstOrDefault(a => !allowed.Contains(a.Name.LocalName, StringComparer.Ordinal));
			if (unknown != null)
				throw new InvalidDataException($"{FileName}: <{element.Name}> has an unknown attribute '{unknown.Name}'. Use {string.Join(", ", allowed)}.");
		}

		private static string UnitType(XElement element, IReadOnlyDictionary<string, UnitDefinition> units, string what)
		{
			var type = element.Attribute("Type")?.Value;
			if (string.IsNullOrEmpty(type))
				throw new InvalidDataException($"{FileName}: {what} has no Type.");
			if (!units.ContainsKey(type))
				throw new InvalidDataException($"{FileName}: {what} names '{type}', which is not a unit in Units.xml.");
			return type;
		}
	}
}
