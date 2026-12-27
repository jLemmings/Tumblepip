using System;
using System.Linq;
using NUnit.Framework;
using Tumblepip.Session;

namespace Tumblepip.Tests
{
    public class ShopTests
    {
        [Test]
        public void TheFirstOfEverythingIsFreeAndTheRestGetsMoreExpensive()
        {
            foreach (var prices in new[]
            {
                Enum.GetValues(typeof(DiceSkin)).Cast<DiceSkin>().Select(Shop.PriceOf).ToList(),
                Enum.GetValues(typeof(World)).Cast<World>().Select(Shop.PriceOf).ToList(),
            })
            {
                Assert.That(prices[0], Is.EqualTo(0));
                Assert.That(prices, Is.Ordered);
                Assert.That(prices, Is.Unique);
            }
        }

        [Test]
        public void EveryTwoDiceAreACoinHoweverTheyAreCounted()
        {
            Assert.That(Shop.CoinsFor(0, 1), Is.EqualTo(0));
            Assert.That(Shop.CoinsFor(1, 2), Is.EqualTo(1));
            Assert.That(Enumerable.Range(0, 101).Sum(i => Shop.CoinsFor(i, i + 1)), Is.EqualTo(Shop.CoinsFor(0, 101)));
        }

        [Test]
        public void ThereIsOneGiftADayAndAWeekStartsAgain()
        {
            Assert.That(Shop.HasGift(20261224, 0), Is.True);
            Assert.That(Shop.HasGift(20261224, 20261224), Is.False);
            Assert.That(Shop.HasGift(20261223, 20261224), Is.False, "the clock was turned back");
            Assert.That(Shop.HasGift(20270101, 20261224), Is.True);
            Assert.That(Enumerable.Range(0, 7).Select(Shop.GiftFor), Is.EqualTo(Shop.Gifts).And.Ordered);
            Assert.That(Shop.GiftFor(7), Is.EqualTo(Shop.Gifts[0]));
        }
    }
}
