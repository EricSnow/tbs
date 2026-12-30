using System;

namespace TBS.UI.Input
{
	/// <summary>The keys held with another one in a keyboard shortcut (#194); left and right count the same.</summary>
	[Flags]
	internal enum KeyModifiers
	{
		None = 0,
		Control = 1,
		Alt = 2,
		Shift = 4,
	}
}
