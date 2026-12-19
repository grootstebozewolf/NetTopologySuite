// SPDX-License-Identifier: BSD-3-Clause
// AI-drafted, human-reviewed.

using System;
using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Curves;
using NUnit.Framework;
using K = NetTopologySuite.Geometries.Curves.ExactLineArcClassifier;

namespace NetTopologySuite.Tests.NUnit.Geometries.Curves
{
    /// <summary>
    /// Locks <see cref="ExactLineArcClassifier"/> to the vm_compute witnesses
    /// of NetTopologySuite.Proofs theories/CircularCookLineArcZ.v (claimId
    /// 0007-line-arc-z, lemmas lv_Z01 … lv_Z25 and their reversals): the C#
    /// port must return exactly the classifier line the Rocq corpus proves.
    /// </summary>
    public class ExactLineArcClassifierTest
    {
        private const string I = "(Interior,Interior)";
        private const string MuES = "(End,AtStart)";
        private const string MuSE = "(Start,AtEnd)";

        // Arcs of the locked witness set (start, mid, end).
        private static readonly long[] U = { -5, 0, 0, 5, 5, 0 };     // upper semicircle
        private static readonly long[] L = { 5, 0, 0, -5, -5, 0 };    // lower semicircle
        private static readonly long[] R = { 0, 5, 5, 0, 0, -5 };     // right semicircle
        private static readonly long[] Q = { 5, 0, 3, 4, 0, 5 };      // quarter
        private static readonly long[] Maj = { 5, 0, -5, 0, 0, 5 };   // 270° major arc
        private static readonly long[] RQ = { 0, 5, 3, 4, 5, 0 };     // GEOS test_3d quarter
        private static readonly long[] G = { 0, 0, 2, 2, 4, 0 };      // GEOS test 30

        private static string Z(long px, long py, long p1x, long p1y, long[] arc)
            => K.Classify(px, py, p1x, p1y, arc[0], arc[1], arc[2], arc[3], arc[4], arc[5]).ToString();

        private static string D(double px, double py, double p1x, double p1y,
            double ax, double ay, double mx, double my, double cx, double cy)
            => K.Classify(new Coordinate(px, py), new Coordinate(p1x, p1y),
                new Coordinate(ax, ay), new Coordinate(mx, my), new Coordinate(cx, cy)).ToString();

        [Test]
        public void LockedWitnesses_MatchRocq()
        {
            Assert.That(Z(-5, 4, 5, 4, U), Is.EqualTo($"Hit2 {I} {I}"), "lv_Z01");
            Assert.That(Z(0, 4, 5, 4, U), Is.EqualTo($"Hit1Plus {I}"), "lv_Z02");
            Assert.That(Z(-5, 5, 5, 5, U), Is.EqualTo($"Touch {I}"), "lv_Z03");
            Assert.That(Z(-5, 6, 5, 6, U), Is.EqualTo("Empty"), "lv_Z04");
            Assert.That(Z(-5, -4, 5, -4, U), Is.EqualTo("Empty"), "lv_Z05");
            Assert.That(Z(-1, 4, 1, 4, U), Is.EqualTo("Empty"), "lv_Z06");
            Assert.That(Z(3, 4, 3, 0, U), Is.EqualTo("Hit1Minus (Start,Interior)"), "lv_Z07");
            Assert.That(Z(-5, 0, 5, 0, L), Is.EqualTo($"Hit2 {MuES} {MuSE}"), "lv_Z08");
            Assert.That(Z(5, 5, 5, 0, R), Is.EqualTo("Touch (End,Interior)"), "lv_Z09");
            Assert.That(Z(0, 10, 0, 5, R), Is.EqualTo($"Hit1Minus {MuES}"), "lv_Z10");
            Assert.That(Z(-5, 4, 5, 4, Maj), Is.EqualTo($"Hit1Minus {I}"), "lv_Z11");
            Assert.That(Z(-5, -4, 5, -4, Maj), Is.EqualTo($"Hit2 {I} {I}"), "lv_Z12");
            Assert.That(Z(-6, 0, 6, 0, U), Is.EqualTo("Hit2 (Interior,AtEnd) (Interior,AtStart)"), "lv_Z13");
            Assert.That(Z(1, 5, 5, 5, U), Is.EqualTo("Empty"), "lv_Z14");
            Assert.That(Z(-5, 5, 5, 5, L), Is.EqualTo("Empty"), "lv_Z15");
            Assert.That(Z(0, -5, 0, 6, Q), Is.EqualTo("Hit1Plus (Interior,AtEnd)"), "lv_Z18");
            Assert.That(Z(1, 0, 3, 4, G), Is.EqualTo($"Hit1Plus {I}"), "lv_Z19");
            Assert.That(Z(4, 5, 4, -5, R), Is.EqualTo($"Hit2 {I} {I}"), "lv_Z20");
            Assert.That(Z(4, 5, 4, -5, RQ), Is.EqualTo($"Hit1Minus {I}"), "lv_Z21");
            Assert.That(Z(4, 5, 4, 0, R), Is.EqualTo($"Hit1Minus {I}"), "lv_Z22");
            Assert.That(Z(5, 0, 5, 5, Q), Is.EqualTo("Touch (Start,AtStart)"), "lv_Z24");
            Assert.That(Z(5, 0, 0, 0, Q), Is.EqualTo("Hit1Minus (Start,AtStart)"), "lv_Z25");
            Assert.That(Z(3, 0, 3, 5, new long[] { 5, 0, 3, 4, 0, 5 }), Is.EqualTo($"Hit1Plus {I}"), "lv_Z17z");
        }

