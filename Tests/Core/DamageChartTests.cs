using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// Pins every value of the damage chart, so moving it out of the code (#90) can't change the balance.
	/// </summary>
	[TestClass]
	public class DamageChartTests
	{
		/// <summary>The defenders, in the column order of <see cref="Rows"/>.</summary>
		private static readonly string[] Types = { "Infantry", "Mech", "Bike", "Recon", "Flare", "Anti-Air", "Tank", "Medium Tank", "War Tank", "Artillery", "Anti-Tank", "Rocket Truck", "Missile Truck", "Rig", "Fighter", "Bomber", "Seaplane", "Duster", "Battle Copter", "Transport Copter", "Gunboat", "Cruiser", "Submarine", "Carrier", "Battleship", "Lander", "Cruise Missile" };

		/// <summary>
		/// One row per attacker, in the order of <see cref="Types"/>: for each defender, the main
		/// weapon's base damage, then the secondary weapon's; -1 when that weapon can't hit it.
		/// </summary>
		private static readonly string[] Rows =
		{
			"Infantry         |   0/55    0/45    0/45    0/12    0/10     0/3     0/5     0/5     0/1    0/10    0/30    0/20    0/20    0/14   -1/-1   -1/-1   -1/-1   -1/-1     0/8    0/30   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Mech             |   0/65    0/55    0/55   85/18   80/15    55/5    55/8    25/5    15/1   70/15   55/35   85/35   85/35   75/20   -1/-1   -1/-1   -1/-1   -1/-1    0/12    0/35   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Bike             |   0/65    0/55    0/55    0/18    0/15     0/5     0/8     0/5     0/1    0/15    0/35    0/35    0/35    0/20   -1/-1   -1/-1   -1/-1   -1/-1    0/12    0/35   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Recon            |   0/75    0/65    0/65    0/35    0/30     0/8     0/8     0/5     0/1    0/45    0/25    0/55    0/55    0/45   -1/-1   -1/-1   -1/-1   -1/-1    0/18    0/35   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Flare            |   0/80    0/70    0/70    0/60    0/50    0/45    0/10     0/5     0/1    0/45    0/25    0/55    0/55    0/45   -1/-1   -1/-1   -1/-1   -1/-1    0/18    0/35   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Anti-Air         |  105/0   105/0   105/0    60/0    50/0    45/0    15/0    10/0     5/0    50/0    25/0    55/0    55/0    50/0   70/-1   70/-1   75/-1   75/-1   105/0   120/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Tank             |   0/75    0/70    0/70   85/40   80/35    75/8    55/8    35/5    20/1   70/15   55/35   85/35   85/35   75/20   -1/-1   -1/-1   -1/-1   -1/-1    0/18    0/40    55/0     9/0     9/0     8/0     8/0    18/0   -1/-1",
			"Medium Tank      |   0/90    0/80    0/80   95/40   90/35    90/8    70/8    55/5    35/1   70/15   55/35   85/35   85/35   75/20   -1/-1   -1/-1   -1/-1   -1/-1    0/24    0/40    55/0    12/0    12/0    10/0    10/0    22/0   -1/-1",
			"War Tank         |  0/105    0/95    0/95  105/45  105/40  105/10   85/10   75/10    55/1   70/15   55/35   85/35   85/35   75/20   -1/-1   -1/-1   -1/-1   -1/-1    0/35    0/45    65/0    14/0    14/0    12/0    12/0    28/0   -1/-1",
			"Artillery        |   90/0    85/0    85/0    80/0    75/0    65/0    60/0    45/0    35/0    75/0    55/0    80/0    80/0    70/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   100/0    55/0    55/0    45/0    45/0    65/0   -1/-1",
			"Anti-Tank        |   75/0    65/0    65/0    75/0    75/0    75/0    75/0    65/0    55/0    65/0    55/0    70/0    70/0    65/0   -1/-1   -1/-1   -1/-1   -1/-1    45/0    55/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Rocket Truck     |   95/0    90/0    90/0    90/0    85/0    75/0    70/0    55/0    45/0    80/0    65/0    85/0    85/0    80/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   105/0    65/0    65/0    55/0    55/0    75/0   -1/-1",
			"Missile Truck    |  -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   100/0   100/0   100/0   100/0   120/0   120/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Rig              |   0/55    0/45    0/45    0/12    0/10     0/3     0/5     0/5     0/1    0/10    0/30    0/20    0/20    0/14   -1/-1   -1/-1   -1/-1   -1/-1     0/8    0/30   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Fighter          |  -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1    55/0    65/0    65/0    80/0   120/0   120/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Bomber           |  115/0   110/0   110/0   105/0   105/0    85/0   105/0    95/0    75/0   105/0    80/0   105/0    95/0   105/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   120/0    50/0    95/0    85/0    85/0    95/0   -1/-1",
			"Seaplane         |   90/0    85/0    85/0    80/0    80/0    45/0    75/0    65/0    55/0    70/0    50/0    80/0    70/0    75/0    45/0    55/0    55/0    65/0    85/0    95/0   105/0    40/0    55/0    65/0    45/0    85/0   -1/-1",
			"Duster           |   55/0    45/0    45/0    18/0    15/0     5/0     8/0     5/0     1/0    15/0     5/0    20/0    20/0    15/0    40/0    45/0    45/0    55/0    75/0    90/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Battle Copter    |   0/75    0/65    0/65   75/30   75/30    10/1    70/8    45/8    35/1   65/25    20/1   75/35   55/25   70/20   -1/-1   -1/-1   -1/-1   -1/-1    0/65    0/85    85/0     5/0    25/0    25/0    25/0    25/0   -1/-1",
			"Transport Copter |  -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Gunboat          |  115/0   110/0   110/0   105/0   105/0    85/0   105/0    95/0    75/0   105/0    80/0   105/0    95/0   105/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1    75/0    40/0    40/0    40/0    40/0    55/0   -1/-1",
			"Cruiser          |  -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   0/105   0/105   0/105   0/105   0/120   0/120    85/0    28/0    95/0    38/0    38/0    40/0   -1/-1",
			"Submarine        |  115/0   110/0   110/0   105/0   105/0    85/0   105/0    95/0    75/0   105/0    80/0   105/0    95/0   105/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   120/0    20/0    55/0   110/0    80/0    85/0   -1/-1",
			"Carrier          |  -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1    0/35    0/35    0/40    0/40    0/45    0/55   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Battleship       |   75/0    70/0    70/0    70/0    70/0    65/0    65/0    50/0    40/0    70/0    55/0    75/0    75/0    65/0   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1    95/0    65/0    65/0    50/0    45/0    75/0   -1/-1",
			"Lander           |  -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1   -1/-1",
			"Cruise Missile   |  115/0   110/0   110/0   105/0   105/0    85/0   105/0    95/0    75/0   105/0    80/0   105/0    95/0   105/0    55/0    65/0    65/0    80/0   120/0   120/0   120/0    50/0    95/0    85/0    85/0    95/0   -1/-1",
		};

		[TestMethod]
		public void Chart_CoversEveryUnitType()
		{
			CollectionAssert.AreEquivalent(TestData.UnitTypes().ToList(), Types);
			Assert.AreEqual(Types.Length, Rows.Length);
		}

		[TestMethod]
		public void Chart_HasTheExpectedDamageForEveryPair()
		{
			var catalog = TestData.Catalog();
			var red = new Player(1, 1);
			var blue = new Player(2, 2);
			for (var row = 0; row < Types.Length; ++row)
			{
				var parts = Rows[row].Split('|');
				Assert.AreEqual(Types[row], parts[0].Trim(), "row order");
				var cells = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
				Assert.AreEqual(Types.Length, cells.Length, Types[row]);
				var attacker = catalog.Create(Types[row], red, Point.Zero);
				for (var column = 0; column < Types.Length; ++column)
				{
					var expected = cells[column].Split('/').Select(int.Parse).ToArray();
					var damage = catalog.Damage(attacker, catalog.Create(Types[column], blue, new Point(1, 1)));
					var pair = $"{Types[row]} against {Types[column]}";
					Assert.AreEqual(expected[0], damage.Item1, pair + ", main weapon");
					Assert.AreEqual(expected[1], damage.Item2, pair + ", secondary weapon");
				}
			}
		}
	}
}
