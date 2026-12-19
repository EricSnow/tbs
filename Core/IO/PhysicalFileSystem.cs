using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace TBS.Core.IO
{
	/// <summary>
	/// <see cref="IFileSystem"/> backed by the real disk.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Thin pass-through to System.IO.")]
	public sealed class PhysicalFileSystem : IFileSystem
	{
		/// <summary>The only one needed: it has no state.</summary>
		public static readonly PhysicalFileSystem Instance = new PhysicalFileSystem();

		private PhysicalFileSystem()
		{
		}

		/// <inheritdoc/>
		public bool FileExists(string path) => File.Exists(path);
		/// <inheritdoc/>
		public bool DirectoryExists(string path) => Directory.Exists(path);
		/// <inheritdoc/>
		public void CreateDirectory(string path) => Directory.CreateDirectory(path);
		/// <inheritdoc/>
		public string[] GetFiles(string directory, string searchPattern) => Directory.GetFiles(directory, searchPattern);
		/// <inheritdoc/>
		public string[] GetDirectories(string directory) => Directory.GetDirectories(directory);
		/// <inheritdoc/>
		public DateTime GetLastWriteTimeUtc(string path) => File.GetLastWriteTimeUtc(path);
		/// <inheritdoc/>
		public IEnumerable<string> ReadLines(string path) => File.ReadLines(path);
		/// <inheritdoc/>
		public void WriteAllText(string path, string contents) => File.WriteAllText(path, contents);
		/// <inheritdoc/>
		public void DeleteFile(string path) => File.Delete(path);
		/// <inheritdoc/>
		public void MoveFile(string source, string destination, bool overwrite) => File.Move(source, destination, overwrite);
		/// <inheritdoc/>
		public Stream OpenRead(string path) => new FileStream(path, FileMode.Open, FileAccess.Read);
		/// <inheritdoc/>
		public Stream Create(string path) => new FileStream(path, FileMode.Create, FileAccess.Write);
	}
}
