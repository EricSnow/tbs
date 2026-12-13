using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TBS.AI
{
	/// <summary>
	/// Reads <see cref="PurchaseSettings"/> from JSON (#31), such as the game's
	/// <c>Content/AI/Purchase.json</c>. The format is described in the README
	/// ("AI rules"). People edit these files by hand, so comments and trailing
	/// commas are allowed, names of categories ignore case, a missing value keeps
	/// the built-in one, and every mistake is reported with where it is.
	/// </summary>
	internal static class PurchaseSettingsReader
	{
		private const int Most = 99;

		private static readonly string[] Properties =
		{
			"buyCaptureUnits", "buyMostExpensiveWhenAffordable", "getAheadWhenBehindBy", "getAheadBy", "shareMoney", "tieOrder", "fallback",
		};

		/// <summary>Reads purchase settings from JSON text.</summary>
		/// <exception cref="InvalidDataException">The text isn't valid JSON or valid settings; the message says why and where.</exception>
		public static PurchaseSettings Parse(string json)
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
				if (root.ValueKind != JsonValueKind.Object)
					throw new InvalidDataException("The file must be an object, such as { \"getAheadBy\": 1 }.");
				foreach (var property in root.EnumerateObject())
					if (!Properties.Contains(property.Name, StringComparer.Ordinal))
						throw new InvalidDataException("The file has an unknown setting \"" + property.Name + "\". Use " + List(Properties) + ".");

				var settings = PurchaseSettings.BuiltIn;
				return settings with
				{
					BuyCaptureUnits = ReadBool(root, "buyCaptureUnits", settings.BuyCaptureUnits),
					BuyMostExpensiveWhenAffordable = ReadBool(root, "buyMostExpensiveWhenAffordable", settings.BuyMostExpensiveWhenAffordable),
					GetAheadWhenBehindBy = ReadNumber(root, "getAheadWhenBehindBy", 1, settings.GetAheadWhenBehindBy),
					GetAheadBy = ReadNumber(root, "getAheadBy", 0, settings.GetAheadBy),
					ShareMoney = ReadBool(root, "shareMoney", settings.ShareMoney),
					TieOrder = ReadTieOrder(root, settings.TieOrder),
					Fallback = ReadFallback(root, settings.Fallback),
				};
			}
		}

		private static bool ReadBool(JsonElement root, string name, bool builtIn)
		{
			if (!root.TryGetProperty(name, out var value))
				return builtIn;
			if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
				throw new InvalidDataException("\"" + name + "\" must be true or false, not " + value.GetRawText() + ".");
			return value.GetBoolean();
		}

		private static int ReadNumber(JsonElement root, string name, int least, int builtIn)
		{
			if (!root.TryGetProperty(name, out var value))
				return builtIn;
			if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number < least || number > Most)
				throw new InvalidDataException("\"" + name + "\" must be a whole number from " + least + " to " + Most + ", not " + value.GetRawText() + ".");
			return number;
		}

		private static IReadOnlyList<UnitCategory> ReadTieOrder(JsonElement root, IReadOnlyList<UnitCategory> builtIn)
		{
			if (!root.TryGetProperty("tieOrder", out var value))
				return builtIn;
			var order = ReadList<UnitCategory>(value, "tieOrder", "category");
			var all = Enum.GetValues<UnitCategory>();
			if (order.Count != all.Length || all.Any(c => !order.Contains(c)))
				throw new InvalidDataException("\"tieOrder\" must list Land, Sea and Air once each, in any order.");
			return order;
		}

		private static IReadOnlyList<PurchasePriority> ReadFallback(JsonElement root, IReadOnlyList<PurchasePriority> builtIn)
		{
			if (!root.TryGetProperty("fallback", out var value))
				return builtIn;
			var fallback = ReadList<PurchasePriority>(value, "fallback", "kind of unit",
				PurchasePriority.Land, PurchasePriority.Sea, PurchasePriority.Air, PurchasePriority.Any);
			if (fallback.Distinct().Count() != fallback.Count)
				throw new InvalidDataException("\"fallback\" lists a kind of unit twice.");
			return fallback;
		}

		/// <summary>
		/// Reads a list of an enum's names, ignoring case (numbers aren't names, so
		/// they are refused). Only <paramref name="allowed"/> values when given.
		/// </summary>
		private static List<T> ReadList<T>(JsonElement value, string name, string what, params T[] allowed)
			where T : struct, Enum
		{
			if (value.ValueKind != JsonValueKind.Array)
				throw new InvalidDataException("\"" + name + "\" must be a list, such as [ \"Land\", \"Any\" ].");
			var names = (allowed.Length > 0 ? allowed : Enum.GetValues<T>()).Select(v => v.ToString()).ToList();
			return value.EnumerateArray().Select((item, i) =>
			{
				var text = item.ValueKind == JsonValueKind.String ? item.GetString() : null;
				var match = names.FirstOrDefault(n => string.Equals(n, text, StringComparison.OrdinalIgnoreCase));
				if (match == null)
					throw new InvalidDataException("\"" + name + "\", item " + (i + 1) + ": " + item.GetRawText() + " isn't a " + what + ". Use " + List(names) + ".");
				return Enum.Parse<T>(match);
			}).ToList();
		}

		private static string List(IReadOnlyList<string> names) =>
			string.Join(", ", names.Take(names.Count - 1)) + " or " + names[names.Count - 1];
	}
}
