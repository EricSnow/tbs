using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text.Json;
using TBS.Core;
using TBS.Core.IO;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Every picture the game draws, read from art.json (#139). The format is described
	/// in the file's header comment.
	/// </summary>
	internal sealed class ArtManifest
	{
		private const string FileName = "art.json";

		private static readonly string[] Extensions = { "png", "jpg" };
		private static readonly string[] Names = { "path", "extension", "width", "height", "frames", "versions", "rowsPerColour" };

		private readonly Dictionary<string, ArtPicture> _byPath;

		private ArtManifest(IReadOnlyList<ArtPicture> pictures, IReadOnlyList<string> unused)
		{
			Pictures = pictures;
			Unused = unused;
			_byPath = pictures.ToDictionary(p => p.Path, StringComparer.Ordinal);
		}

		/// <summary>The pictures the game draws, in the file's order.</summary>
		public IReadOnlyList<ArtPicture> Pictures { get; }

		/// <summary>File names of the pictures that are in the content folder but never drawn.</summary>
		public IReadOnlyList<string> Unused { get; }

		/// <summary>A picture, by its path without the extension.</summary>
		/// <exception cref="KeyNotFoundException">The game has no such picture.</exception>
		public ArtPicture For(string path) =>
			_byPath.TryGetValue(path, out var picture) ? picture : throw new KeyNotFoundException($"{FileName} has no picture \"{path}\".");

		/// <summary>Reads the manifest the game ships with.</summary>
		[ExcludeFromCodeCoverage(Justification = "Reads the file next to the game; Parse does the work.")]
		public static ArtManifest Load() => Parse(File.ReadAllText(Path.Combine(GamePaths.ContentDirectory, FileName)));

		/// <summary>Reads a manifest from its text.</summary>
		/// <exception cref="InvalidDataException">The text isn't valid JSON, or an entry is wrong; the message says why and where.</exception>
		internal static ArtManifest Parse(string json) => JsonDataFile.Read(json, FileName, Read);

		private static ArtManifest Read(JsonElement root)
		{
			var lists = new Dictionary<string, JsonElement>(JsonDataFile.Properties(root, FileName, new[] { "pictures", "unused" }));
			var pictures = Items(lists, "pictures").Select((item, i) => ReadPicture(item, $"{FileName}: picture {i + 1}")).ToList();
			var twice = pictures.GroupBy(p => p.Path, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
			if (twice != null)
				throw new InvalidDataException($"{FileName} has the picture \"{twice.Key}\" twice.");
			return new ArtManifest(pictures, Items(lists, "unused").Select(item => Text(item, $"{FileName}: \"unused\"")).ToList());
		}

		private static IEnumerable<JsonElement> Items(Dictionary<string, JsonElement> lists, string name)
		{
			if (!lists.TryGetValue(name, out var list) || list.ValueKind != JsonValueKind.Array)
				throw new InvalidDataException($"{FileName} needs a list called \"{name}\".");
			return list.EnumerateArray();
		}

		private static ArtPicture ReadPicture(JsonElement element, string where)
		{
			var properties = new Dictionary<string, JsonElement>(JsonDataFile.Properties(element, where, Names));
			JsonElement Required(string name) =>
				properties.TryGetValue(name, out var value) ? value : throw new InvalidDataException($"{where} has no \"{name}\".");

			var path = Text(Required("path"), $"{where}: \"path\"");
			where = $"{FileName}: picture \"{path}\"";
			int Count(string name)
			{
				var value = Required(name);
				if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number < 1)
					throw new InvalidDataException($"{where}: \"{name}\" must be a whole number, 1 or more, not {value.GetRawText()}.");
				return number;
			}

			var extension = Text(Required("extension"), $"{where}: \"extension\"");
			if (!Extensions.Contains(extension, StringComparer.Ordinal))
				throw new InvalidDataException($"{where}: \"extension\" must be {string.Join(" or ", Extensions)}, not \"{extension}\".");

			var picture = new ArtPicture(path, extension, Count("width"), Count("height"), Count("frames"), Count("versions"),
				properties.ContainsKey("rowsPerColour") ? Count("rowsPerColour") : 0);
			if (picture.Width % picture.Frames != 0)
				throw new InvalidDataException($"{where}: {picture.Width} pixels can't be {picture.Frames} frames wide.");
			if (picture.Height % picture.Versions != 0)
				throw new InvalidDataException($"{where}: {picture.Height} pixels can't be {picture.Versions} versions tall.");
			if (picture.RowsPerColour > 0 && picture.Versions != UnitColours.SheetColours * picture.RowsPerColour)
				throw new InvalidDataException($"{where}: {picture.Versions} versions aren't {UnitColours.SheetColours} colours of {picture.RowsPerColour} rows.");
			return picture;
		}

		private static string Text(JsonElement value, string where)
		{
			var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
			return string.IsNullOrWhiteSpace(text) ? throw new InvalidDataException($"{where} must be a text, not {value.GetRawText()}.") : text;
		}
	}
}
