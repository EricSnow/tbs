using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TBS.UI
{
	/// <summary>
	/// The display settings on the Options screen (#9): the player first chooses them,
	/// then applies them, then keeps them or has them reverted. Only kept settings are
	/// <see cref="Accepted"/>, and so saved.
	/// </summary>
	internal sealed class DisplayChoice
	{
		private readonly IReadOnlyList<Point> _resolutions;

		/// <param name="resolutions">The window sizes to choose from.</param>
		/// <param name="current">The settings in use, whose resolution is one of <paramref name="resolutions"/>.</param>
		public DisplayChoice(IReadOnlyList<Point> resolutions, DisplaySettings current)
		{
			_resolutions = resolutions ?? throw new ArgumentNullException(nameof(resolutions));
			if (IndexOf(current.Resolution) < 0)
				throw new ArgumentException("The current resolution must be one of the choices.", nameof(current));
			Accepted = Chosen = current;
		}

		/// <summary>The settings shown in the menu.</summary>
		public DisplaySettings Chosen { get; private set; }

		/// <summary>The settings in use before the last change, or kept after it: the ones to save.</summary>
		public DisplaySettings Accepted { get; private set; }

		/// <summary>Whether <see cref="Chosen"/> has been applied and waits to be kept or reverted.</summary>
		public bool AwaitingConfirmation { get; private set; }

		/// <summary>Whether the chosen settings differ from the accepted ones.</summary>
		public bool HasChanges => Chosen != Accepted;

		/// <summary>Switches the chosen settings between full screen and a window.</summary>
		public void ToggleFullScreen()
		{
			ThrowIfAwaitingConfirmation();
			Chosen = Chosen with { FullScreen = !Chosen.FullScreen };
		}

		/// <summary>
		/// Moves the chosen resolution <paramref name="step"/> sizes along the list,
		/// wrapping at both ends. Picking a window size switches to a window.
		/// </summary>
		public void StepResolution(int step)
		{
			ThrowIfAwaitingConfirmation();
			var index = Cycle.Step(IndexOf(Chosen.Resolution), step, 0, _resolutions.Count - 1);
			Chosen = new DisplaySettings(false, _resolutions[index]);
		}

		/// <summary>Starts waiting for the player to keep the chosen settings, if they changed anything.</summary>
		/// <returns>Whether there is anything to apply: if so, apply <see cref="Chosen"/>.</returns>
		public bool Apply()
		{
			ThrowIfAwaitingConfirmation();
			AwaitingConfirmation = HasChanges;
			return AwaitingConfirmation;
		}

		/// <summary>Keeps the applied settings, which become the accepted ones.</summary>
		public void Keep()
		{
			ThrowIfNotAwaitingConfirmation();
			Accepted = Chosen;
			AwaitingConfirmation = false;
		}

		/// <summary>Goes back to the accepted settings, which the caller applies again.</summary>
		public void Revert()
		{
			ThrowIfNotAwaitingConfirmation();
			Chosen = Accepted;
			AwaitingConfirmation = false;
		}

		private int IndexOf(Point resolution)
		{
			for (var i = 0; i < _resolutions.Count; i++)
				if (_resolutions[i] == resolution)
					return i;
			return -1;
		}

		private void ThrowIfAwaitingConfirmation()
		{
			if (AwaitingConfirmation)
				throw new InvalidOperationException("Keep or revert the applied settings first.");
		}

		private void ThrowIfNotAwaitingConfirmation()
		{
			if (!AwaitingConfirmation)
				throw new InvalidOperationException("No display settings are waiting to be kept or reverted.");
		}
	}
}
