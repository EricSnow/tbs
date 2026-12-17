using System;
using Microsoft.Extensions.Logging;

namespace TBS.Core.IO
{
	/// <summary>Replaces files so that a failed write leaves the old file as it was.</summary>
	internal static class SafeFileWriter
	{
		/// <summary>Writes the text next to the file, then puts it in the file's place.</summary>
		/// <param name="fileSystem">The disk.</param>
		/// <param name="path">The file to create or replace; its folder must exist.</param>
		/// <param name="contents">The file's new text.</param>
		/// <param name="log">Where to say that a temporary file was left behind.</param>
		internal static void Write(IFileSystem fileSystem, string path, string contents, ILogger log)
		{
			var temporary = path + ".tmp";
			try
			{
				fileSystem.WriteAllText(temporary, contents);
				fileSystem.MoveFile(temporary, path, true);
			}
			catch (Exception)
			{
				try
				{
					fileSystem.DeleteFile(temporary);
				}
				catch (Exception e)
				{
					// Leave it; the next save overwrites it.
					log.LogWarning(e, "The temporary file {Path} couldn't be deleted", temporary);
				}
				throw;
			}
		}
	}
}
