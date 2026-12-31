using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TBS.Core.IO;

namespace TBS.Core.Units
{
	/// <summary>
	/// Reads the ranks of veteran units from Ranks.json (#210). The format is described
	/// in the file's header comment.
	/// </summary>
	internal static class RanksReader
	{
		private const string FileName = "Ranks.json";
		private const string RanksName = "ranks";
		private const string AttackName = "attack";
		private const string DefenseName = "defense";

		/// <summary>The highest attack bonus: ten times the damage, far beyond any sensible value, so damage can't overflow.</summary>
		private const int MaxAttack = 1000;

		/// <summary>Reads the ranks from the text of a Ranks.json file.</summary>
		/// <exception cref="InvalidDataException">The file isn't valid JSON, has no list of ranks, or has a rank that can't be read.</exception>
		internal static Ranks Read(string json) => JsonDataFile.Read(json, FileName, Read);

		private static Ranks Read(JsonElement root)
		{
			var properties = JsonDataFile.Properties(root, FileName, new[] { RanksName });
			if (properties.Count == 0 || properties[0].Value.ValueKind != JsonValueKind.Array)
				throw new InvalidDataException($"{FileName} must have \"{RanksName}\": a list of ranks, [ ... ], empty for no ranks.");

			var bonuses = properties[0].Value.EnumerateArray()
				.Select((rank, i) => Bonus(rank, $"{FileName}: rank {i + 1}"))
				.ToList();
			return new Ranks(bonuses);
		}

		private static RankBonus Bonus(JsonElement rank, string where)
		{
			var values = JsonDataFile.Properties(rank, where, new[] { AttackName, DefenseName })
				.ToDictionary(p => p.Key, p => p.Value);
			return new RankBonus(
				Percent(values, AttackName, where, MaxAttack),
				Percent(values, DefenseName, where, 100));
		}

		/// <summary>A whole number from 0 to <paramref name="max"/>, which the rank must have.</summary>
		private static int Percent(Dictionary<string, JsonElement> values, string name, string where, int max)
		{
			if (!values.TryGetValue(name, out var value))
				throw new InvalidDataException($"{where} has no \"{name}\".");
			if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var percent) || percent < 0 || percent > max)
				throw new InvalidDataException($"{where}: \"{name}\" must be a whole number from 0 to {max}, not {value.GetRawText()}.");
			return percent;
		}
	}
}
