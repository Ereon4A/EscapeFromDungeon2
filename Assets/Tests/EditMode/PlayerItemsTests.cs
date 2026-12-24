using System;
using System.Collections.Generic;
using EscapeFromDungeon.Run;
using NUnit.Framework;

namespace EscapeFromDungeon.Tests
{
    public class PlayerItemsTests
    {
        [Test]
        public void TryUse_WithoutItems_ReturnsFalseAndStaysAtZero()
        {
            var items = new PlayerItems();

            Assert.That(items.TryUse(ItemKind.Battery), Is.False);
            Assert.That(items.TryUse(ItemKind.Adrenaline), Is.False);
            Assert.That(items.Batteries, Is.Zero);
            Assert.That(items.Adrenaline, Is.Zero);
        }

        [Test]
        public void TryUse_TakesOneItemOfThatKindOnly()
        {
            var items = new PlayerItems(2, 2, false);

            Assert.That(items.TryUse(ItemKind.Battery), Is.True);

            Assert.That(items.Batteries, Is.EqualTo(1));
            Assert.That(items.Adrenaline, Is.EqualTo(2));
        }

        [Test]
        public void TryUse_Map_IsNeverUsedUp()
        {
            var items = new PlayerItems(0, 0, true);

            Assert.That(items.TryUse(ItemKind.Map), Is.False);
            Assert.That(items.HasMap, Is.True);
        }

        [Test]
        public void NegativeCounts_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerItems(-1, 0, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerItems(0, -1, false));
        }

        [Test]
        public void ChestLoot_WithoutMap_GivesEveryKind()
        {
            var found = new HashSet<ItemKind>(RollMany(hasMap: false));

            Assert.That(found.SetEquals(new[] { ItemKind.Battery, ItemKind.Adrenaline, ItemKind.Map }), Is.True);
        }

        [Test]
        public void ChestLoot_WithMap_NeverGivesASecondOne()
        {
            Assert.That(RollMany(hasMap: true).Contains(ItemKind.Map), Is.False);
        }

        private static List<ItemKind> RollMany(bool hasMap)
        {
            var random = new Random(1);
            var rolls = new List<ItemKind>();
            for (int i = 0; i < 1000; i++) rolls.Add(ChestLoot.Roll(random, hasMap));
            return rolls;
        }
    }
}
