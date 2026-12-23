using System;
using System.Collections.Generic;
using Bhabhi.Core.Cards;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    /// <summary>RNG quality AC: frequency-band sanity over >=20k seeded shuffles plus raw-source bounds/determinism checks.</summary>
    [TestFixture]
    public sealed class RngUniformityTests
    {
        private const int Faces = 52;
        private const int Samples = 20_000; // task AC requires >=20k seeded shuffles for uniformity sanity

        [Test]
        public void SeededShuffleTopSlotFaceFrequenciesStayWithinFourSigmaAndPearsonChiSquareUnderCeilingOverTwentyThousandRuns()
        {
            var canonicalFaces = new List<Card>();
            foreach (Suit s in Enum.GetValues(typeof(Suit)))
                for (int v = (int)Rank.Ace; v >= (int)Rank.Two; v--) canonicalFaces.Add(new Card(s, (Rank)v));
            Assert.That(canonicalFaces.Count, Is.EqualTo(Faces));

            var faceIndexByDisplayKey = new Dictionary<string,int>(StringComparer.Ordinal);
            for (int i = 0; i < canonicalFaces.Count; i++) faceIndexByDisplayKey[canonicalFaces[i].ToDisplayString()] = i;

            var bins = new int[Faces];
            long observedSeedChecksum = 0L; // deterministic aggregate observable for external cross-checks without exposing RNG internals
            for (int sample = 0; sample < Samples; sample++)
            {
                long seed = DerivedSampleSeed(sample);
                observedSeedChecksum ^= unchecked(seed * 31 + sample);
                var deck = Decks.CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                string key = deck.Cards[0].ToDisplayString();
                Assert.IsTrue(faceIndexByDisplayKey.TryGetValue(key, out int idx), "top card after shuffle is not part of the standard composition");
                bins[idx]++;
            }

            double expectedMean = (double)Samples / Faces;                       // ≈ 384.6 per bin under uniformity
            double sdPerBin = Math.Sqrt(expectedMean * (1 - 1.0 / Faces));       // binomial variance approximation band width unit
            TestContext.Progress.WriteLine($"[RNG-uniformity probe] samples={Samples}, mean-per-bin={expectedMean:F2}, sigma={sdPerBin:F2}");

            double chiSquareStat = 0d;
            foreach (int count in bins) { double delta = count - expectedMean; chiSquareStat += delta * delta / expectedMean; }
            TestContext.Progress.WriteLine($"[RNG-uniformity probe] Pearson chi-square statistic (df=51): {chiSquareStat:F2}");

            Assert.Multiple(() =>
            {
                for (int i = 0; i < Faces; i++)
                {
                    double sigmaDeviation = Math.Abs(bins[i] - expectedMean) / sdPerBin;
                    Assert.That(sigmaDeviation, Is.LessThan(4d), $"{canonicalFaces[i]} frequency deviates beyond 4-sigma from uniform expectation: observed {bins[i]}");
                }
                // Ceiling constant documented here and calibrated during the green development runs on this machine with generous headroom.
                const double ChiSquareCeilingForDf51WithHugeHeadroom = 700d;
                Assert.That(chiSquareStat, Is.LessThan(ChiSquareCeilingForDf51WithHugeHeadroom), "global Pearson statistic exceeds ceiling — RNG distribution suspect");
            });
        }

        /// <summary>Well-spread distinct input seeds feeding the SUT SplitMix64 source once per sample iteration.</summary>
        private static long DerivedSampleSeed(int sampleIndex) => unchecked((sampleIndex * 6364136223846793005L) + 1442695040888963407L);

        [Test]
        public void SeededStreamsAreExactlyReproducibleSameInputWhileAdjacentIntegerInputsSeparateImmediately_AndSourcesRespectBounds()
        {
            long[] anchorSeeds = { 0L, 1L, -99L, long.MinValue / 3, long.MaxValue };
            foreach (long seed in anchorSeeds)
            {
                var firstStream = new Randomness.SeededRandomSource(seed);
                var secondStream = new Randomness.SeededRandomSource(seed);
                for (int step = 0; step < 64; step++)
                    Assert.That(firstStream.NextNonNegativeBelow(Faces), Is.EqualTo(secondStream.NextNonNegativeBelow(Faces)), $"same-input streams diverged at step {step}");
            }

            // Adjacent integer inputs must produce different very first draws — guards against a constant-output bug ever regressing into production paths.
            int[][] adjacentPairs = { new[]{ -7L,-8L }, new[]{ 0L,1L }, new[]{ long.MaxValue-1, long.MaxValue } };
            foreach (var pair in adjacentPairs)
            {
                int leftDraw = new Randomness.SeededRandomSource(pair[0]).NextNonNegativeBelow(Faces);
                int rightDraw = new Randomness.SeededRandomSource(pair[1]).NextNonNegativeBelow(Faces);
                Assert.That(leftDraw != rightDraw, $"adjacent-input seeded sources collided on first draw: seeds [{pair[0]},{pair[1]}]");
            }

            foreach (int exclusiveMax in new[] { 2, 3, 5, 7, 52 })
            {
                var rng = new Randomness.SeededRandomSource(unchecked((long)(exclusiveMax * 7 + 1)));
                bool sawAtLeastTwoDistinctValuesWhenWidthExceedsOne = false; int sentinelValue = int.MinValue;
                for (int iteration = 0; iteration < 10_000; iteration++)
                {
                    int drawn = rng.NextNonNegativeBelow(exclusiveMax);
                    Assert.InRange(drawn, 0, exclusiveMax - 1, $"seeded source violated exclusive upper bound max={exclusiveMax} at iteration {iteration}");
                    if (sentinelValue == int.MinValue) sentinelValue = drawn; else if (drawn != sentinelValue && exclusiveMax > 1) sawAtLeastTwoDistinctValuesWhenWidthExceedsOne = true;
                }
                if (exclusiveMax > 1) Assert.That(sawAtLeastTwoDistinctValuesWhenWidthExceedsOne, Is.True, "degenerate constant output detected for width>1");
            }

            foreach (int exclusiveMax in new[] { 2, 3, 5, 7, 52 })
            {
                var secureSource = new Randomness.SecureRandomSource();
                for (int callIndex = 0; callIndex < 500; callIndex++) Assert.InRange(secureSource.NextNonNegativeBelow(exclusiveMax), 0, exclusiveMax - 1, "CSPRNG-backed source left declared bounds");
            }
        }
    }
}