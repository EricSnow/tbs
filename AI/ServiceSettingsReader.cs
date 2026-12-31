using System.IO;

namespace TBS.AI
{
	/// <summary>
	/// Reads <see cref="ServiceSettings"/> from JSON (#201), such as the game's
	/// <c>Content/AI/Service.json</c>. The format is described in <c>AI_SETTINGS.md</c>,
	/// and read as <see cref="SettingsJson"/> says.
	/// </summary>
	internal static class ServiceSettingsReader
	{
		private static readonly string[] Properties = { "goBackAtLife" };

		/// <summary>Reads service settings from JSON text.</summary>
		/// <exception cref="InvalidDataException">The text isn't valid JSON or valid settings; the message says why and where.</exception>
		public static ServiceSettings Parse(string json)
		{
			using var document = SettingsJson.Open(json, Properties, "{ \"goBackAtLife\": 30 }");
			var settings = ServiceSettings.BuiltIn;
			return settings with
			{
				GoBackAtLife = SettingsJson.ReadNumber(document.RootElement, "goBackAtLife", 0, 100, settings.GoBackAtLife),
			};
		}
	}
}
