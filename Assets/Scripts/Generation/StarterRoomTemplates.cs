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
#.........#
#..C...o..#
D....E....D
#.........#
#o.......C#
#####D#####";

        public const string Storeroom = @"
##D##
#...#
#.C.#
#o..#
#####";

        public const string LRoom = @"
###D#####
#.......#
#.C.....D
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

        public static IReadOnlyList<RoomTemplate> CreateAll()
        {
            return new List<RoomTemplate>
            {
                RoomTemplateParser.Parse("Start", RoomKind.Start, Start),
                RoomTemplateParser.Parse("Exit", RoomKind.Exit, Exit),
                RoomTemplateParser.Parse("SmallRoom", RoomKind.Room, SmallRoom, weight: 3f),
                RoomTemplateParser.Parse("Hall", RoomKind.Room, Hall, weight: 1.5f, maxPerFloor: 3),
                RoomTemplateParser.Parse("Storeroom", RoomKind.Room, Storeroom, weight: 1f),
                RoomTemplateParser.Parse("LRoom", RoomKind.Room, LRoom, weight: 1f, maxPerFloor: 2),
                RoomTemplateParser.Parse("CorridorStraight", RoomKind.Corridor, CorridorStraight, weight: 3f),
                RoomTemplateParser.Parse("CorridorCorner", RoomKind.Corridor, CorridorCorner, weight: 2f),
                RoomTemplateParser.Parse("CorridorT", RoomKind.Corridor, CorridorT, weight: 1.5f),
                RoomTemplateParser.Parse("CorridorCross", RoomKind.Corridor, CorridorCross, weight: 0.5f),
            };
        }
    }
}
