using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TBS.Core.IO
{
	/// <summary>
	/// Reads the game's JSON data files, such as Units.json (#100). People edit them
	/// by hand, so comments and trailing commas are allowed, and every mistake is
	/// reported with where it is.
	/// </summary>
	internal static class JsonDataFile
	{
		/// <summary>Reads a file's text: <paramref name="read"/> turns its root into data.</summary>
		/// <param name="json">The file's text.</param>
		/// <param name="fileName">The file's name, for the message.</param>
		/// <param name="read">Reads the root, which can't be used after it returns.</param>
		/// <exception cref="InvalidDataException">The text isn't valid JSON, or <paramref name="read"/> refuses it.</exception>
		internal static T Read<T>(string json, string fileName, Func<JsonElement, T> read)
		{
			JsonDocument document;
			try
			{
				document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
			}
			catch (JsonException ex)
			{
				// The exception counts lines from 0, editors from 1.
				throw new InvalidDataException($"{fileName}: line {ex.LineNumber + 1} isn't valid JSON: {ex.Message}", ex);
			}
			using (document)
				return read(document.RootElement);
		}

		/// <summary>
		/// The properties of an object, in the file's order. A name given twice is
		/// refused: JSON would silently keep only one of the two.
		/// </summary>
		/// <param name="element">The object.</param>
		/// <param name="where">What the object is, for the message, such as "Units.json: unit 'Mech'".</param>
		/// <param name="allowed">The names it may have; any when null.</param>
		/// <exception cref="InvalidDataException">It isn't an object, or has a name twice or one that isn't allowed.</exception>
		internal static IReadOnlyList<KeyValuePair<string, JsonElement>> Properties(JsonElement element, string where, IReadOnlyList<string> allowed = null)
		{
			if (element.ValueKind != JsonValueKind.Object)
				throw new InvalidDataException($"{where} must be an object, {{ ... }}, not {element.GetRawText()}.");

			var names = new HashSet<string>();
			var properties = new List<KeyValuePair<string, JsonElement>>();
			foreach (var property in element.EnumerateObject())
			{
				if (!names.Add(property.Name))
					throw new InvalidDataException($"{where} has \"{property.Name}\" twice.");
				if (allowed != null && !allowed.Contains(property.Name, StringComparer.Ordinal))
					throw new InvalidDataException($"{where} has an unknown property \"{property.Name}\". Use {string.Join(", ", allowed)}.");
				properties.Add(KeyValuePair.Create(property.Name, property.Value));
			}
			return properties;
		}
	}
}
