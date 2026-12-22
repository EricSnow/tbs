using System;
using System.Collections.Generic;
using System.IO;

namespace TBS.Core.IO
{
	/// <summary>
	/// The file operations the game uses. Code that reads or writes files takes an
	/// <see cref="IFileSystem"/> so that tests can replace the disk with a fake.
	/// </summary>
	public interface IFileSystem
	{
		/// <summary>Whether there is a file at a path.</summary>
		bool FileExists(string path);

		/// <summary>Whether there is a directory at a path.</summary>
		bool DirectoryExists(string path);

		/// <summary>Creates a directory, and those above it, unless it exists.</summary>
		void CreateDirectory(string path);

		/// <summary>Full paths of the files in a directory that match a pattern such as "*.txt".</summary>
		string[] GetFiles(string directory, string searchPattern);

		/// <summary>Full paths of the directories directly in a directory.</summary>
		string[] GetDirectories(string directory);

		/// <summary>When a file was last written, in UTC.</summary>
		DateTime GetLastWriteTimeUtc(string path);

		/// <summary>The lines of a text file.</summary>
		IEnumerable<string> ReadLines(string path);

		/// <summary>Creates a text file, or replaces an existing one.</summary>
		void WriteAllText(string path, string contents);

		/// <summary>Deletes a file, if it exists.</summary>
		void DeleteFile(string path);

		/// <summary>Moves a file, replacing the destination if <paramref name="overwrite"/> is true.</summary>
		void MoveFile(string source, string destination, bool overwrite);

		/// <summary>Opens an existing file for reading.</summary>
		Stream OpenRead(string path);

		/// <summary>Creates a file, or truncates an existing one, for writing.</summary>
		Stream Create(string path);
	}
}
