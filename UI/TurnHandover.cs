using System;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.UI
{
	/// <summary>
	/// When the map must be hidden between two people's turns (#186): with fog of war, a person
	/// mustn't see what an enemy sitting at the same computer sees. So when a person's turn starts
	/// after another person's, and they aren't on one side, the screen hides the map until the new
	/// player says they are ready. During the AI's turns, the last person who played is still looking.
	/// </summary>
	internal sealed class TurnHandover
	{
		private readonly GameSession _session;
		private Player _looking;
		private Player _waiting;

		/// <param name="session">The game being played. Whoever's turn it is now is looking already.</param>
		public TurnHandover(GameSession session)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_looking = PersonToPlay;
		}

		/// <summary>
		/// The person whose turn it is, while the map is hidden until they are ready; otherwise null.
		/// Ask every frame, before drawing the map: their turn may have just started.
		/// </summary>
		public Player Waiting
		{
			get
			{
				var person = PersonToPlay;
				if (person != null && person != _looking)
				{
					if (_session.IsFoggy && _looking != null && !_looking.IsFriendOf(person))
						_waiting = person;
					_looking = person;
				}
				return _waiting;
			}
		}

		/// <summary>The waiting player is ready: show them the map.</summary>
		public void Continue() => _waiting = null;

		/// <summary>The person whose turn it is, or null during an AI's turn.</summary>
		private Player PersonToPlay => _session.IsAITurn ? null : _session.Players[_session.CurrentPlayerNumber - 1];
	}
}
