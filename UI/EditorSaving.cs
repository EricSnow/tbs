using System.Collections.Generic;
using System.Linq;
using TBS.Core.Localization;
using TBS.Core.Maps;

namespace TBS.UI
{
	/// <summary>
	/// Whether the map editor may save a map, from the problems <see cref="MapChecks"/>
	/// found: errors stop the save, warnings ask first.
	/// </summary>
	internal static class EditorSaving
	{
		/// <summary>
		/// The outcome for <paramref name="problems"/>, with the text of its message
		/// box: the errors (or else the warnings), one per line in the order found,
		/// or null when the map can be saved straight away.
		/// </summary>
		public static (EditorSaveOutcome Outcome, string Message) Check(IEnumerable<MapProblem> problems)
		{
			var list = problems.ToList();
			var errors = Messages(list, MapProblemSeverity.Error);
			if (errors.Count > 0)
				return (EditorSaveOutcome.Blocked, Strings.Editor_CannotSave + "\n" + string.Join("\n", errors));

			var warnings = Messages(list, MapProblemSeverity.Warning);
			if (warnings.Count > 0)
				return (EditorSaveOutcome.Confirm, string.Join("\n", warnings) + "\n" + Strings.Editor_SaveAnyway);

			return (EditorSaveOutcome.Save, null);
		}

		private static List<string> Messages(IEnumerable<MapProblem> problems, MapProblemSeverity severity) =>
			problems.Where(p => p.Severity == severity).Select(p => p.Message).ToList();
	}
}
