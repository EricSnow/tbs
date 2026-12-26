using System.IO;

namespace TBS.AI
{
	/// <summary>
	/// Reads <see cref="AttackSettings"/> from JSON (#176), such as the game's
	/// <c>Content/AI/Attack.json</c>. The format is described in <c>AI_SETTINGS.md</c>,
	/// and read as <see cref="SettingsJson"/> says.
	/// </summary>
	internal static class AttackSettingsReader
	{
		/// <summary>The most <see cref="AttackSettings.DestroyBonus"/> can be: the target's whole price again.</summary>
		private const int MostBonus = 100;

		/// <summary>How far <see cref="AttackSettings.MinimumGain"/> may go either way: more than any unit costs.</summary>
		private const int MostGain = 100000;

		private static readonly string[] Properties = { "destroyBonus", "minimumGain" };

		/// <summary>Reads attack settings from JSON text.</summary>
		/// <exception cref="InvalidDataException">The text isn't valid JSON or valid settings; the message says why and where.</exception>
		public static AttackSettings Parse(string json)
		{
			using var document = SettingsJson.Open(json, Properties, "{ \"destroyBonus\": 20 }");
			var root = document.RootElement;
			var settings = AttackSettings.BuiltIn;
			return settings with
			{
				DestroyBonus = SettingsJson.ReadNumber(root, "destroyBonus", 0, MostBonus, settings.DestroyBonus),
				MinimumGain = SettingsJson.ReadNumber(root, "minimumGain", -MostGain, MostGain, settings.MinimumGain),
			};
		}
	}
}
