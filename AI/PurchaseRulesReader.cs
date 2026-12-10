using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TBS.AI
{
	/// <summary>
	/// Reads <see cref="PurchaseRules"/> from JSON (#31), such as the game's
	/// <c>Content/AI/Purchase.json</c>. The format is described in the README
	/// ("AI rules"). People edit these files by hand, so comments and trailing
	/// commas are allowed, names of priorities and categories ignore case, and
	/// every mistake is reported with where it is.
	/// </summary>
	internal static class PurchaseRulesReader
	{
		private static readonly string[] FileProperties = { "rules", "fallback" };
		private static readonly string[] RuleProperties = { "if", "buy", "reason" };
		private static readonly string[] Conditions = { "canAffordMostExpensive", "hasNoUnits", "enemyCanCapture", "enemiesHave", "outnumberedIn" };

		/// <summary>Reads purchase rules from JSON text.</summary>
		/// <exception cref="InvalidDataException">The text isn't valid JSON or valid rules; the message says why and where.</exception>
		public static PurchaseRules Parse(string json)
		{
			if (json == null)
				throw new ArgumentNullException(nameof(json));

			JsonDocument document;
			try
			{
				document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
			}
			catch (JsonException ex)
			{
				throw new InvalidDataException("This isn't valid JSON: " + ex.Message, ex);
			}

			using (document)
			{
				var root = document.RootElement;
				Expect(root, JsonValueKind.Object, "The file", "an object with \"rules\" and \"fallback\"");
				CheckNames(root, FileProperties, "The file", "property");

				if (!root.TryGetProperty("rules", out var rulesElement))
					throw new InvalidDataException("The file has no \"rules\".");
				Expect(rulesElement, JsonValueKind.Array, "\"rules\"", "a list");
				var rules = rulesElement.EnumerateArray().Select((rule, i) => ReadRule(rule, i + 1)).ToList();
				if (rules.Count == 0)
					throw new InvalidDataException("\"rules\" is empty: there must be at least one rule.");
				if (rules[rules.Count - 1].When != PurchaseCondition.Always)
					throw new InvalidDataException("The last rule (rule " + rules.Count + ") must have no \"if\", so that a priority is always chosen.");

				var fallback = new List<PurchasePriority>();
				if (root.TryGetProperty("fallback", out var fallbackElement))
				{
					Expect(fallbackElement, JsonValueKind.Array, "\"fallback\"", "a list");
					fallback.AddRange(fallbackElement.EnumerateArray().Select((p, i) => ReadEnum<PurchasePriority>(p, "\"fallback\", item " + (i + 1), "priority")));
					if (fallback.Contains(PurchasePriority.None))
						throw new InvalidDataException("\"fallback\" can't contain None: it never buys anything.");
				}

				return new PurchaseRules(rules, fallback);
			}
		}

		private static PurchaseRule ReadRule(JsonElement rule, int number)
		{
			var where = "Rule " + number;
			Expect(rule, JsonValueKind.Object, where, "an object with \"if\", \"buy\" and \"reason\"");
			CheckNames(rule, RuleProperties, where, "property");

			if (!rule.TryGetProperty("buy", out var buy))
				throw new InvalidDataException(where + " has no \"buy\".");
			var priority = ReadEnum<PurchasePriority>(buy, where + ", \"buy\"", "priority");

			var reason = "rule " + number;
			if (rule.TryGetProperty("reason", out var reasonElement))
			{
				Expect(reasonElement, JsonValueKind.String, where + ", \"reason\"", "text");
				reason = reasonElement.GetString();
			}

			var when = PurchaseCondition.Always;
			if (rule.TryGetProperty("if", out var conditions))
				when = ReadCondition(conditions, where + ", \"if\"");
			return new PurchaseRule(when, priority, reason);
		}

		private static PurchaseCondition ReadCondition(JsonElement conditions, string where)
		{
			Expect(conditions, JsonValueKind.Object, where, "an object of conditions");
			CheckNames(conditions, Conditions, where, "condition");
			return new PurchaseCondition
			{
				CanAffordMostExpensive = ReadBool(conditions, "canAffordMostExpensive", where),
				HasNoUnits = ReadBool(conditions, "hasNoUnits", where),
				EnemyCanCapture = ReadBool(conditions, "enemyCanCapture", where),
				EnemiesHave = ReadCategory(conditions, "enemiesHave", where),
				OutnumberedIn = ReadCategory(conditions, "outnumberedIn", where),
			};
		}

		private static bool? ReadBool(JsonElement conditions, string name, string where)
		{
			if (!conditions.TryGetProperty(name, out var value))
				return null;
			if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
				throw new InvalidDataException(where + ", \"" + name + "\" must be true or false, not " + value.GetRawText() + ".");
			return value.GetBoolean();
		}

		private static UnitCategory? ReadCategory(JsonElement conditions, string name, string where) =>
			conditions.TryGetProperty(name, out var value)
				? ReadEnum<UnitCategory>(value, where + ", \"" + name + "\"", "category")
				: (UnitCategory?)null;

		/// <summary>Reads one of an enum's names, ignoring case (numbers aren't names, so they are refused).</summary>
		private static T ReadEnum<T>(JsonElement value, string where, string what)
			where T : struct, Enum
		{
			var names = Enum.GetNames<T>();
			var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
			var name = names.FirstOrDefault(n => string.Equals(n, text, StringComparison.OrdinalIgnoreCase));
			if (name == null)
				throw new InvalidDataException(where + ": " + value.GetRawText() + " isn't a " + what + ". Use " + List(names) + ".");
			return Enum.Parse<T>(name);
		}

		private static void Expect(JsonElement element, JsonValueKind kind, string where, string what)
		{
			if (element.ValueKind != kind)
				throw new InvalidDataException(where + " must be " + what + ".");
		}

		/// <summary>Refuses misspelt or unknown names, which would otherwise be silently ignored.</summary>
		private static void CheckNames(JsonElement element, string[] allowed, string where, string what)
		{
			foreach (var property in element.EnumerateObject())
				if (!allowed.Contains(property.Name, StringComparer.Ordinal))
					throw new InvalidDataException(where + " has an unknown " + what + " \"" + property.Name + "\". Use " + List(allowed) + ".");
		}

		private static string List(IReadOnlyList<string> names) =>
			string.Join(", ", names.Take(names.Count - 1)) + " or " + names[names.Count - 1];
	}
}
