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
	internal sealed class PhysicalFileSystem : IFileSystem
	{
		public static readonly PhysicalFileSystem Instance = new PhysicalFileSystem();

		private PhysicalFileSystem()
		{
		}

		public bool FileExists(string path) => File.Exists(path);
		public bool DirectoryExists(string path) => Directory.Exists(path);
		public void CreateDirectory(string path) => Directory.CreateDirectory(path);
		public string[] GetFiles(string directory, string searchPattern) => Directory.GetFiles(directory, searchPattern);
		public DateTime GetLastWriteTimeUtc(string path) => File.GetLastWriteTimeUtc(path);
		public IEnumerable<string> ReadLines(string path) => File.ReadLines(path);
		public void WriteAllText(string path, string contents) => File.WriteAllText(path, contents);
		public void DeleteFile(string path) => File.Delete(path);
		public void MoveFile(string source, string destination, bool overwrite) => File.Move(source, destination, overwrite);
		public Stream OpenRead(string path) => new FileStream(path, FileMode.Open, FileAccess.Read);
		public Stream Create(string path) => new FileStream(path, FileMode.Create, FileAccess.Write);
	}
}
