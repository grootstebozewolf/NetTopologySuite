// SPDX-License-Identifier: BSD-3-Clause
// AI-drafted, human-reviewed.

using System;
using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Curves;
using NUnit.Framework;
using K = NetTopologySuite.Geometries.Curves.ExactArcArcClassifier;

namespace NetTopologySuite.Tests.NUnit.Geometries.Curves
{
    /// <summary>
    /// Locks <see cref="ExactArcArcClassifier"/> to the vm_compute witnesses of
    /// NetTopologySuite.Proofs theories/CircularCookArcArcZ.v (claimId
    /// 0007-arc-arc-z, lemmas aa_Z01 … aa_Z10_joint).
    /// </summary>
    public class ExactArcArcClassifierTest
    {
        private const string I = "(Interior,Interior)";

        private static readonly double[] U = { -5, 0, 0, 5, 5, 0 };
        private static readonly double[] L = { 5, 0, 0, -5, -5, 0 };
        private static readonly double[] A7 = { 2, 0, 7, 5, 12, 0 };
        private static readonly double[] A10 = { 5, 0, 10, 5, 15, 0 };
        private static readonly double[] A3 = { 1, 0, 3, 2, 5, 0 };
        private static readonly double[] V = { -5, 5, 0, 0, 5, 5 };
        private static readonly double[] S = { -3, 0, 0, 3, 3, 0 };

        private static K.Result R(double[] a, double[] b)
            => K.Classify(new Coordinate(a[0], a[1]), new Coordinate(a[2], a[3]), new Coordinate(a[4], a[5]),
                          new Coordinate(b[0], b[1]), new Coordinate(b[2], b[3]), new Coordinate(b[4], b[5]));

        private static double[] Rev(double[] a) => new[] { a[4], a[5], a[2], a[3], a[0], a[1] };

        [Test]
        public void LockedWitnesses_MatchRocq()
        {
            Assert.That(R(U, A7).ToString(), Is.EqualTo($"Hit1Plus {I}"), "aa_Z01");
            Assert.That(R(L, A7).ToString(), Is.EqualTo("Empty"), "aa_Z02");
            Assert.That(R(U, V).ToString(), Is.EqualTo($"Hit2 {I} {I}"), "aa_Z03");
            Assert.That(R(U, A10).ToString(), Is.EqualTo("Touch (AtEnd,AtStart)"), "aa_Z04");
            Assert.That(R(U, A3).ToString(), Is.EqualTo("Touch (AtEnd,AtEnd)"), "aa_Z05");
            Assert.That(R(U, L).ToString(), Is.EqualTo("Cocircular"), "aa_Z06");
            Assert.That(R(U, S).ToString(), Is.EqualTo("Empty"), "aa_Z07");
            Assert.That(R(U, new double[] { 20, 0, 25, 5, 30, 0 }).ToString(), Is.EqualTo("Empty"), "aa_Z08");
            Assert.That(R(new double[] { 0, 0, 1, 0, 2, 0 }, U).ToString(), Is.EqualTo("Decline"), "aa_Z09a");
            Assert.That(R(U, new double[] { 5, 0, -5, 0, 5, 0 }).ToString(), Is.EqualTo("Decline"), "aa_Z09b");
            Assert.That(R(A7, U).ToString(), Is.EqualTo($"Hit1Minus {I}"), "aa_Z01_swap");
            Assert.That(R(Rev(U), A10).ToString(), Is.EqualTo("Touch (AtStart,AtStart)"), "aa_Z04_rev");
            Assert.That(R(new double[] { 0, 0, 1, 1, 2, 0 }, new double[] { 2, 0, 3, -1, 4, 0 }).ToString(),
                Is.EqualTo("Touch (AtEnd,AtStart)"), "aa_Z10_joint");
        }

        [Test]
        public void RadicalPoints_AreOnBothCircles()
        {
            // aa_Z03: the radical points are (∓√18.75, 2.5); plus is the left
            // one seen from O1 = (0,0) towards O2 = (0,5).
            var r = R(U, V);
            var plus = K.Point(r, 1);
            var minus = K.Point(r, -1);
            Assert.That(plus.X, Is.EqualTo(-Math.Sqrt(18.75)).Within(1e-12));
            Assert.That(plus.Y, Is.EqualTo(2.5).Within(1e-12));
            Assert.That(minus.X, Is.EqualTo(Math.Sqrt(18.75)).Within(1e-12));
            Assert.That(minus.Y, Is.EqualTo(2.5).Within(1e-12));
        }

        [Test]
        public void Cocircular_OverlapAndTouch()
        {
            var hits = new System.Collections.Generic.List<int>();
            // Upper and lower semicircles of one circle touch at both ends.
            Assert.That(K.CocircularContacts(R(U, L), hits), Is.False);
            Assert.That(hits, Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
            // Upper semicircle against the quarter (5,0)…(0,5): positive overlap.
            hits.Clear();
            Assert.That(K.CocircularContacts(R(U, new double[] { 5, 0, 3, 4, 0, 5 }), hits), Is.True);
        }

        [Test]
        public void TangencyBand_IsDecidedExactly()
        {
            // External kiss at (5,0) and a one-ulp-scale nudge of the second
            // circle's centre either way: Touch, a crossing pair, or nothing.
            Assert.That(R(U, A10).Kind, Is.EqualTo(K.Kind.Touch));
            double e = Math.Pow(2, -40);
            var nearer = new[] { 5 - e, 0, 10 - e, 5, 15 - e, 0 };
            var farther = new[] { 5 + e, 0, 10 + e, 5, 15 + e, 0 };
            Assert.That(R(new double[] { -5, 0, 0, 5, 5, 0 }, nearer).Kind, Is.EqualTo(K.Kind.Hit1Minus).Or.EqualTo(K.Kind.Hit1Plus).Or.EqualTo(K.Kind.Hit2));
            Assert.That(R(new double[] { -5, 0, 0, 5, 5, 0 }, farther).Kind, Is.EqualTo(K.Kind.Empty));
        }

        [Test]
        public void PowerOfTwoScaleAndDyadicShift_LeaveVerdictUnchanged()
        {
            var rnd = new Random(20261220);
            for (int n = 0; n < 5000; n++)
            {
                var v = new double[12];
                for (int i = 0; i < 12; i++) v[i] = rnd.Next(-8, 9);
                double s = Math.Pow(2, rnd.Next(0, 40));
                double tx = rnd.Next(-1000, 1000) * 0.25, ty = rnd.Next(-1000, 1000) * 0.25;
                var w = new double[12];
                for (int i = 0; i < 12; i += 2) { w[i] = v[i] * s + tx; w[i + 1] = v[i + 1] * s + ty; }
                Assert.That(R(Slice(w, 0), Slice(w, 6)).ToString(),
                    Is.EqualTo(R(Slice(v, 0), Slice(v, 6)).ToString()), string.Join(",", v));
            }
        }

        private static double[] Slice(double[] a, int o) => new[] { a[o], a[o + 1], a[o + 2], a[o + 3], a[o + 4], a[o + 5] };
    }
}
