namespace TBS.Core.Maps
{
	internal enum MapProblemSeverity
	{
		/// <summary>The map can't be played; saving is refused.</summary>
		Error,

		/// <summary>The map works but is probably not what the author wants; saving asks first.</summary>
		Warning,
	}
}