        [Test]
        public void LockedReversals_MatchRocq()
        {
            Assert.That(Z(5, 4, -5, 4, U), Is.EqualTo($"Hit2 {I} {I}"), "lv_Z01_rev");
            Assert.That(Z(5, 4, 0, 4, U), Is.EqualTo($"Hit1Minus {I}"), "lv_Z02_rev");
            Assert.That(Z(0, 10, 0, 5, new long[] { 0, -5, 5, 0, 0, 5 }), Is.EqualTo("Hit1Minus (End,AtEnd)"), "lv_Z10_arcrev");
            Assert.That(Z(-5, 4, 5, 4, new long[] { 0, 5, -5, 0, 5, 0 }), Is.EqualTo($"Hit1Minus {I}"), "lv_Z11_arcrev");
        }

        [Test]
        public void DegenerateInput_Declines()
        {
            Assert.That(Z(0, 1, 1, 1, new long[] { 0, 0, 1, 0, 2, 0 }), Is.EqualTo("Decline"), "lv_Z16a collinear");
            Assert.That(Z(1, 1, 1, 1, U), Is.EqualTo("Decline"), "lv_Z16b zero-length chord");
            Assert.That(Z(0, 1, 1, 1, new long[] { 0, 0, 0, 0, 1, 1 }), Is.EqualTo("Decline"), "lv_Z16c coincident");
            Assert.That(Z(0, 1, 1, 1, new long[] { 5, 0, -5, 0, 5, 0 }), Is.EqualTo("Decline"), "lv_Z16d full circle");
            Assert.That(D(double.NaN, 0, 1, 1, -5, 0, 0, 5, 5, 0), Is.EqualTo("Decline"), "non-finite");
        }

        [Test]
        public void RationalCoordinates_ThroughDoubleEntry()
        {
            // lv_T17q: the ℚ witness, exactly representable in binary64.
            Assert.That(D(1.5, 0, 1.5, 2.5, 2.5, 0, 1.5, 2, 0, 2.5), Is.EqualTo($"Hit1Plus {I}"));
        }

        [Test]
        public void TangencyBand_IsDecidedExactly()
        {
            // The double kernel refused all three (AmbiguousTangency); one
            // ulp-scale nudge of the chord y = 5 separates Touch / Empty / Hit2.
            double up = 5 + Math.Pow(2, -50), dn = 5 - Math.Pow(2, -50);
            Assert.That(D(-5, 5, 5, 5, -5, 0, 0, 5, 5, 0), Is.EqualTo($"Touch {I}"));
            Assert.That(D(-5, up, 5, up, -5, 0, 0, 5, 5, 0), Is.EqualTo("Empty"));
            Assert.That(D(-5, dn, 5, dn, -5, 0, 0, 5, 5, 0), Is.EqualTo($"Hit2 {I} {I}"));
        }

        [Test]
        public void LargeCircumradius_IsDecidedExactly()
        {
            // Sagitta 1e-6 over a 2e6 span (r ≈ 5e17): the double kernel's
            // conditioning guard refused (IllConditioned).
            Assert.That(D(1e6, -1, 1e6, 1, 0, 0, 1e6, 1e-6, 2e6, 0), Is.EqualTo($"Hit1Plus {I}"));
            Assert.That(D(1e6, 1, 1e6, 2, 0, 0, 1e6, 1e-6, 2e6, 0), Is.EqualTo("Empty"));
        }

        [Test]
        public void PowerOfTwoScaleAndDyadicShift_LeaveVerdictUnchanged()
        {
            var rnd = new Random(20261219);
            for (int n = 0; n < 20000; n++)
            {
                var v = new long[10];
                for (int i = 0; i < 10; i++) v[i] = rnd.Next(-8, 9);
                var r0 = K.Classify(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9]).ToString();
                double s = Math.Pow(2, rnd.Next(-2, 40));
                double tx = rnd.Next(-1000, 1000) * 0.25, ty = rnd.Next(-1000, 1000) * 0.25;
                var r1 = K.Classify(
                    new Coordinate(v[0] * s + tx, v[1] * s + ty), new Coordinate(v[2] * s + tx, v[3] * s + ty),
                    new Coordinate(v[4] * s + tx, v[5] * s + ty), new Coordinate(v[6] * s + tx, v[7] * s + ty),
                    new Coordinate(v[8] * s + tx, v[9] * s + ty)).ToString();
                Assert.That(r1, Is.EqualTo(r0), string.Join(",", v));
            }
        }
    }
}
