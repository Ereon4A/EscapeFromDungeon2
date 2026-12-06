using System;
using System.Linq;
using EscapeFromDungeon.Generation;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class RoomTemplateParserTests
    {
        [Test]
        public void Parse_ReadsSizeTilesAndMarkers()
        {
            RoomTemplate room = RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#D#
#E#
###");

            Assert.That(room.Width, Is.EqualTo(3));
            Assert.That(room.Height, Is.EqualTo(3));
            // First line is the north edge, so the door is at y = 2
            Assert.That(room.GetTile(new Cell(1, 2)), Is.EqualTo(TileKind.Door));
            Assert.That(room.GetTile(new Cell(1, 1)), Is.EqualTo(TileKind.Floor));
            Assert.That(room.GetTile(new Cell(0, 0)), Is.EqualTo(TileKind.Wall));
            Assert.That(room.Markers.Single().Kind, Is.EqualTo(MarkerKind.Enemy));
            Assert.That(room.Markers.Single().Position, Is.EqualTo(new Cell(1, 1)));
        }

        [Test]
        public void Parse_DoorwayFacesTheOutside()
        {
            RoomTemplate room = RoomTemplateParser.Parse("Test", RoomKind.Room, @"
###
D.D
#D#");

            Assert.That(room.Doorways.Select(d => d.Facing),
                Is.EquivalentTo(new[] { Direction.West, Direction.East, Direction.South }));
        }

        [Test]
        public void Parse_SpacesAreEmptyAndAllowLShapes()
        {
            RoomTemplate room = RoomTemplateParser.Parse("Test", RoomKind.Room, @"
###
#.D
#.#
#.###
#...D
#####");

            Assert.That(room.Width, Is.EqualTo(5));
            Assert.That(room.GetTile(new Cell(4, 5)), Is.EqualTo(TileKind.Empty), "Short rows are padded with empty cells");
            Assert.That(room.Doorways, Has.Count.EqualTo(2));
        }

        [Test]
        public void Parse_UnknownCharacter_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#D#
#?#
###"));
        }

        [Test]
        public void Parse_NoDoorway_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
###
#.#
###"));
        }

        [Test]
        public void Parse_DoorwayInsideTheRoom_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#####
#.D.#
#####"));
        }

        [Test]
        public void Parse_FloorOnTheEdge_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#D#
...
###"));
        }

        [Test]
        public void Parse_StartWithoutPlayerMarker_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Start, @"
#D#
#.#
###"));
        }

        [Test]
        public void Parse_ExitMarkerOutsideExitRoom_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#D#
#X#
###"));
        }

        [Test]
        public void Parse_ChestInTheOpen_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
##D##
#...#
#.C.#
#...#
#####"));
        }

        [Test]
        public void Parse_ChestInAPassage_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#####
D.C.D
#####"));
        }

        [Test]
        public void Parse_DecorNextToADoorway_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
##D##
#.o.#
#...#
#####"));
        }

        [Test]
        public void Parse_ChestInACornerOrNiche_IsFine()
        {
            Assert.DoesNotThrow(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
##D##
#...#
#C#C#
#####"));
        }

        [Test]
        public void Parse_HeartWithoutTree_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Heart, @"
#D#
#.#
###"));
        }

        [Test]
        public void Parse_TreeOutsideHeart_Throws()
        {
            Assert.Throws<FormatException>(() => RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#D#
#T#
###"));
        }

        [Test]
        public void StarterTemplates_AllParse()
        {
            Assert.DoesNotThrow(() => StarterRoomTemplates.CreateAll());
        }
    }
}
