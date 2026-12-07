using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TBS.Core.Localization;
using TBS.Core.Settings;
using TBS.UI.Input;

namespace TBS.UI
{
	/// <summary>
	/// The optional on-screen counters shown during a battle: the frame rate, and
	/// debug information (memory, camera position, path length). Both are off by
	/// default; they are switched from the Options page, or with F3 and F4 in battle.
	/// </summary>
	internal sealed class DebugOverlay
	{
		public const Keys ToggleFpsKey = Keys.F3;
		public const Keys ToggleDebugInfoKey = Keys.F4;

		private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

		private int _framesThisSecond;
		private TimeSpan _elapsed = TimeSpan.Zero;

		public bool ShowFps { get; set; }
		public bool ShowDebugInfo { get; set; }

		/// <summary>Frames drawn during the last full second.</summary>
		public int FrameRate { get; private set; }

		public DebugOverlay(bool showFps, bool showDebugInfo)
		{
			ShowFps = showFps;
			ShowDebugInfo = showDebugInfo;
		}

		public static DebugOverlay FromSettings(GeneralSettings settings) =>
			new DebugOverlay(settings.ShowFps, settings.ShowDebugInfo);

		/// <summary>Adds game time; once a second has passed, publishes the frames drawn in it.</summary>
		public void Update(TimeSpan elapsed)
		{
			_elapsed += elapsed;
			if (_elapsed < OneSecond)
				return;

			_elapsed -= OneSecond;
			FrameRate = _framesThisSecond;
			_framesThisSecond = 0;
		}

		/// <summary>Counts one drawn frame.</summary>
		public void FrameDrawn() => _framesThisSecond++;

		/// <summary>
		/// Toggles the counters when F3 (frame rate) or F4 (debug information) is
		/// pressed, and saves the change so the Options page shows the same choice.
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		public bool HandleInput(KeyboardTracker keyboard, SettingsManager settings)
		{
			var changed = false;
			if (keyboard.NewPress(ToggleFpsKey))
			{
				ShowFps = !ShowFps;
				changed = true;
			}
			if (keyboard.NewPress(ToggleDebugInfoKey))
			{
				ShowDebugInfo = !ShowDebugInfo;
				changed = true;
			}
			if (changed)
				Save(settings);
			return changed;
		}

		/// <summary>Why the last save failed, or null if it worked.</summary>
		public string LastSaveError { get; private set; }

		/// <summary>Stores both choices in the general settings, keeping the other settings.</summary>
		/// <returns>Whether they were saved; if not, <see cref="LastSaveError"/> says why.</returns>
		public bool Save(SettingsManager settings)
		{
			var general = settings.Load<GeneralSettings>();
			general.ShowFps = ShowFps;
			general.ShowDebugInfo = ShowDebugInfo;
			var saved = settings.TrySave(general, out var error);
			LastSaveError = error;
			return saved;
		}

		public string FpsText => string.Format(Strings.Overlay_Fps, FrameRate);

		/// <param name="memory">Managed memory in use, in bytes.</param>
		/// <param name="camera">The camera's offset in pixels.</param>
		/// <param name="pathLength">Movement points used by the path to the cursor, or -1 when there is none.</param>
		public static string DebugInfoText(long memory, Vector2 camera, float pathLength) =>
			string.Format(Strings.Overlay_DebugInfo, memory / 1024, camera.X, camera.Y, pathLength);
	}
}
