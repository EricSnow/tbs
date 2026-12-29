using System;
using System.Collections.Generic;

namespace TBS.Core.Session
{
	/// <summary>
	/// The moves of the current turn that can be taken back (#224), the last one on top: how
	/// the board was before each. Only the last few are kept.
	/// </summary>
	internal sealed class TurnHistory
	{
		private readonly int _levels;
		private readonly List<BoardSnapshot> _before = new List<BoardSnapshot>();

		/// <param name="levels">How many moves can be taken back one after the other.</param>
		internal TurnHistory(int levels)
		{
			ArgumentOutOfRangeException.ThrowIfLessThan(levels, 1);
			_levels = levels;
		}

		/// <summary>Whether there is no move to take back.</summary>
		internal bool IsEmpty => _before.Count == 0;

		/// <summary>Adds a move, and forgets the oldest one when there are too many.</summary>
		/// <param name="before">The board before the move.</param>
		internal void Push(BoardSnapshot before)
		{
			if (_before.Count == _levels)
				_before.RemoveAt(0);
			_before.Add(before);
		}

		/// <summary>Takes the last move off and returns the board before it.</summary>
		internal BoardSnapshot Pop()
		{
			var last = _before[_before.Count - 1];
			_before.RemoveAt(_before.Count - 1);
			return last;
		}

		/// <summary>Forgets every move: none of them can be taken back any more.</summary>
		internal void Clear() => _before.Clear();
	}
}
