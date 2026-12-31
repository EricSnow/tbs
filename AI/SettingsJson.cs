using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TBS.AI
{
	/// <summary>
	/// What the readers of the AI's settings files share (#31, #176): people edit these files
	/// by hand, so comments and trailing commas are allowed, a missing value keeps the
	/// built-in one, and every mistake is reported with where it is.
	/// </summary>
	internal static class SettingsJson
	{
		/// <summary>Parses a settings file: an object whose settings are all among <paramref name="properties"/>.</summary>
		/// <param name="json">The file's text.</param>
		/// <param name="properties">The names of the settings, case-sensitive.</param>
		/// <param name="example">A short valid file, for the message when the text isn't an object.</param>
		/// <exception cref="InvalidDataException">The text isn't valid JSON, isn't an object or has an unknown setting.</exception>
		public static JsonDocument Open(string json, IReadOnlyList<string> properties, string example)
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

			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object)
			{
				document.Dispose();
				throw new InvalidDataException("The file must be an object, such as " + example + ".");
			}
			var unknown = root.EnumerateObject().Select(p => p.Name).FirstOrDefault(name => !properties.Contains(name, StringComparer.Ordinal));
			if (unknown != null)
			{
				document.Dispose();
				throw new InvalidDataException("The file has an unknown setting \"" + unknown + "\". Use " + List(properties) + ".");
			}
			return document;
		}

		/// <summary>A setting that is true or false, or <paramref name="builtIn"/> when it is missing.</summary>
		public static bool ReadBool(JsonElement root, string name, bool builtIn)
		{
			if (!root.TryGetProperty(name, out var value))
				return builtIn;
			if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
				throw new InvalidDataException("\"" + name + "\" must be true or false, not " + value.GetRawText() + ".");
			return value.GetBoolean();
		}

		/// <summary>A setting that is a whole number from <paramref name="least"/> to <paramref name="most"/>, or <paramref name="builtIn"/> when it is missing.</summary>
		public static int ReadNumber(JsonElement root, string name, int least, int most, int builtIn)
		{
			if (!root.TryGetProperty(name, out var value))
				return builtIn;
			if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number < least || number > most)
				throw new InvalidDataException("\"" + name + "\" must be a whole number from " + least + " to " + most + ", not " + value.GetRawText() + ".");
			return number;
		}

		/// <summary>Names for a message: "a, b or c", or just "a" when there is one.</summary>
		public static string List(IReadOnlyList<string> names) =>
			names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " or " + names[names.Count - 1];
	}
}
