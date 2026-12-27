using TBS.AI;
using TBS.Core.Players;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// An AI player that the game counts as a person (#200). A game ends as soon as no person is
	/// left in it, so a game with AI players only needs these to go on until one side wins.
	/// </summary>
	internal sealed class AIStandIn : PlayerAI
	{
		public AIStandIn(int number, int version, DecisionFactory decisions, int money = 0)
			: base(number, version, money, decisions)
		{
			IsAI = false;
		}
	}
}
