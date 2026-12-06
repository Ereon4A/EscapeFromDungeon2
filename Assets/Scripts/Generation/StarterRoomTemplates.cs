using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    /// <summary>
    /// A small built-in set of room templates: enough to generate a playable floor
    /// and to test the generator. The editor tool copies them into ScriptableObjects,
    /// where they can be edited and extended without code.
    /// Legend: see RoomTemplateParser.
    /// </summary>
    public static class StarterRoomTemplates
    {
        public const string Start = @"
###D###
#.....#
#.....#
D..P..D
#.....#
#.o...#
###D###";

        public const string Exit = @"
###D###
#.....#
#.....#
#..X..#
#.....#
#o...o#
#######";

        public const string SmallRoom = @"
###D###
#.o...#
#.....#
D..E..D
#.....#
#C...o#
###D###";

        public const string Hall = @"
#####D#####
#.C.......#
#......o..#
D....E....D
#.........#
#o.......C#
#####D#####";

        public const string Storeroom = @"
##D##
#...#
#...#
#o.C#
#####";

        public const string LRoom = @"
###D#####
#C......#
#.......D
#.....o.#
#...#####
#...#
D.E.#
#...#
##D##";

        public const string CorridorStraight = @"
#D#
#.#
#.#
#.#
#D#";

        public const string CorridorCorner = @"
#D##
#..D
####";

        public const string CorridorT = @"
##D##
D...D
#####";

        public const string CorridorCross = @"
##D##
##.##
D...D
##.##
##D##";

        /// <summary>The hub of the floor. The tree grows at T; pillars around it give cover.</summary>
        public const string Heart = @"
#######D#######
#.............#
#.o.........o.#
#...##...##...#
#...#.....#...#
#.............#
#.............#
D......T......D
#.............#
#.............#
#...#.....#...#
#...##...##...#
#.o.........o.#
#.............#
#######D#######";

        public const string PillarHall = @"
#####D#####
#..C......#
#.#.....#.#
#.........#
D..#.E.#..D
#.........#
#.#..o..#.#
#.........#
#####D#####";

        /// <summary>Small maze of partitions: easy to lose sight of each other.</summary>
        public const string Warren = @"
###D#####
#...#..C#
#.#.#.#.#
#.#...#.D
#.#####.#
D.......#
#####.#.#
#E....#o#
#####D###";

        /// <summary>Passage with side niches to hide in.</summary>
        public const string Gallery = @"
###########
##.##o##.##
D.........D
##o##.##.##
###########";

        public const string Junction = @"
####D####
#o.....o#
#.......#
#..#.#..#
D...E...D
#..#.#..#
#.......#
#C.....o#
####D####";

        /// <summary>Row of cells along a hall.</summary>
        public const string Cells = @"
#########
#C#.#.#o#
#.#.#.#.#
D.......D
#.#.#.#.#
#.#E#.#.#
###D#####";

        public const string CorridorZigzag = @"
#D###
#..##
##..#
###D#";

        /// <summary>Source text and metadata of every starter room, for the editor tool.</summary>
        public static readonly IReadOnlyList<RoomTemplateSource> Sources = new[]
        {
            new RoomTemplateSource("Start", RoomKind.Start, Start),
            new RoomTemplateSource("Exit", RoomKind.Exit, Exit),
            new RoomTemplateSource("SmallRoom", RoomKind.Room, SmallRoom, weight: 3f),
            new RoomTemplateSource("Hall", RoomKind.Room, Hall, weight: 1.5f, maxPerFloor: 3),
            new RoomTemplateSource("Storeroom", RoomKind.Room, Storeroom),
            new RoomTemplateSource("LRoom", RoomKind.Room, LRoom, maxPerFloor: 2),
            new RoomTemplateSource("CorridorStraight", RoomKind.Corridor, CorridorStraight, weight: 3f),
            new RoomTemplateSource("CorridorCorner", RoomKind.Corridor, CorridorCorner, weight: 2f),
            new RoomTemplateSource("CorridorT", RoomKind.Corridor, CorridorT, weight: 1.5f),
            new RoomTemplateSource("CorridorCross", RoomKind.Corridor, CorridorCross, weight: 0.5f),
            new RoomTemplateSource("Heart", RoomKind.Heart, Heart),
            new RoomTemplateSource("PillarHall", RoomKind.Room, PillarHall, weight: 1.5f, maxPerFloor: 3),
            new RoomTemplateSource("Warren", RoomKind.Room, Warren, maxPerFloor: 2),
            new RoomTemplateSource("Gallery", RoomKind.Corridor, Gallery, weight: 1f, maxPerFloor: 2),
            new RoomTemplateSource("Junction", RoomKind.Room, Junction, weight: 1.5f),
            new RoomTemplateSource("Cells", RoomKind.Room, Cells, maxPerFloor: 2),
            new RoomTemplateSource("CorridorZigzag", RoomKind.Corridor, CorridorZigzag),
        };

        public static IReadOnlyList<RoomTemplate> CreateAll()
        {
            var templates = new List<RoomTemplate>(Sources.Count);
            foreach (RoomTemplateSource source in Sources)
            {
                templates.Add(source.Parse());
            }

            return templates;
        }
    }

    /// <summary>Unparsed room template: the text layout plus its generation metadata.</summary>
    public readonly struct RoomTemplateSource
    {
        public readonly string Name;
        public readonly RoomKind Kind;
        public readonly string Layout;
        public readonly float Weight;
        public readonly int MaxPerFloor;

        public RoomTemplateSource(string name, RoomKind kind, string layout, float weight = 1f, int maxPerFloor = 0)
        {
            Name = name;
            Kind = kind;
            Layout = layout;
            Weight = weight;
            MaxPerFloor = maxPerFloor;
        }

        public RoomTemplate Parse() => RoomTemplateParser.Parse(Name, Kind, Layout, Weight, MaxPerFloor);
    }
}
