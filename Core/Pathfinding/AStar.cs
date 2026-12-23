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

		public List<PathStep> FindPath(Point startPoint, Point endPoint, int initialDistance = 0, bool friendly = true, bool ennemy = false)
		{
			if (startPoint == endPoint)
				return null;
			ResetSearchNodes();

			var startNode = _searchNodes[startPoint.X, startPoint.Y];
			var endNode = _searchNodes[endPoint.X, endPoint.Y];

			startNode.InOpenList = true;
			startNode.DistanceToGoal = TileDistance.Steps(startPoint, endPoint);
			startNode.DistanceTraveled = initialDistance;
			_openList.Add(startNode);

			while (_openList.Count > 0)
			{
				var currentNode = FindBestNode();
				if (currentNode == null)
					break;
				if (currentNode == endNode)
					return FindFinalPath(startNode, endNode);
				if ((!currentNode.Occupied || ennemy) && (!currentNode.Friendly || friendly))
					foreach (var neighbor in currentNode.Neighbors)
					{
						if (neighbor == null || neighbor.Weight < 0)
							continue;
						var distanceTraveled = currentNode.DistanceTraveled + neighbor.Weight;
						var heuristic = TileDistance.Steps(neighbor.Position, endPoint);
						if (neighbor.InOpenList == false && neighbor.InClosedList == false)
						{
							neighbor.DistanceTraveled = distanceTraveled;
							neighbor.DistanceToGoal = distanceTraveled + heuristic;
							neighbor.Parent = currentNode;
							neighbor.InOpenList = true;
							_openList.Add(neighbor);
						}
						else if (neighbor.InOpenList || neighbor.InClosedList)
						{
							if (!(neighbor.DistanceTraveled > distanceTraveled))
								continue;
							neighbor.DistanceTraveled = distanceTraveled;
							neighbor.DistanceToGoal = distanceTraveled + heuristic;
							neighbor.Parent = currentNode;
						}
					}
				_openList.Remove(currentNode);
				currentNode.InClosedList = true;
			}
			return null;
		}

		public List<PathStep> FindIntermediatePath(Point startPoint, Point endPoint, int maxDistance, int initialDistance = 0, bool friendly = true)
		{
			if (startPoint == endPoint)
				return null;
			ResetSearchNodes();

			var startNode = _searchNodes[startPoint.X, startPoint.Y];
			var endNode = _searchNodes[endPoint.X, endPoint.Y];

			startNode.InOpenList = true;
			startNode.DistanceToGoal = TileDistance.Steps(startPoint, endPoint);
			startNode.DistanceTraveled = initialDistance;
			_openList.Add(startNode);

			while (_openList.Count > 0)
			{
				var currentNode = FindBestNode();
				if (currentNode == null)
					break;
				if (currentNode == endNode || currentNode.DistanceTraveled >= maxDistance)
					return FindFinalPath(startNode, currentNode);
				if (!currentNode.Occupied && (!currentNode.Friendly || friendly))
					foreach (var neighbor in currentNode.Neighbors)
					{
						if (neighbor == null || neighbor.Weight < 0)
							continue;
						var distanceTraveled = currentNode.DistanceTraveled + neighbor.Weight;
						var heuristic = TileDistance.Steps(neighbor.Position, endPoint);
						if (neighbor.InOpenList == false && neighbor.InClosedList == false)
						{
							neighbor.DistanceTraveled = distanceTraveled;
							neighbor.DistanceToGoal = distanceTraveled + heuristic;
							neighbor.Parent = currentNode;
							neighbor.InOpenList = true;
							_openList.Add(neighbor);
						}
						else if (neighbor.InOpenList || neighbor.InClosedList)
						{
							if (!(neighbor.DistanceTraveled > distanceTraveled))
								continue;
							neighbor.DistanceTraveled = distanceTraveled;
							neighbor.DistanceToGoal = distanceTraveled + heuristic;
							neighbor.Parent = currentNode;
						}
					}
				_openList.Remove(currentNode);
				currentNode.InClosedList = true;
			}
			return null;
		}
	}
}
