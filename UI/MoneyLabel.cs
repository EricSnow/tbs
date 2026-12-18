using TBS.Core.Localization;
using TBS.Core.Players;

namespace TBS.UI
{
	/// <summary>A player's money in the top bar, with the team they are on, if any (#127).</summary>
	internal static class MoneyLabel
	{
		/// <summary>For example "Player 1: 5000 €", or "Player 1 (Eagles): 5000 €".</summary>
		public static string For(Player player) =>
			(player.Team == Team.None
				? string.Format(Strings.Hud_PlayerMoney, player.Number, player.Money)
				: string.Format(Strings.Hud_TeamPlayerMoney, player.Number, DisplayNames.Team(player.Team), player.Money)) + " €";
	}
}
