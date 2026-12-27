using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tumblepip.Domain;
using Tumblepip.Session;

namespace Tumblepip.Tests
{
    public class GardenTests
    {
        private static IEnumerable<Challenge> Samples()
        {
            var random = new Random(5);
            foreach (var mode in new[] { GameMode.Endless, GameMode.Countdown, GameMode.Orders })
            {
                yield return new Challenge(mode, 0, 0);
                yield return new Challenge(mode, ushort.MaxValue, Challenge.MaxScore);
                for (var i = 0; i < 200; i++)
                    yield return new Challenge(mode, (ushort)random.Next(65536), random.Next(5000));
            }
        }

        [Test]
        public void ACodeHasTheWholeChallenge()
        {
            foreach (var challenge in Samples())
            {
                Assert.That(challenge.Code, Does.Match("^PIP(-[0-9A-HJKMNP-TV-Z]{3}){3}$"));
                Assert.That(Challenge.TryFind(challenge.Code, out var read), Is.True, challenge.Code);
                Assert.That((read.Mode, read.Number, read.Score), Is.EqualTo((challenge.Mode, challenge.Number, challenge.Score)));
            }
        }

        [Test]
        public void CodesAreFoundHoweverTheyAreWritten()
        {
            // Has a 0 and a 1, which are easy to mistake.
            var code = Samples().Select(c => c.Code).First(c => c.Contains('0') && c.Contains('1'));
            foreach (var text in new[]
            {
                code.ToLowerInvariant(), code.Replace("-", ""), code.Replace("-", " "), code.Substring(4), " " + code + "\n",
                code.Replace('0', 'O').Replace('1', 'l'), code.Substring(4).Replace('1', 'I'),
                $"I scored 120 points in Tumblepip (Endless). Enter this code under Friends: {code}\nhttps://play.google.com/store",
            })
            {
                Assert.That(Challenge.TryFind(text, out var found), Is.True, text);
                Assert.That(found.Code, Is.EqualTo(code));
            }
        }

        [Test]
        public void WrongCodesAreNoticed()
        {
            foreach (var text in new[] { null, "", "PIP", "hello", "PIP-000-000", "PIP-000-000-0000", "ÄÖÜ-ÄÖÜ-ÄÖÜ", "UUU-UUU-UUU", "PIP-PIP-PIP-PIP-PIP" })
                Assert.That(Challenge.TryFind(text, out _), Is.False, text);
            var tried = 0;
            var missed = 0;
            foreach (var code in Samples().Select(c => c.Code))
            {
                for (var i = 4; i < code.Length; i++)
                {
                    if (code[i] == '-') continue;
                    tried++;
                    if (Challenge.TryFind(code.Substring(0, i) + (code[i] == '7' ? '8' : '7') + code.Substring(i + 1), out var read)
                        && read.Code != code) missed++;
                }
            }
            Assert.That(missed / (float)tried, Is.LessThan(0.01f));
        }

        [Test]
        public void TheSameCodeStartsTheSameGame()
        {
            var challenge = new Challenge(GameMode.Orders, 1234, 56);
            Assert.That(Challenge.TryFind(challenge.Code, out var read), Is.True);
            Assert.That(SavedGame.Write(read.Start()), Is.EqualTo(SavedGame.Write(challenge.Start())));
            Assert.That(read.Start().Config.Mode, Is.EqualTo(GameMode.Orders));
            var starts = Enumerable.Range(0, 200).Select(i => SavedGame.Write(new Challenge(GameMode.Endless, (ushort)i, 0).Start()));
            Assert.That(starts.Distinct().Count(), Is.EqualTo(200));
        }

        [Test]
        public void OnlySoloModesCanBeChallenges()
        {
            Assert.Throws<ArgumentException>(() => new Challenge(GameMode.Versus, 1, 1));
            Assert.That(new Challenge(GameMode.Endless, 1, -5).Score, Is.EqualTo(0));
            Assert.That(new Challenge(GameMode.Endless, 1, int.MaxValue).Score, Is.EqualTo(Challenge.MaxScore));
        }

        /// <summary>
        /// If this fails, the same code now starts another game. Raise the rules
        /// number in Challenge, and replace the code.
        /// </summary>
        [Test]
        public void CodesFromBeforeStillStartTheSameGame()
        {
            var game = new Challenge(GameMode.Endless, 1, 100).Start();
            var runner = new MatchRunner(game);
            for (var i = 0; i < 3000 && !game.IsOver; i++)
            {
                runner.Press(0, Directions.All[i / 25 * 7 / 3 % 4]);
                runner.Release(0);
                runner.Step();
            }
            var sum = game.Dice.Aggregate(17, (s, d) => unchecked((s * 31) + (d.X * 100) + (d.Y * 10) + d.Top));
            Assert.That((new Challenge(GameMode.Endless, 1, 100).Code, sum), Is.EqualTo(("PIP-PHW-PVK-K4F", 1102710848)));
        }

        [Test]
        public void TheGardenGrowsStepByStep()
        {
            Assert.That(Garden.GrownWith(0), Is.EqualTo(0));
            Assert.That(Garden.GrownWith(int.MaxValue), Is.EqualTo(Garden.Plants.Count));
            for (var i = 0; i < Garden.Plants.Count; i++)
            {
                Assert.That(Garden.GrownWith(Garden.Plants[i].Seeds), Is.EqualTo(i + 1));
                Assert.That(Garden.GrownWith(Garden.Plants[i].Seeds - 1), Is.EqualTo(i));
            }
        }

        [Test]
        public void LooksAreUnlockedByWhatWasDone()
        {
            var nothing = new Progress();
            var all = new Progress(5000, 20, Puzzle.All.Count, 50);
            Assert.That(Garden.CountUnlocked(nothing), Is.EqualTo(2));
            foreach (Hat hat in Enum.GetValues(typeof(Hat)))
            {
                Assert.That(Garden.IsUnlocked(Garden.MilestoneOf(hat), nothing), Is.EqualTo(hat == Hat.None));
                Assert.That(Garden.IsUnlocked(Garden.MilestoneOf(hat), all), Is.True);
            }
            foreach (Leaves leaves in Enum.GetValues(typeof(Leaves)))
            {
                Assert.That(Garden.IsUnlocked(Garden.MilestoneOf(leaves), nothing), Is.EqualTo(leaves == Leaves.Green));
                Assert.That(Garden.IsUnlocked(Garden.MilestoneOf(leaves), all), Is.True);
            }
            Assert.That(Garden.CountUnlocked(all), Is.EqualTo(Garden.Plants.Count + 11));
        }

        [Test]
        public void UnknownLooksBecomePlain()
        {
            for (var i = 0; i < 256; i++)
            {
                var look = Look.FromByte((byte)i);
                Assert.That(Enum.IsDefined(typeof(Hat), look.Hat) && Enum.IsDefined(typeof(Leaves), look.Leaves), Is.True);
                Assert.That(Look.FromByte(look.ToByte()), Is.EqualTo(look));
            }
            Assert.That(Look.FromByte(255), Is.EqualTo(new Look()));
        }
    }
}
