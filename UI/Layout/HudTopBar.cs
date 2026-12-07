using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	internal sealed class HudTopBar
	{
		public HudTopBar(Vector2 day, Vector2[] money, int height)
		{
			Day = day;
			Money = money;
			Height = height;
		}

		public Vector2 Day { get; }

		/// <summary>Where each player's money is drawn, in player order.</summary>
		public Vector2[] Money { get; }

		public int Height { get; }
	}
}
