namespace TBS.Core.Maps
{
	/// <summary>
	/// The types of building. Their values are the type numbers in map files, and their
	/// names are the ones in Units.json and the localized text, so change neither.
	/// </summary>
	public enum BuildingType
	{
		/// <summary>A player's headquarters: losing it loses the game.</summary>
		Headquarter = 0,
		/// <summary>A city, which only earns money.</summary>
		City = 1,
		/// <summary>A factory, which makes land units.</summary>
		Factory = 2,
		/// <summary>A port, which makes ships.</summary>
		Port = 3,
		/// <summary>An airport, which makes aircraft.</summary>
		Airport = 4,
	}
}
