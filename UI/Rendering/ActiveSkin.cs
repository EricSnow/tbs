using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using TBS.Core.Localization;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// The skin the game is drawn with (#139), and what to tell the player about its files
	/// that can't be used.
	/// </summary>
	internal sealed class ActiveSkin
	{
		/// <summary>How many problems the message lists: more wouldn't fit in the smallest window.</summary>
		internal const int MaxProblemsShown = 5;

		private readonly SkinStore _store;
		private readonly ILogger _log;
		private readonly HashSet<SkinProblem> _told = new HashSet<SkinProblem>();

		/// <param name="store">The player's skins.</param>
		/// <param name="log">Where a missing skin and unusable files are logged.</param>
		public ActiveSkin(SkinStore store, ILogger log)
		{
			_store = store;
			_log = log;
		}

		/// <summary>The skin's name, or <see cref="SkinStore.Default"/>.</summary>
		public string Name { get; private set; } = SkinStore.Default;

		/// <summary>The skin's files, or null for the game's own art.</summary>
		public SkinResolver Files { get; private set; }

		/// <summary>
		/// Changes the skin. If the player has no skin with that name (any more), the
		/// game's own art is used.
		/// </summary>
		/// <returns>Whether the skin is another one than before.</returns>
		public bool Choose(string name)
		{
			if (string.IsNullOrEmpty(name))
				name = SkinStore.Default;
			else if (!_store.Exists(name))
			{
				_log.LogWarning("There is no skin called {Skin} in {Directory}, so the game's own art is used", name, _store.Directory);
				name = SkinStore.Default;
			}
			if (name == Name)
				return false;

			Name = name;
			Files = name == SkinStore.Default ? null : _store.Open(name);
			_told.Clear();
			return true;
		}

		/// <summary>
		/// What to tell the player about files that turned out to be unusable since the last
		/// time, or null if there are none. Each problem is told, and logged, once.
		/// </summary>
		public string TakeProblemsMessage()
		{
			if (Files == null)
				return null;
			var problems = Files.TakeProblems().Where(_told.Add).ToList();
			if (problems.Count == 0)
				return null;

			foreach (var problem in problems)
				_log.LogWarning("The skin {Skin} can't replace {Picture}, so the original is used: {Problem} {Size}",
					Name, problem.Picture.FileName, problem.Kind, problem.Size);

			var lines = problems.Take(MaxProblemsShown).Select(Describe).ToList();
			if (problems.Count > MaxProblemsShown)
				lines.Add(string.Format(Strings.Skin_MoreProblems, problems.Count - MaxProblemsShown));
			return string.Format(Strings.Skin_Problems, Name, string.Join("\n", lines));
		}

		private static string Describe(SkinProblem problem)
		{
			var picture = problem.Picture;
			switch (problem.Kind)
			{
				case SkinProblemKind.WrongExtension:
					return string.Format(Strings.Skin_WrongExtension, picture.Path, picture.Extension);
				case SkinProblemKind.TooBig:
					return string.Format(Strings.Skin_TooBig, picture.FileName, SkinResolver.MaxFileSize / (1024 * 1024));
				case SkinProblemKind.Unreadable:
					return string.Format(Strings.Skin_Unreadable, picture.FileName);
				case SkinProblemKind.WrongSize:
					var size = problem.Size.Value;
					return string.Format(Strings.Skin_WrongSize, picture.FileName, size.X, size.Y, picture.Width, picture.Height);
				default:
					throw new ArgumentOutOfRangeException(nameof(problem), problem.Kind, "Unknown kind of problem.");
			}
		}
	}
}
