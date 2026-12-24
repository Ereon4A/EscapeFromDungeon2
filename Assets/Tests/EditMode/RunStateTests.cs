using EscapeFromDungeon.Run;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class RunStateTests
    {
        private const ulong Client = 3;

        [Test]
        public void NewInstance_StartsAtStartingFloorWithoutItems()
        {
            var state = new RunState();

            Assert.That(state.CurrentFloor, Is.EqualTo(RunState.StartingFloor));
            Assert.That(state.HasEscaped, Is.False);
            AssertEmpty(state.HostItems);
        }

        [Test]
        public void StartNewRun_ResetsFloorAndEveryonesItems()
        {
            var state = new RunState();
            state.Restore(11, 5, new PlayerItems(3, 2, true));
            state.ItemsOf(Client).Add(ItemKind.Battery);

            state.StartNewRun(77);

            Assert.That(state.RunSeed, Is.EqualTo(77));
            Assert.That(state.CurrentFloor, Is.EqualTo(RunState.StartingFloor));
            AssertEmpty(state.HostItems);
            AssertEmpty(state.ItemsOf(Client));
        }

        [Test]
        public void ItemsOf_KeepsPlayersApart()
        {
            var state = new RunState();

            state.ItemsOf(Client).Add(ItemKind.Battery);

            Assert.That(state.ItemsOf(Client).Batteries, Is.EqualTo(1));
            AssertEmpty(state.HostItems);
        }

        [Test]
        public void Restore_GivesTheSavedItemsToTheHostOnly()
        {
            var state = new RunState();

            state.Restore(5, 80, new PlayerItems(2, 1, false));

            Assert.That(state.HostItems.Batteries, Is.EqualTo(2));
            AssertEmpty(state.ItemsOf(Client));
        }

        [Test]
        public void DescendFloor_EveryoneLosesTheMapButKeepsOtherItems()
        {
            var state = new RunState();
            foreach (ulong player in new[] { RunState.HostId, Client })
            {
                state.ItemsOf(player).Add(ItemKind.Map);
                state.ItemsOf(player).Add(ItemKind.Battery);
            }

            state.DescendFloor();

            Assert.That(state.CurrentFloor, Is.EqualTo(RunState.StartingFloor - 1));
            foreach (ulong player in new[] { RunState.HostId, Client })
            {
                Assert.That(state.ItemsOf(player).HasMap, Is.False, $"player {player}");
                Assert.That(state.ItemsOf(player).Batteries, Is.EqualTo(1), $"player {player}");
            }
        }

        [Test]
        public void DescendFloor_FromLastFloor_Escapes()
        {
            var state = new RunState();
            state.Restore(0, 1, new PlayerItems());

            state.DescendFloor();

            Assert.That(state.HasEscaped, Is.True);
        }

        [Test]
        public void DescendFloor_KeepsRunSeedButChangesFloorSeed()
        {
            var state = new RunState();
            state.StartNewRun(12345);
            int seedBefore = state.FloorSeed;

            state.DescendFloor();

            Assert.That(state.RunSeed, Is.EqualTo(12345));
            Assert.That(state.FloorSeed, Is.Not.EqualTo(seedBefore));
            Assert.That(state.FloorSeed, Is.EqualTo(FloorSeeds.For(12345, RunState.StartingFloor - 1)));
        }

        [Test]
        public void RemovePlayer_ForgetsItemsOfAClientButNotOfTheHost()
        {
            var state = new RunState();
            state.ItemsOf(Client).Add(ItemKind.Battery);
            state.HostItems.Add(ItemKind.Battery);

            state.RemovePlayer(Client);
            state.RemovePlayer(RunState.HostId);

            AssertEmpty(state.ItemsOf(Client));
            Assert.That(state.HostItems.Batteries, Is.EqualTo(1));
        }

        [Test]
        public void FollowHost_GivesTheSameFloorSeedAsTheHost()
        {
            var host = new RunState();
            host.Restore(-1234, 42, new PlayerItems());
            var client = new RunState();

            client.FollowHost(host.RunSeed, host.CurrentFloor);

            Assert.That(client.CurrentFloor, Is.EqualTo(42));
            Assert.That(client.FloorSeed, Is.EqualTo(host.FloorSeed));
        }

        private static void AssertEmpty(PlayerItems items)
        {
            Assert.That(items.Batteries, Is.Zero);
            Assert.That(items.Adrenaline, Is.Zero);
            Assert.That(items.HasMap, Is.False);
        }
    }
}
