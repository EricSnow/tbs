using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Pathfinding
{
	internal class AStar
	{
		private Node[,] _searchNodes;
		private readonly int _levelWidth;
		private readonly int _levelHeight;
		private readonly List<Node> _openList = new List<Node>();

		public AStar(Battlefield battlefield, Unit unit)
		{
			_levelWidth = battlefield.Width;
			_levelHeight = battlefield.Height;
			InitializeSearchNodes(battlefield, unit);
		}

		private void InitializeSearchNodes(Battlefield battlefield, Unit unit)
		{
			_searchNodes = new Node[_levelWidth, _levelHeight];
			var unitsByTile = new UnitsByTile(battlefield.Units);
			for (var y = 0; y < _levelHeight; y++)
			{
				for (var x = 0; x < _levelWidth; x++)
				{
					var tile = new Point(x, y);
					var under = unitsByTile.At(tile);
					var node = new Node
					{
						Position = tile,
						Weight = unit.WeightFromType(battlefield.TerrainAt(tile)),
						Occupied = under != null && !unit.Player.IsFriendOf(under.Player),
						Friendly = under != null && unit.Player.IsFriendOf(under.Player) && tile != unit.Position
					};
					// The unit's own tile stays, whatever its terrain: a map file can put a unit
					// where it can't stand, and it can still leave (#173).
					if (node.Weight < 0 && tile != unit.Position)
						continue;
					node.Neighbors = new Node[4];
					_searchNodes[x, y] = node;
				}
			}
			for (var y = 0; y < _levelHeight; y++)
			{
				for (var x = 0; x < _levelWidth; x++)
				{
					var node = _searchNodes[x, y];
					if (node == null)
						continue;
					var neighbors = new[]
					{
						new Point (x, y - 1),
						new Point (x, y + 1),
						new Point (x - 1, y),
						new Point (x + 1, y)
					};
					for (var i = 0; i < neighbors.Length; i++)
					{
						var position = neighbors[i];
						if (!battlefield.Contains(position))
							continue;
						var neighbor = _searchNodes[position.X, position.Y];
						if (neighbor == null || neighbor.Weight < 0)
							continue;
						node.Neighbors[i] = neighbor;
					}
				}
			}
		}

		private void ResetSearchNodes()
		{
			_openList.Clear();

			for (var y = 0; y < _levelHeight; ++y)
			{
				for (var x = 0; x < _levelWidth; ++x)
				{
					var node = _searchNodes[x, y];

					if (node == null)
						continue;

					node.InOpenList = false;
					node.InClosedList = false;

					node.DistanceTraveled = float.MaxValue;
					node.DistanceToGoal = float.MaxValue;
				}
			}
		}

		private Node FindBestNode()
		{
			var currentTile = _openList[0];
			var smallestDistanceToGoal = float.MaxValue;

			foreach (var t in _openList)
			{
				if (!(t.DistanceToGoal < smallestDistanceToGoal))
					continue;

				currentTile = t;
				smallestDistanceToGoal = currentTile.DistanceToGoal;
			}
			return currentTile;
		}

		private static List<PathStep> FindFinalPath(Node startNode, Node endNode)
		{
			var finalPath = new List<PathStep>();
			for (var node = endNode; node != startNode; node = node.Parent)
				finalPath.Add(new PathStep(node.Position, node.DistanceTraveled, node.Occupied, node.Friendly));
			finalPath.Reverse();
			return finalPath;
		}

		/// <summary>
		/// The cheapest path from one tile to another, the start left out; null when there is
		/// none or both are the same tile. It may end on an enemy, but not go through one
		/// unless <paramref name="rules"/> say so.
		/// </summary>
		/// <param name="startPoint">Where the path starts.</param>
		/// <param name="endPoint">Where it ends.</param>
		/// <param name="initialDistance">The cost already spent before the start, which every step adds to.</param>
		/// <param name="rules">Which units the path may go through; <see cref="PathRules.Default"/> if null.</param>
		public List<PathStep> FindPath(Point startPoint, Point endPoint, int initialDistance = 0, PathRules rules = null)
		{
			return Search(startPoint, endPoint, initialDistance, rules ?? PathRules.Default, node => node.Position == endPoint);
		}

		/// <summary>
		/// The path towards a tile, cut short once it costs <paramref name="maxDistance"/>: as far
		/// as the unit gets this turn, even when the tile itself can't be reached in one. Null
		/// when there is no way, or both are the same tile. It never goes through an enemy.
		/// </summary>
		public List<PathStep> FindIntermediatePath(Point startPoint, Point endPoint, int maxDistance)
		{
			return Search(startPoint, endPoint, 0, PathRules.Default,
				node => node.Position == endPoint || node.DistanceTraveled >= maxDistance);
		}

		/// <summary>
		/// The A* search both public searches share: it stops at the first tile taken from the
		/// open list for which <paramref name="isLast"/> is true, and returns the path to it.
		/// </summary>
		private List<PathStep> Search(Point startPoint, Point endPoint, int initialDistance, PathRules rules, Func<Node, bool> isLast)
		{
			if (startPoint == endPoint)
				return null;
			ResetSearchNodes();

			var startNode = _searchNodes[startPoint.X, startPoint.Y];
			startNode.InOpenList = true;
			startNode.DistanceToGoal = TileDistance.Steps(startPoint, endPoint);
			startNode.DistanceTraveled = initialDistance;
			_openList.Add(startNode);

			while (_openList.Count > 0)
			{
				var currentNode = FindBestNode();
				if (isLast(currentNode))
					return FindFinalPath(startNode, currentNode);
				if (rules.CanGoThrough(currentNode))
					foreach (var neighbor in currentNode.Neighbors)
						if (neighbor != null)
							Relax(currentNode, neighbor, endPoint);
				_openList.Remove(currentNode);
				currentNode.InClosedList = true;
			}
			return null;
		}

		/// <summary>Reaches a neighbour from a tile, if that is the cheapest way to it found so far.</summary>
		private void Relax(Node from, Node neighbor, Point endPoint)
		{
			var distanceTraveled = from.DistanceTraveled + neighbor.Weight;
			var seen = neighbor.InOpenList || neighbor.InClosedList;
			if (seen && neighbor.DistanceTraveled <= distanceTraveled)
				return;
			neighbor.DistanceTraveled = distanceTraveled;
			neighbor.DistanceToGoal = distanceTraveled + TileDistance.Steps(neighbor.Position, endPoint);
			neighbor.Parent = from;
			if (seen)
				return;
			neighbor.InOpenList = true;
			_openList.Add(neighbor);
		}
	}
}
