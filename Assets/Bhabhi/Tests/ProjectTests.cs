using System;
using System.Linq;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Randomness;
using Bhabhi.UI;
using NUnit.Framework;
using UnityEngine;

namespace Bhabhi.Tests
{
    /// <summary>Checks that need Unity's compiler and assets. The rules themselves are covered in tests/Bhabhi.Core.Tests.</summary>
    public sealed class ProjectTests
    {
        [TearDown]
        public void TearDown() => Strings.Language = Language.English;

        [Test]
        public void CoreDealsAFullDeckInsideUnity([Values(4, 5, 6)] int players)
        {
            var engine = new MatchEngine(new MatchSettings(players), new SeededRandomSource(1));
            Assert.That(Enumerable.Range(0, players).SelectMany(engine.HandOf).Distinct().Count(), Is.EqualTo(52));
        }

        [Test]
        public void EveryTextExistsAndFormatsInEveryLanguage([Values] Language language)
        {
            Strings.Language = language;
            foreach (string key in Strings.Keys) Assert.That(Strings.Get(key, "a", "b"), Is.Not.Empty, key);
        }

        [TestCase(SystemLanguage.Hindi, Language.Hindi)]
        [TestCase(SystemLanguage.French, Language.English)]
        public void FirstLaunchFollowsTheSystemLanguage(SystemLanguage system, Language expected) =>
            Assert.That(App.FirstLanguage(system), Is.EqualTo(expected));

        /// <summary>Left at the default, Unity plays at 24 kHz on Android, which sounds dull and adds delay.</summary>
        [Test]
        public void SoundPlaysAtFullQuality() =>
            Assert.That(System.IO.File.ReadAllText("ProjectSettings/AudioManager.asset"), Does.Contain("m_SampleRate: 48000"));

        /// <summary>Without this, turning the phone can freeze the app: Android waits for a picture and Unity waits for the focus.</summary>
        [Test]
        public void TheAppKeepsDrawingWithoutFocus() => Assert.That(UnityEditor.PlayerSettings.runInBackground, Is.True);

        [Test]
        public void EverySettingChoiceHasAName()
        {
            foreach (Type type in new[] { typeof(TableTheme), typeof(Handedness), typeof(LoserLabel), typeof(LastCardMode), typeof(Suit) })
                foreach (string name in Enum.GetNames(type)) Assert.That(Strings.Get(name), Is.Not.Empty);
        }

        [Test]
        public void EveryMoveErrorIsExplained()
        {
            foreach (MoveError error in Enum.GetValues(typeof(MoveError))) Assert.That(Strings.Explain(error, Suit.Hearts), Is.Not.Empty);
        }

        [TestCase(1080, 2400, 420, 2.625f)]
        [TestCase(720, 1280, 320, 2f)]
        [TestCase(320, 568, 160, 568f / 640)]
        [TestCase(1600, 2560, 320, 1600f / 560)]
        [TestCase(2400, 1080, 420, 2.625f)]
        [TestCase(1280, 720, 320, 1280f / 720)]
        [TestCase(568, 320, 160, 568f / 720)]
        [TestCase(2560, 1600, 320, 2560f / 960)]
        public void LayoutScaleSuitsTheScreen(float width, float height, float dpi, float expected) =>
            Assert.That(App.ScaleFor(width, height, dpi), Is.EqualTo(expected).Within(0.001f));
    }
}
