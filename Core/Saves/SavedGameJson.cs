using System.IO;
using System.Text.Json;
using TBS.Core.Localization;

namespace TBS.Core.Saves
{
	/// <summary>Writes a <see cref="SavedGame"/> as JSON text and reads it back.</summary>
	internal static class SavedGameJson
	{
		private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			WriteIndented = true,
			// A value missing from the file is an error, not 0 or false.
			RespectRequiredConstructorParameters = true,
		};

		internal static string Write(SavedGame game) => JsonSerializer.Serialize(game, Options);

		/// <summary>
		/// Reads a saved game. Only the text is checked here; <see cref="SavedGameLoader"/>
		/// checks that the game makes sense.
		/// </summary>
		/// <exception cref="InvalidDataException">The text isn't a saved game, or a newer version of the game wrote it.</exception>
		internal static SavedGame Read(string json)
		{
			try
			{
				// The version comes first: the rest of a newer file may look different.
				using (var document = JsonDocument.Parse(json))
				{
					var version = ReadVersion(document.RootElement);
					if (version > SavedGame.CurrentVersion)
						throw new InvalidDataException(Strings.SaveError_NewerVersion);
					return document.RootElement.Deserialize<SavedGame>(Options);
				}
			}
			catch (JsonException e)
			{
				throw new InvalidDataException(string.Format(Strings.SaveError_Invalid, e.Message), e);
			}
		}

		private static int ReadVersion(JsonElement root)
		{
			if (root.ValueKind == JsonValueKind.Object
				&& root.TryGetProperty("version", out var value)
				&& value.ValueKind == JsonValueKind.Number
				&& value.TryGetInt32(out var version)
				&& version >= 1)
				return version;
			throw new InvalidDataException(string.Format(Strings.SaveError_Invalid, "it has no version"));
		}
	}
}
