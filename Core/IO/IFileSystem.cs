using System;
using System.Collections.Generic;
using System.IO;

namespace TBS.Core.IO
{
	/// <summary>
	/// The file operations the game uses. Code that reads or writes files takes an
	/// <see cref="IFileSystem"/> so that tests can replace the disk with a fake.
	/// </summary>
	internal interface IFileSystem
	{
		bool FileExists(string path);
		bool DirectoryExists(string path);
		void CreateDirectory(string path);

		/// <summary>Full paths of the files in a directory that match a pattern such as "*.txt".</summary>
		string[] GetFiles(string directory, string searchPattern);

		/// <summary>When a file was last written, in UTC.</summary>
		DateTime GetLastWriteTimeUtc(string path);

		IEnumerable<string> ReadLines(string path);
		void WriteAllText(string path, string contents);
		void DeleteFile(string path);

		/// <summary>Moves a file, replacing the destination if <paramref name="overwrite"/> is true.</summary>
		void MoveFile(string source, string destination, bool overwrite);

		/// <summary>Opens an existing file for reading.</summary>
		Stream OpenRead(string path);

		/// <summary>Creates a file, or truncates an existing one, for writing.</summary>
		Stream Create(string path);
	}
}
