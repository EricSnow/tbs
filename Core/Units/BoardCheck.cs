namespace TBS.Core.Units
{
	/// <summary>Whether a unit can board a carrier, and if not, why.</summary>
	internal enum BoardCheck
	{
		/// <summary>It can board.</summary>
		Allowed,

		/// <summary>The carrier doesn't carry this type of unit (or isn't on the same side).</summary>
		NotCarried,

		/// <summary>The unit carries units itself; only empty units can be carried.</summary>
		NotEmpty,

		/// <summary>The carrier doesn't have enough room left for it.</summary>
		NoRoom,
	}
}
