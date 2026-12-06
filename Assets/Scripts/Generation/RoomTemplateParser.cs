using System;
using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    /// <summary>
    /// Builds a RoomTemplate from a text layout. The first line is the north edge.
    ///
    ///   #  wall          .  floor         D  doorway (on the room's outer edge)
    ///   (space) empty, not part of the room (lets you draw L-shaped rooms)
    ///   P  player start  X  exit          C  chest     E  enemy     o  decor
    ///   T  tree (only in the Heart room)
    ///
    /// Markers stand on floor. A doorway must have exactly one side facing outside the room
    /// and floor on the opposite side. C and o may not block a doorway or a one-cell passage,
    /// and C stands against a wall.
    /// </summary>
    public static class RoomTemplateParser
    {
        public static RoomTemplate Parse(string name, RoomKind kind, string layout, float weight = 1f, int maxPerFloor = 0)
        {
            if (string.IsNullOrWhiteSpace(layout)) throw Error(name, "layout is empty");

            List<string> rows = SplitRows(layout);
            int height = rows.Count;
            int width = 0;
            foreach (string row in rows) width = Math.Max(width, row.Length);

            var tiles = new TileKind[width, height];
            var markers = new List<Marker>();

            for (int row = 0; row < height; row++)
            {
                int y = height - 1 - row; // first text line is the north edge
                for (int x = 0; x < width; x++)
                {
                    char c = x < rows[row].Length ? rows[row][x] : ' ';
                    var cell = new Cell(x, y);
                    tiles[x, y] = ParseTile(name, c, cell, markers);
                }
            }

            var doorways = FindDoorways(name, tiles, width, height);
            Validate(name, kind, tiles, width, height, doorways, markers);

            return new RoomTemplate(name, kind, weight, maxPerFloor, tiles, doorways, markers);
        }

        private static List<string> SplitRows(string layout)
        {
            var rows = new List<string>(layout.Replace("\r", string.Empty).Split('\n'));

            // Ignore blank lines around the drawing (handy for multi-line string literals)
            while (rows.Count > 0 && rows[0].Trim().Length == 0) rows.RemoveAt(0);
            while (rows.Count > 0 && rows[rows.Count - 1].Trim().Length == 0) rows.RemoveAt(rows.Count - 1);
            for (int i = 0; i < rows.Count; i++) rows[i] = rows[i].TrimEnd();
            return rows;
        }

        private static TileKind ParseTile(string name, char c, Cell cell, List<Marker> markers)
        {
            switch (c)
            {
                case ' ': return TileKind.Empty;
                case '#': return TileKind.Wall;
                case '.': return TileKind.Floor;
                case 'D': return TileKind.Door;
                case 'P': markers.Add(new Marker(cell, MarkerKind.PlayerStart)); return TileKind.Floor;
                case 'X': markers.Add(new Marker(cell, MarkerKind.Exit)); return TileKind.Floor;
                case 'C': markers.Add(new Marker(cell, MarkerKind.Chest)); return TileKind.Floor;
                case 'E': markers.Add(new Marker(cell, MarkerKind.Enemy)); return TileKind.Floor;
                case 'o': markers.Add(new Marker(cell, MarkerKind.Decor)); return TileKind.Floor;
                case 'T': markers.Add(new Marker(cell, MarkerKind.Tree)); return TileKind.Floor;
                default: throw Error(name, $"unknown character '{c}' at {cell}");
            }
        }

        private static List<Doorway> FindDoorways(string name, TileKind[,] tiles, int width, int height)
        {
            var doorways = new List<Doorway>();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (tiles[x, y] != TileKind.Door) continue;

                    var cell = new Cell(x, y);
                    Direction? facing = null;
                    for (int d = 0; d < 4; d++)
                    {
                        var direction = (Direction)d;
                        if (!IsOutside(tiles, width, height, cell.Step(direction))) continue;
                        if (facing.HasValue) throw Error(name, $"doorway at {cell} opens to more than one side");
                        facing = direction;
                    }

                    if (!facing.HasValue) throw Error(name, $"doorway at {cell} is not on the room's edge");

                    Cell inside = cell.Step(facing.Value.Opposite());
                    if (GetTile(tiles, width, height, inside) != TileKind.Floor)
                        throw Error(name, $"doorway at {cell} has no floor behind it");

                    doorways.Add(new Doorway(cell, facing.Value));
                }
            }
            return doorways;
        }

        private static void Validate(string name, RoomKind kind, TileKind[,] tiles, int width, int height,
            List<Doorway> doorways, List<Marker> markers)
        {
            if (doorways.Count == 0) throw Error(name, "a room needs at least one doorway");

            // Floor touching the outside would leave a hole into the void
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (tiles[x, y] != TileKind.Floor) continue;
                    var cell = new Cell(x, y);
                    for (int d = 0; d < 4; d++)
                    {
                        if (IsOutside(tiles, width, height, cell.Step((Direction)d)))
                            throw Error(name, $"floor at {cell} touches the outside; close it with a wall");
                    }
                }
            }

            foreach (Marker marker in markers)
            {
                if (marker.Kind == MarkerKind.Chest || marker.Kind == MarkerKind.Decor)
                    ValidateProp(name, tiles, width, height, marker);
            }

            int starts = Count(markers, MarkerKind.PlayerStart);
            int exits = Count(markers, MarkerKind.Exit);

            if (kind == RoomKind.Start && starts != 1) throw Error(name, "a Start room needs exactly one 'P'");
            if (kind != RoomKind.Start && starts > 0) throw Error(name, "'P' is only allowed in a Start room");
            if (kind == RoomKind.Exit && exits != 1) throw Error(name, "an Exit room needs exactly one 'X'");
            if (kind != RoomKind.Exit && exits > 0) throw Error(name, "'X' is only allowed in an Exit room");

            int trees = Count(markers, MarkerKind.Tree);
            if (kind == RoomKind.Heart && trees != 1) throw Error(name, "a Heart room needs exactly one 'T'");
            if (kind != RoomKind.Heart && trees > 0) throw Error(name, "'T' is only allowed in a Heart room");
        }

        /// <summary>
        /// Chests and decor must never block the way: not next to a doorway and not inside a
        /// one-cell passage. A chest also needs a wall to stand against (corner and niche are fine).
        /// </summary>
        private static void ValidateProp(string name, TileKind[,] tiles, int width, int height, Marker marker)
        {
            char symbol = marker.Kind == MarkerKind.Chest ? 'C' : 'o';
            var wall = new bool[4];
            int walls = 0;

            for (int d = 0; d < 4; d++)
            {
                TileKind next = GetTile(tiles, width, height, marker.Position.Step((Direction)d));
                if (next == TileKind.Door)
                    throw Error(name, $"'{symbol}' at {marker.Position} stands next to a doorway and would block it");

                wall[d] = next == TileKind.Wall;
                if (wall[d]) walls++;
            }

            bool northSouth = wall[(int)Direction.North] && wall[(int)Direction.South];
            bool eastWest = wall[(int)Direction.East] && wall[(int)Direction.West];
            if (walls == 2 && (northSouth || eastWest))
                throw Error(name, $"'{symbol}' at {marker.Position} stands in a one-cell passage and would block it");

            if (marker.Kind == MarkerKind.Chest && walls == 0)
                throw Error(name, $"'C' at {marker.Position} needs a wall behind it, put it against a wall or in a corner");
        }

        private static int Count(List<Marker> markers, MarkerKind kind)
        {
            int count = 0;
            foreach (Marker marker in markers)
            {
                if (marker.Kind == kind) count++;
            }
            return count;
        }

        private static bool IsOutside(TileKind[,] tiles, int width, int height, Cell cell) =>
            GetTile(tiles, width, height, cell) == TileKind.Empty;

        private static TileKind GetTile(TileKind[,] tiles, int width, int height, Cell cell)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= width || cell.Y >= height) return TileKind.Empty;
            return tiles[cell.X, cell.Y];
        }

        private static FormatException Error(string name, string message) =>
            new FormatException($"Room template '{name}': {message}.");
    }
}
