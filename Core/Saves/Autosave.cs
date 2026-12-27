using System;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Session;

namespace TBS.Core.Saves
{
	/// <summary>
	/// Saves the game by itself at the start of each person's turn (#179), so that a crash
	/// or a closed window loses a day's play at most. It is one saved game, replaced each
	/// time and deleted once the game is over.
	/// </summary>
	public sealed class Autosave
	{
		/// <summary>The autosave's name in the saves folder, which the player can't save under.</summary>
		public const string Name = "Autosave";

		/// <summary>
		/// Whether the player can't save a game under this name, because it is the
		/// autosave's. Windows doesn't tell capitals apart in file names, so neither does this.
		/// </summary>
		public static bool IsReservedName(string name) => string.Equals(name, Name, StringComparison.OrdinalIgnoreCase);

		private readonly SaveStore _store;
		private readonly GameSession _session;
		private readonly Terrain[] _terrainTypes;
		private readonly ILogger<Autosave> _log;
		private (int Day, int Player) _lastTurn;
		// Only the game that wrote the file, or was loaded from it, may delete it.
		private bool _ownsFile;
		private bool _failureReported;
		private bool _finished;

		/// <summary>Autosaves a game, from the next person's turn on.</summary>
		/// <param name="store">The saved games.</param>
		/// <param name="session">The game.</param>
		/// <param name="terrainTypes">The terrain table from <see cref="GameData.CreateTerrains"/>.</param>
		/// <param name="loadedFromAutosave">Whether the game was loaded from the autosave, which is then this game's to delete at the end.</param>
		/// <param name="log">Where to say that the autosave couldn't be written or deleted.</param>
		public Autosave(SaveStore store, GameSession session, Terrain[] terrainTypes, bool loadedFromAutosave, ILogger<Autosave> log = null)
		{
			_store = store;
			_session = session;
			_terrainTypes = terrainTypes;
			_log = log ?? NullLogger<Autosave>.Instance;
			_ownsFile = loadedFromAutosave;
			// The turn under way didn't just start: a new or loaded game has nothing to lose yet.
			_lastTurn = (session.Turn, session.CurrentPlayerNumber);
		}

		/// <summary>
		/// Saves the game if a person's turn has started since the last call, and deletes the
		/// autosave once the game is over. Call it when the board is still, once the AI's
		/// units have finished moving on screen.
		/// </summary>
		/// <returns>
		/// What to tell the player the first time in this game that the autosave can't be
		/// written; null otherwise, so play is never interrupted twice.
		/// </returns>
		public string Update()
		{
			if (_session.IsGameOver)
			{
				Finish();
				return null;
			}
			var turn = (_session.Turn, _session.CurrentPlayerNumber);
			if (!_session.CanSave || turn == _lastTurn)
				return null;

			_lastTurn = turn;
			try
			{
				_store.Save(Name, _session, _terrainTypes);
				_ownsFile = true;
				return null;
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				_log.LogWarning(e, "The game couldn't be saved automatically on day {Day}", _session.Turn);
				if (_failureReported)
					return null;
				_failureReported = true;
				return string.Format(Strings.Autosave_Failed, e.Message);
			}
		}

		/// <summary>Deletes this game's autosave, once: a finished game has nothing left to play.</summary>
		private void Finish()
		{
			if (_finished)
				return;
			_finished = true;
			if (!_ownsFile)
				return;
			try
			{
				if (_store.Exists(Name))
					_store.Delete(Name);
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				// Harmless: the Load game screen still lists it, and the next game replaces it.
				_log.LogWarning(e, "The autosave of a finished game couldn't be deleted");
			}
		}
	}
}
