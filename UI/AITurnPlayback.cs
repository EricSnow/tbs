using System;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Settings;

namespace TBS.UI
{
	/// <summary>
	/// Shows the AI players' turns one unit at a time (#22): plays a step, lets the
	/// screen slide the unit, waits a moment, then plays the next step. It is driven
	/// by <see cref="Update"/> every frame, so the game loop never waits for the AI.
	/// </summary>
	internal sealed class AITurnPlayback
	{
		private readonly GameSession _session;
		private readonly Action<AIStep, int> _slide;
		private double _waitMilliseconds;

		/// <param name="session">The game whose AI turns to play.</param>
		/// <param name="speed">How fast to show them.</param>
		/// <param name="slide">
		/// Starts sliding a step's unit from <see cref="AIStep.From"/> to where it is now,
		/// over the given number of milliseconds.
		/// </param>
		public AITurnPlayback(GameSession session, AISpeed speed, Action<AIStep, int> slide)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_slide = slide ?? throw new ArgumentNullException(nameof(slide));
			Speed = speed;
		}

		/// <summary>How fast the AI's turns are shown.</summary>
		public AISpeed Speed { get; }

		/// <summary>How long a unit takes to slide to its new tile, in milliseconds.</summary>
		public int SlideMilliseconds => SlideMillisecondsFor(Speed);

		/// <summary>How long to wait after each unit, in milliseconds.</summary>
		public int PauseMilliseconds => PauseMillisecondsFor(Speed);

		/// <summary>Whether an AI player is playing, so the human player's input is ignored.</summary>
		public bool IsPlaying => _session.IsAITurn;

		/// <summary>Slide time for each speed; the player's own moves take 1,000 ms.</summary>
		internal static int SlideMillisecondsFor(AISpeed speed) =>
			speed == AISpeed.Normal ? 600 : speed == AISpeed.Fast ? 250 : 0;

		/// <summary>Pause after each unit, so its attack or capture can be seen.</summary>
		internal static int PauseMillisecondsFor(AISpeed speed) =>
			speed == AISpeed.Normal ? 300 : speed == AISpeed.Fast ? 100 : 0;

		/// <summary>
		/// Plays the next step of the AI's turn once the previous one has been shown.
		/// At <see cref="AISpeed.Instant"/>, plays every AI turn at once.
		/// </summary>
		public void Update(TimeSpan elapsed)
		{
			if (!_session.IsAITurn)
			{
				_waitMilliseconds = 0;
				return;
			}
			if (Speed == AISpeed.Instant)
			{
				_session.FinishAITurns();
				return;
			}

			_waitMilliseconds -= elapsed.TotalMilliseconds;
			if (_waitMilliseconds > 0)
				return;

			// Purchases and passing the turn show nothing to wait for.
			var step = _session.PlayAIStep();
			if (step == null)
			{
				_waitMilliseconds = 0;
				return;
			}

			var slide = 0;
			if (Slides(step))
			{
				slide = SlideMilliseconds;
				_slide(step, slide);
			}
			_waitMilliseconds = slide + PauseMilliseconds;
		}

		/// <summary>Plays the rest of the AI players' turns at once, up to the human player's turn.</summary>
		public void Skip()
		{
			_session.FinishAITurns();
			_waitMilliseconds = 0;
		}

		/// <summary>Whether a step's unit moved and is still on the map to be seen sliding.</summary>
		private bool Slides(AIStep step) =>
			step.Unit.Position != step.From && _session.Units.Contains(step.Unit);
	}
}
