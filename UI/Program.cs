using System;
using System.Diagnostics.CodeAnalysis;

namespace TBS.UI
{
	/// <summary>
	/// The main class.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Entry point that starts the game.")]
	internal static class Program
	{
		/// <summary>
		/// The main entry point for the application.
		/// </summary>
		[STAThread]
		static void Main()
		{
			using (var game = new TbsGame())
				game.Run();
		}
	}
}
