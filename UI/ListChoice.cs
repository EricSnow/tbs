using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.UI
{
	/// <summary>
	/// The list of maps or saved games a menu entry browses (#169): the one shown, stepping
	/// to the others with wrapping at both ends, and removing the one shown after it is deleted.
	/// </summary>
	internal sealed class ListChoice
	{
		private readonly List<string> _items;
		private int _current;

		/// <param name="items">The names to choose from, in the order they are shown; the first is shown first.</param>
		public ListChoice(IEnumerable<string> items)
		{
			_items = (items ?? throw new ArgumentNullException(nameof(items))).ToList();
		}

		/// <summary>Whether there is nothing to choose.</summary>
		public bool IsEmpty => _items.Count == 0;

		/// <summary>All the names, in the order they are shown.</summary>
		public IReadOnlyList<string> Items => _items;

		/// <summary>The name shown, or null when the list is empty.</summary>
		public string Current => IsEmpty ? null : _items[_current];

		/// <summary>Shows the name <paramref name="step"/> places along, wrapping at both ends. Does nothing when empty.</summary>
		public void Step(int step)
		{
			if (!IsEmpty)
				_current = Cycle.Step(_current, step, 0, _items.Count - 1);
		}

		/// <summary>
		/// Removes the name shown and shows the one that followed it, or the first after removing
		/// the last. Does nothing when empty.
		/// </summary>
		public void RemoveCurrent()
		{
			if (IsEmpty)
				return;
			_items.RemoveAt(_current);
			if (_current == _items.Count)
				_current = 0;
		}
	}
}
