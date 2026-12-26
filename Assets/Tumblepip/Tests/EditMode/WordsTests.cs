using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tumblepip.Net;
using Tumblepip.UI;
using UnityEngine;

namespace Tumblepip.Tests
{
    public class WordsTests
    {
        [TearDown]
        public void TearDown() => Words.Language = "en";

        [Test]
        public void EveryTextInTheCodeIsTranslated()
        {
            var used = Directory.GetFiles(Path.Combine(Application.dataPath, "Tumblepip/Game"), "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\\bTr\\(\\s*\"([^\"]+)\"").Cast<Match>())
                .Select(m => m.Groups[1].Value).Append(PlayerName.Default).Distinct();
            Assert.That(Words.German.Keys, Is.EquivalentTo(used));
        }

        [Test]
        public void TranslationsUseTheSameValues()
        {
            static string Values(string text) =>
                string.Join(" ", Regex.Matches(text, "{\\d}").Cast<Match>().Select(m => m.Value).OrderBy(v => v));
            foreach (var (english, german) in Words.German.Select(w => (w.Key, w.Value)))
                Assert.That(Values(german), Is.EqualTo(Values(english)), english);
        }

        [TestCase("de-DE", "Zurück")]
        [TestCase("de-CH", "Zurück")]
        [TestCase("de", "Zurück")]
        [TestCase("gsw-CH", "Zurück")]
        [TestCase("en-GB", "Back")]
        [TestCase("en-US", "Back")]
        [TestCase("fr-CH", "Back")]
        [TestCase("", "Back")]
        public void FollowsThePhone(string language, string expected)
        {
            Words.Language = language;
            Assert.That(Words.Tr("Back"), Is.EqualTo(expected));
        }

        [Test]
        public void SwissGermanHasNoSharpS()
        {
            Words.Language = "de-DE";
            Assert.That(Words.Tr("Größe {0}", 1), Is.EqualTo("Größe 1"));
            Words.Language = "de-Latn-CH";
            Assert.That(Words.Tr("Größe {0}", 1), Is.EqualTo("Grösse 1"));
        }
    }
}
