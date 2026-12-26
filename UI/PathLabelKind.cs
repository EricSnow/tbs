namespace TBS.UI
{
	/// <summary>What is on a tile of the previewed path, which sets its number's colour (#168).</summary>
	internal enum PathLabelKind
	{
		/// <summary>No unit.</summary>
		Free,

		/// <summary>A unit of the moving player or of an ally, which the path goes through.</summary>
		Friend,

		/// <summary>The enemy at the end of the path, to attack.</summary>
		Enemy,
	}
}
