using System.Linq;
using EscapeFromDungeon.Generation;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class RoomShapeTests
    {
        // 4 wide, 3 tall, one doorway facing north at (1, 2)
        private static RoomTemplate Corner() => RoomTemplateParser.Parse("Corner", RoomKind.Corridor, @"
#D##
#..D
####");

        [Test]
        public void NoRotation_KeepsTheTemplate()
        {
            var shape = new RoomShape(Corner(), 0);

            Assert.That(shape.Width, Is.EqualTo(4));
            Assert.That(shape.Height, Is.EqualTo(3));
            Assert.That(shape.Doorways.Select(d => d.Facing), Is.EquivalentTo(new[] { Direction.North, Direction.East }));
        }

        [Test]
        public void QuarterTurn_SwapsSizeAndTurnsDoorwaysClockwise()
        {
            var shape = new RoomShape(Corner(), 1);

            Assert.That(shape.Width, Is.EqualTo(3));
            Assert.That(shape.Height, Is.EqualTo(4));
            Assert.That(shape.Doorways.Select(d => d.Facing), Is.EquivalentTo(new[] { Direction.East, Direction.South }));
        }

        [Test]
        public void EveryRotation_DoorwaysStillOpenToTheOutside()
        {
            RoomTemplate template = Corner();
            for (int rotation = 0; rotation < 4; rotation++)
            {
                var shape = new RoomShape(template, rotation);
                foreach (Doorway doorway in shape.Doorways)
                {
                    Assert.That(shape.GetTile(doorway.Position), Is.EqualTo(TileKind.Door), $"rotation {rotation}");
                    Assert.That(shape.GetTile(doorway.Position.Step(doorway.Facing)), Is.EqualTo(TileKind.Empty), $"rotation {rotation}");
                    Assert.That(shape.GetTile(doorway.Position.Step(doorway.Facing.Opposite())), Is.EqualTo(TileKind.Floor), $"rotation {rotation}");
                }
            }
        }

        [Test]
        public void EveryRotation_KeepsTheNumberOfCells()
        {
            RoomTemplate template = StarterRoomTemplates.CreateAll().First(t => t.Name == "LRoom");
            int expected = new RoomShape(template, 0).OccupiedCells.Count;

            for (int rotation = 1; rotation < 4; rotation++)
            {
                Assert.That(new RoomShape(template, rotation).OccupiedCells, Has.Count.EqualTo(expected));
            }
        }

        [Test]
        public void MarkersFollowTheRotation()
        {
            RoomTemplate template = RoomTemplateParser.Parse("Test", RoomKind.Room, @"
#D###
#E..#
#####");

            for (int rotation = 0; rotation < 4; rotation++)
            {
                var shape = new RoomShape(template, rotation);
                Marker marker = shape.Markers.Single();
                Assert.That(shape.GetTile(marker.Position), Is.EqualTo(TileKind.Floor), $"rotation {rotation}");
            }
        }
    }
}
