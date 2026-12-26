using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Editor
{
	/// <summary>
	/// The map editor's current tool and its options, applied to tiles of a
	/// <see cref="MapDocument"/> by clicking or dragging.
	/// </summary>
	/// <remarks>
	/// A press starts a stroke; each tile the mouse then passes over is changed
	/// once, until the button is released (<see cref="EndStroke"/>). So dragging the
	/// eraser over a city with a unit removes only the unit, and holding the
	/// button still doesn't keep changing the tile.
	/// </remarks>
	public sealed class EditorTools
	{
		private readonly HashSet<Point> _stroke = new HashSet<Point>();
		private readonly UnitCatalog _catalog;
		private string _unit = "Infantry";
		private int _life = MapDocument.MaxLife;

		/// <summary>Creates the tools for maps whose units come from <paramref name="catalog"/>.</summary>
		public EditorTools(UnitCatalog catalog)
		{
			_catalog = catalog;
		}

		/// <summary>The tool a click on the map uses.</summary>
		public EditorTool Tool { get; set; } = EditorTool.Terrain;

		/// <summary>Terrain index painted by <see cref="EditorTool.Terrain"/>.</summary>
		public int Terrain { get; set; }

		/// <summary>Building type placed by <see cref="EditorTool.Building"/>.</summary>
		public BuildingType Building { get; set; }

		/// <summary>
		/// Unit type placed by <see cref="EditorTool.Unit"/>, or put aboard a carrier of
		/// the same owner that takes it.
		/// </summary>
		public string Unit
		{
			get => _unit;
			set => _unit = _catalog.IsKnown(value)
				? value
				: throw new ArgumentException("Unknown unit type: " + value, nameof(value));
		}

		/// <summary>
		/// Owner of placed buildings and units: a player number, or 0 for neutral.
		/// Units can't be neutral, so they go to player 1 instead.
		/// </summary>
		public int Owner { get; set; } = 1;

		/// <summary>Starting health of placed units, from 1 to 10.</summary>
		public int Life
		{
			get => _life;
			set => _life = MathHelper.Clamp(value, MapDocument.MinLife, MapDocument.MaxLife);
		}

		/// <summary>
		/// Moves <see cref="Life"/> by <paramref name="step"/>, wrapping around from
		/// 10 to 1 and from 1 to 10, as the palette's life button does.
		/// </summary>
		public void StepLife(int step)
		{
			const int count = MapDocument.MaxLife - MapDocument.MinLife + 1;
			Life = ((Life - MapDocument.MinLife + step) % count + count) % count + MapDocument.MinLife;
		}

		/// <summary>
		/// The owner a click with the current tool gives what it places on a map with
		/// <paramref name="playerCount"/> players: <see cref="Owner"/>, but at most the
		/// last player, and never neutral for units (they go to player 1).
		/// </summary>
		public int OwnerFor(int playerCount)
		{
			var owner = Math.Min(Owner, playerCount);
			return Math.Max(Tool == EditorTool.Unit ? 1 : 0, owner);
		}

		/// <summary>Whether a stroke is in progress (the button is held).</summary>
		public bool IsStroking => _stroke.Count > 0;

		/// <summary>
		/// Applies the tool to a tile the mouse is on while the button is held:
		/// once per tile per stroke, and only inside the map.
		/// </summary>
		/// <returns>Whether the map changed.</returns>
		public bool Stroke(MapDocument document, Point tile)
		{
			if (!document.Contains(tile) || !_stroke.Add(tile))
				return false;
			return Apply(document, tile);
		}

		/// <summary>Ends the stroke when the button is released.</summary>
		public void EndStroke() => _stroke.Clear();

		/// <summary>Applies the tool to one tile.</summary>
		/// <returns>Whether the map changed.</returns>
		public bool Apply(MapDocument document, Point tile)
		{
			switch (Tool)
			{
				case EditorTool.Terrain:
					return document.PaintTerrain(tile, Terrain);
				case EditorTool.Building:
					return document.PlaceBuilding(tile, Building, OwnerFor(document.PlayerCount));
				case EditorTool.Unit:
					return PlaceOrLoadUnit(document, tile, OwnerFor(document.PlayerCount));
				default:
					return document.Erase(tile);
			}
		}

		/// <summary>
		/// Puts the selected unit aboard the owner's own carrier on the tile when that
		/// carrier takes its type (one unit per click; nothing changes when it is full).
		/// Otherwise places it, replacing any unit there.
		/// </summary>
		private bool PlaceOrLoadUnit(MapDocument document, Point tile, int owner)
		{
			if (document.UnitAt(tile)?.Owner == owner)
				switch (document.CanLoad(tile, Unit))
				{
					case BoardCheck.Allowed:
						return document.LoadUnit(tile, Unit, Life);
					case BoardCheck.NoRoom:
						return false;
				}
			return document.PlaceUnit(tile, Unit, owner, Life);
		}

		/// <summary>
		/// The next owner when cycling through owners: neutral (0, buildings only),
		/// then each player, wrapping around.
		/// </summary>
		public void NextOwner(int playerCount)
		{
			var first = Tool == EditorTool.Building ? 0 : 1;
			Owner = Owner < first || Owner >= playerCount ? first : Owner + 1;
		}
	}
}
