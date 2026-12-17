using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// The move and attack ranges, worked out with one flood fill (#93), are the same as
	/// with the path search per tile that they replace.
	/// </summary>
	[TestClass]
	public class GameSessionRangeTests
	{
		private const int Size = 13;
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(Size, Size, _red, _blue);

			// Every terrain type, scattered, with plains in between.
			for (var y = 0; y < Size; ++y)
				for (var x = 0; x < Size; ++x)
				{
					var type = (x * 7 + y * 5) % (2 * _board.TerrainTypes.Length);
					if (type < _board.TerrainTypes.Length)
						_board.Terrains[y, x] = _board.TerrainTypes[type];
				}
		}

		[TestMethod]
		public void Ranges_MatchAPathSearchPerTile_ForEveryUnitType()
		{
			_board.AddUnit("Infantry", _blue, 4, 6);
			_board.AddUnit("Fighter", _blue, 6, 9);
			_board.AddUnit("Tank", _blue, 9, 5);
			_board.AddUnit("Infantry", _red, 7, 6);
			_board.AddUnit("Infantry", _red, 5, 5).Moved = true;
			_board.AddUnit("Infantry", _red, 8, 7).Moved = true;
			var session = _board.Session();

			foreach (var type in _board.Catalog.Types)
			{
				var unit = _board.AddUnit(type, _red, 6, 6);
				_board.Set(6, 6, unit.MovementType == MoveType.Ship || unit.MovementType == MoveType.Transport ? "Sea" : "Plains");

				CollectionAssert.AreEqual(MovesByPath(unit), session.ComputeMoves(unit), $"{type}: moves");
				CollectionAssert.AreEqual(AttacksByPath(unit, true), session.ComputeAttacks(unit), $"{type}: attacks");
				CollectionAssert.AreEqual(AttacksByPath(unit, false), session.ComputeAttacks(unit, false), $"{type}: attack preview");

				_board.Units.Remove(unit);
			}
		}

		[TestMethod]
		public void Select_GivesTheSameRangesAsComputingThem()
		{
			var tank = _board.AddUnit("Tank", _red, 6, 6);
			_board.Set(6, 6, "Plains");
			_board.AddUnit("Infantry", _blue, 4, 6);
			var session = _board.Session();

			session.Select(tank);

			CollectionAssert.AreEqual(session.ComputeMoves(tank), session.AvailableMoves);
			CollectionAssert.AreEqual(session.ComputeAttacks(tank), session.AvailableAttacks);
		}

		/// <summary>The last tile of the cheapest path to a tile, if the unit can get there this turn.</summary>
		private static Node Reach(AStar search, Unit unit, int x, int y)
		{
			var path = search.FindPath(unit.Position, new Point(x, y));
			return path != null && path.Last().DistanceTraveled <= unit.MovingDistance ? path.Last() : null;
		}

		private bool[,] MovesByPath(Unit unit)
		{
			var search = new AStar(_board.Terrains, _board.Units, unit);
			var moves = new bool[Size, Size];
			for (var y = 0; y < Size; ++y)
				for (var x = 0; x < Size; ++x)
					moves[y, x] = new Point(x, y) == unit.Position || Reach(search, unit, x, y) is { Occupied: false };
			return moves;
		}

		private int[,] AttacksByPath(Unit unit, bool real)
		{
			var search = new AStar(_board.Terrains, _board.Units, unit);
			var attacks = new int[Size, Size];
			for (var y = 0; y < Size; ++y)
				for (var x = 0; x < Size; ++x)
				{
					if (new Point(x, y) != unit.Position)
					{
						var tile = unit.CanMoveAndAttack() ? Reach(search, unit, x, y) : null;
						if (tile == null || tile.Occupied || real && tile.Friendly && tile.Unit == 2)
							continue;
					}
					for (var ty = 0; ty < Size; ++ty)
						for (var tx = 0; tx < Size; ++tx)
						{
							var distance = Math.Abs(tx - x) + Math.Abs(ty - y);
							if (distance >= unit.RangeMin && distance <= unit.RangeMax)
								attacks[ty, tx] = _board.Units.Any(u => u.Player != unit.Player && u.Position == new Point(tx, ty) && unit.CanHurt(u)) ? 2 : 1;
						}
				}
			return attacks;
		}
	}
}
