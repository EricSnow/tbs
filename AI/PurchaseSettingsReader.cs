using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TBS.AI
{
	/// <summary>
	/// Reads <see cref="PurchaseSettings"/> from JSON (#31), such as the game's
	/// <c>Content/AI/Purchase.json</c>. The format is described in
	/// <c>AI_SETTINGS.md</c>. Names of categories ignore case; the rest is as in
	/// <see cref="SettingsJson"/>.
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
			using var document = SettingsJson.Open(json, Properties, "{ \"getAheadBy\": 1 }");
			var root = document.RootElement;
			var settings = PurchaseSettings.BuiltIn;
			return settings with
			{
				BuyCaptureUnits = SettingsJson.ReadBool(root, "buyCaptureUnits", settings.BuyCaptureUnits),
				BuyMostExpensiveWhenAffordable = SettingsJson.ReadBool(root, "buyMostExpensiveWhenAffordable", settings.BuyMostExpensiveWhenAffordable),
				GetAheadWhenBehindBy = SettingsJson.ReadNumber(root, "getAheadWhenBehindBy", 1, Most, settings.GetAheadWhenBehindBy),
				GetAheadBy = SettingsJson.ReadNumber(root, "getAheadBy", 0, Most, settings.GetAheadBy),
				ShareMoney = SettingsJson.ReadBool(root, "shareMoney", settings.ShareMoney),
				TieOrder = ReadTieOrder(root, settings.TieOrder),
				Fallback = ReadFallback(root, settings.Fallback),
			};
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
					throw new InvalidDataException("\"" + name + "\", item " + (i + 1) + ": " + item.GetRawText() + " isn't a " + what + ". Use " + SettingsJson.List(names) + ".");
				return Enum.Parse<T>(match);
			}).ToList();
		}
	}
}
