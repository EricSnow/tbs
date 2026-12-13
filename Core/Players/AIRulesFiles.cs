using System.IO;
using TBS.AI;
using TBS.Core.IO;
using TBS.Core.Localization;

namespace TBS.Core.Players
{
	/// <summary>
	/// Loads the settings of the AI's decisions from the game's <c>Content/AI</c> folder (#31),
	/// one <c>&lt;decision name&gt;.json</c> file per decision, so they can be changed
	/// without recompiling. Missing files mean the built-in settings.
	/// </summary>
	public static class AIRulesFiles
	{
		/// <summary>
		/// The decisions to give AI players, from the game's settings files. Files that
		/// couldn't be used are listed in <see cref="DecisionFactory.Problems"/>.
		/// </summary>
		public static DecisionFactory Load() => Load(PhysicalFileSystem.Instance, GamePaths.AIDirectory);

		/// <summary>
		/// What to tell the player when settings files couldn't be used, or null when
		/// all were fine. The problems themselves are in English, like other data errors.
		/// </summary>
		public static string ProblemsMessage(DecisionFactory decisions) =>
			decisions.Problems.Count == 0 ? null : string.Format(Strings.Error_AISettings, string.Join("\n", decisions.Problems));

		/// <summary>The decisions from the settings files in a folder.</summary>
		internal static DecisionFactory Load(IFileSystem files, string directory) =>
			DecisionFactory.CreateFromFiles(name =>
			{
				var path = Path.Combine(directory, name + ".json");
				return files.FileExists(path) ? string.Join("\n", files.ReadLines(path)) : null;
			});
	}
}
