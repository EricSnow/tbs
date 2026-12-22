using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.IO;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Finds the pictures a skin replaces (#139). Only the paths in art.json are looked
	/// up, so a skin can't make the game read anything else, and every file is checked
	/// before it is used.
	/// </summary>
	internal sealed class SkinResolver
	{
		/// <summary>The largest file a skin may have, in bytes: far more than any of the game's pictures needs.</summary>
		internal const int MaxFileSize = 8 * 1024 * 1024;

		/// <summary>Extensions people may use for a picture, right or wrong.</summary>
		private static readonly string[] PictureExtensions = { "png", "jpg", "jpeg" };

		private readonly IFileSystem _fileSystem;
		private readonly string _directory;
		private readonly List<SkinProblem> _problems = new List<SkinProblem>();

		/// <param name="fileSystem">The disk.</param>
		/// <param name="directory">The skin's folder.</param>
		public SkinResolver(IFileSystem fileSystem, string directory)
		{
			_fileSystem = fileSystem;
			_directory = directory;
		}

		/// <summary>The files that couldn't be used since <see cref="TakeProblems"/>.</summary>
		public IReadOnlyList<SkinProblem> Problems => _problems;

		/// <summary>Returns <see cref="Problems"/> and empties the list.</summary>
		public IReadOnlyList<SkinProblem> TakeProblems()
		{
			var problems = _problems.ToArray();
			_problems.Clear();
			return problems;
		}

		/// <summary>
		/// The skin's file for a picture, or null to use the original: the skin doesn't
		/// replace it, or its file can't be used (see <see cref="Problems"/>).
		/// </summary>
		public byte[] Load(ArtPicture picture)
		{
			var path = PathOf(picture, picture.Extension);
			if (!_fileSystem.FileExists(path))
			{
				if (PictureExtensions.Any(extension => _fileSystem.FileExists(PathOf(picture, extension))))
					_problems.Add(new SkinProblem(picture, SkinProblemKind.WrongExtension));
				return null;
			}

			byte[] file;
			try
			{
				using (var stream = _fileSystem.OpenRead(path))
				{
					if (stream.Length > MaxFileSize)
					{
						_problems.Add(new SkinProblem(picture, SkinProblemKind.TooBig));
						return null;
					}
					file = new byte[stream.Length];
					stream.ReadExactly(file);
				}
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				ReportUnreadable(picture);
				return null;
			}

			var size = ImageHeader.ReadSize(file);
			if (size == null)
			{
				ReportUnreadable(picture);
				return null;
			}
			if (!Fits(picture, size.Value))
			{
				_problems.Add(new SkinProblem(picture, SkinProblemKind.WrongSize, size));
				return null;
			}
			return file;
		}

		/// <summary>Records that a file <see cref="Load"/> returned turned out not to be a whole picture.</summary>
		public void ReportUnreadable(ArtPicture picture) => _problems.Add(new SkinProblem(picture, SkinProblemKind.Unreadable));

		/// <summary>
		/// Whether a picture can be cut into sprites as the original is. A unit's sheet may
		/// also have all the player colours, instead of red and blue only.
		/// </summary>
		private static bool Fits(ArtPicture picture, Point size) =>
			size.X == picture.Width
			&& (size.Y == picture.Height || (picture.RowsPerColour > 0 && size.Y == UnitColours.ExtendedHeight(picture.Height)));

		private string PathOf(ArtPicture picture, string extension) =>
			Path.Combine(_directory, picture.Path.Replace('/', Path.DirectorySeparatorChar) + "." + extension);
	}
}
