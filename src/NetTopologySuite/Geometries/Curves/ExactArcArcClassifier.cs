// SPDX-License-Identifier: BSD-3-Clause
//
// AI assistance disclosure:
//   AI-drafted, human-reviewed and curated. Per the same convention used for the
//   companion JTS prototype at grootstebozewolf/jts#1, AI-generated portions are
//   dedicated to CC0-1.0; human curation falls under the NTS BSD-3-Clause grant.
//
// Exact three-point-arc × three-point-arc classifier. A line-for-line port of
// NetTopologySuite.Proofs theories/CircularCookArcArcZ.v (claimId
// 0007-arc-arc-z, I_arc_arc_z), the arc × arc sibling of I_line_arc_z.
//
// With D_i the doubled control determinant and N_i = D_i·O_i, every quantity
// is an integer once the twelve coordinates are rescaled by one power of two:
//   E = D1·N2 − D2·N1,  ρ_i = |D_i A_i − N_i|²·D_j²,  d̃ = |E|²,
//   w = d̃ − ρ1 − ρ2,    Q = 4ρ1ρ2 − w²  (Q < 0 Empty, Q = 0 tangent),
//   T·p± = P0 ± √Q·V,   T = 2 d̃ D1 D2,  P0 = 2 d̃ D2 N1 + (d̃ + ρ1 − ρ2)·E,
//   V = E⊥.  Arc membership is the side of chord A–C, decided as the sign of
//   u ± v√Q from u² vs Q v². No square root, no atan2, no tolerance.

using System.Numerics;

namespace NetTopologySuite.Geometries.Curves
{
    /// <summary>
    /// Exact classification of the arc through A1, M1, C1 against the arc
    /// through A2, M2, C2 (ISO/IEC 13249-3 §7.3.1 Desc 8a). Port of the Rocq
    /// classifier <c>I_arc_arc_z</c> (NetTopologySuite.Proofs, claimId
    /// 0007-arc-arc-z).
    /// </summary>
    internal static class ExactArcArcClassifier
    {
        /// <summary>Outcome shape, mirroring <c>IAAResult</c>.</summary>
        public enum Kind
        {
            /// <summary>Both radical points lie on both arcs.</summary>
            Hit2,
            /// <summary>Only the plus root (left of O1 → O2) survives.</summary>
            Hit1Plus,
            /// <summary>Only the minus root survives.</summary>
            Hit1Minus,
            /// <summary>Tangent circles, kiss point on both arcs.</summary>
            Touch,
            /// <summary>No common point.</summary>
            Empty,
            /// <summary>Same circle; see <see cref="CocircularContacts"/>.</summary>
            Cocircular,
            /// <summary>Collinear or coincident controls on either arc.</summary>
            Decline,
        }

        /// <summary>Endpoint tag of one radical point on each arc.</summary>
        public readonly struct PairTag
        {
            public readonly ExactLineArcClassifier.ArcEnd First;
            public readonly ExactLineArcClassifier.ArcEnd Second;

            public PairTag(ExactLineArcClassifier.ArcEnd first, ExactLineArcClassifier.ArcEnd second)
            {
                First = first;
                Second = second;
            }

            public override string ToString() => $"({First},{Second})";
        }

        /// <summary>Classifier result plus the scaled point data T·p = P0 ± √Q·V.</summary>
        public sealed class Result
        {
            public Kind Kind;
            public PairTag PlusTag;
            public PairTag MinusTag;
            public BigInteger T, P0x, P0y, Vx, Vy, Q;
            /// <summary>The twelve input coordinates at the common integer scale.</summary>
            internal BigInteger[] Z;
            /// <summary>Input coordinate = integer coordinate · 2^Exponent.</summary>
            internal int Exponent;

            public override string ToString()
            {
                switch (Kind)
                {
                    case Kind.Hit2: return $"Hit2 {PlusTag} {MinusTag}";
                    case Kind.Hit1Plus: return $"Hit1Plus {PlusTag}";
                    case Kind.Hit1Minus: return $"Hit1Minus {MinusTag}";
                    case Kind.Touch: return $"Touch {PlusTag}";
                    default: return Kind.ToString();
                }
            }
        }

        /// <summary><c>I_arc_arc_z</c> on integers (a1x a1y m1x m1y c1x c1y a2x … c2y).</summary>
        public static Result Classify(BigInteger[] z)
        {
            var r = new Result { Z = z };
            BigInteger a1x = z[0], a1y = z[1], m1x = z[2], m1y = z[3], c1x = z[4], c1y = z[5];
            BigInteger a2x = z[6], a2y = z[7], m2x = z[8], m2y = z[9], c2x = z[10], c2y = z[11];
            var d1 = ArcD(a1x, a1y, m1x, m1y, c1x, c1y);
            var d2 = ArcD(a2x, a2y, m2x, m2y, c2x, c2y);
            if (d1.IsZero || d2.IsZero) { r.Kind = Kind.Decline; return r; }
            ArcN(a1x, a1y, m1x, m1y, c1x, c1y, out var n1x, out var n1y);
            ArcN(a2x, a2y, m2x, m2y, c2x, c2y, out var n2x, out var n2y);
            var ex = d1 * n2x - d2 * n1x;
            var ey = d1 * n2y - d2 * n1y;
            var k1x = d1 * a1x - n1x; var k1y = d1 * a1y - n1y;
            var k2x = d2 * a2x - n2x; var k2y = d2 * a2y - n2y;
            var rho1 = (k1x * k1x + k1y * k1y) * (d2 * d2);
            var rho2 = (k2x * k2x + k2y * k2y) * (d1 * d1);
            var dt = ex * ex + ey * ey;
            if (dt.IsZero)
            {
                r.Kind = rho1 == rho2 ? Kind.Cocircular : Kind.Empty;
                return r;
            }
            var w = dt - rho1 - rho2;
            var q = 4 * rho1 * rho2 - w * w;
            if (q.Sign < 0) { r.Kind = Kind.Empty; return r; }

            r.Q = q;
            r.T = 2 * dt * d1 * d2;
            r.P0x = 2 * dt * d2 * n1x + (dt + rho1 - rho2) * ex;
            r.P0y = 2 * dt * d2 * n1y + (dt + rho1 - rho2) * ey;
            r.Vx = -ey;
            r.Vy = ex;
            int sM1 = Cross(a1x, a1y, c1x, c1y, m1x, m1y).Sign;
            int sM2 = Cross(a2x, a2y, c2x, c2y, m2x, m2y).Sign;

            int Side1(int s) => SideAt(a1x, a1y, c1x, c1y, s, r);
            int Side2(int s) => SideAt(a2x, a2y, c2x, c2y, s, r);
            bool Keep(int s) => OnSpan(Side1(s), sM1) && OnSpan(Side2(s), sM2);
            PairTag Tag(int s) => new PairTag(
                EndTag(a1x, a1y, c1x, c1y, Side1(s), s, r),
                EndTag(a2x, a2y, c2x, c2y, Side2(s), s, r));

            if (q.IsZero)
            {
                if (Keep(1)) { r.Kind = Kind.Touch; r.PlusTag = Tag(1); }
                else r.Kind = Kind.Empty;
                return r;
            }
            bool kp = Keep(1), km = Keep(-1);
            if (kp && km) { r.Kind = Kind.Hit2; r.PlusTag = Tag(1); r.MinusTag = Tag(-1); }
            else if (kp) { r.Kind = Kind.Hit1Plus; r.PlusTag = Tag(1); }
            else if (km) { r.Kind = Kind.Hit1Minus; r.MinusTag = Tag(-1); }
            else r.Kind = Kind.Empty;
            return r;
        }

        /// <summary>
        /// <c>I_arc_arc_z</c> on double coordinates, decided exactly; non-finite
        /// input returns <see cref="Kind.Decline"/>.
        /// </summary>
        public static Result Classify(Coordinate a1, Coordinate m1, Coordinate c1,
            Coordinate a2, Coordinate m2, Coordinate c2)
        {
            var z = ExactLineArcClassifier.ToCommonScaleIntegers(new[]
            {
                a1.X, a1.Y, m1.X, m1.Y, c1.X, c1.Y,
                a2.X, a2.Y, m2.X, m2.Y, c2.X, c2.Y,
            }, out int exponent);
            if (z == null)
                return new Result { Kind = Kind.Decline };
            var r = Classify(z);
            r.Exponent = exponent;
            return r;
        }

        // -------------------------------------------------------------------
        // Same-circle arcs (Kind.Cocircular): exact overlap and touch points.
        // -------------------------------------------------------------------

        /// <summary>
        /// For two arcs of one circle: whether they share a positive-length
        /// piece, and otherwise which of the four endpoints lie on the other
        /// arc (returned as indices 0 = A1, 1 = C1, 2 = A2, 3 = C2). Positive
        /// overlap holds iff some control point of one arc is strictly inside
        /// the other; an endpoint is on the other arc iff it is on the same
        /// side of that arc's chord as its mid control, or is one of its ends.
        /// </summary>
        public static bool CocircularContacts(Result r, System.Collections.Generic.List<int> endpointHits)
        {
            var z = r.Z;
            for (int arc = 0; arc < 2; arc++)
            {
                int o = arc == 0 ? 0 : 6;        // this arc
                int p = arc == 0 ? 6 : 0;        // the other arc's controls
                int sM = Cross(z[o], z[o + 1], z[o + 4], z[o + 5], z[o + 2], z[o + 3]).Sign;
                for (int k = 0; k < 6; k += 2)
                {
                    int s = Cross(z[o], z[o + 1], z[o + 4], z[o + 5], z[p + k], z[p + k + 1]).Sign;
                    if (s != 0 && s == sM)
                        return true;
                }
            }
            int[] ends = { 0, 4, 6, 10 };
            for (int i = 0; i < 4; i++)
            {
                int e = ends[i];
                int o = e < 6 ? 6 : 0;           // the other arc
                int sM = Cross(z[o], z[o + 1], z[o + 4], z[o + 5], z[o + 2], z[o + 3]).Sign;
                int s = Cross(z[o], z[o + 1], z[o + 4], z[o + 5], z[e], z[e + 1]).Sign;
                if (s == 0 || s == sM)
                    endpointHits.Add(i);
            }
            return false;
        }

        // -------------------------------------------------------------------
        // Radical-point coordinates (the decision above is exact).
        // -------------------------------------------------------------------

        /// <summary>
        /// The radical point (P0 + sign·√Q·V) / T in double, evaluated in a
        /// log-scaled frame so that the large scaled integers do not overflow.
        /// </summary>
        public static Coordinate Point(Result r, int sign)
        {
            ToLog(r.T, out double mt, out int et);
            double sq = 0; int esq = 0;
            if (!r.Q.IsZero)
            {
                ToLog(r.Q, out double mq, out int eq);
                if ((eq & 1) != 0) { mq *= 2; eq--; }
                sq = System.Math.Sqrt(mq);
                esq = eq / 2;
            }
            double Coord(BigInteger p0, BigInteger v)
            {
                ToLog(p0, out double mp, out int ep);
                double term = mp / mt * System.Math.Pow(2, ep - et + r.Exponent);
                if (sq != 0 && !v.IsZero)
                {
                    ToLog(v, out double mv, out int ev);
                    term += sign * sq * mv / mt * System.Math.Pow(2, esq + ev - et + r.Exponent);
                }
                return term;
            }
            // Undo the common power-of-two scale of the integer frame.
            return new Coordinate(Coord(r.P0x, r.Vx), Coord(r.P0y, r.Vy));
        }

        private static void ToLog(BigInteger x, out double mantissa, out int exponent)
        {
            if (x.IsZero) { mantissa = 0; exponent = 0; return; }
            int bits = BitLength(x);
            exponent = bits > 60 ? bits - 60 : 0;
            mantissa = (double)(x >> exponent);
        }

        private static int BitLength(BigInteger x)
        {
            var abs = BigInteger.Abs(x);
            int n = (abs.ToByteArray().Length - 1) * 8;
            var top = abs >> n;
            while (!top.IsZero) { n++; top >>= 1; }
            return n;
        }

        // -------------------------------------------------------------------
        // Sign machinery, as in CircularCookArcArcZ.v.
        // -------------------------------------------------------------------

        private static int SideAt(BigInteger ax, BigInteger ay, BigInteger cx, BigInteger cy, int s, Result r)
        {
            var ex = cx - ax; var ey = cy - ay;
            var u = ex * (r.P0y - r.T * ay) - (r.P0x - r.T * ax) * ey;
            var v = ex * r.Vy - r.Vx * ey;
            return r.T.Sign * SgnLinRad(s, u, v, r.Q);
        }

        private static ExactLineArcClassifier.ArcEnd EndTag(BigInteger ax, BigInteger ay,
            BigInteger cx, BigInteger cy, int side, int s, Result r)
        {
            if (side != 0)
                return ExactLineArcClassifier.ArcEnd.Interior;
            var ex = cx - ax; var ey = cy - ay;
            var u = ex * (r.P0x - r.T * ax) + ey * (r.P0y - r.T * ay);
            var v = ex * r.Vx + ey * r.Vy;
            return r.T.Sign * SgnLinRad(s, u, v, r.Q) == 0
                ? ExactLineArcClassifier.ArcEnd.AtStart
                : ExactLineArcClassifier.ArcEnd.AtEnd;
        }

        /// <summary>Sign of u + s·v·√Q; at Q = 0 the radical term vanishes.</summary>
        private static int SgnLinRad(int s, BigInteger u, BigInteger v, BigInteger q)
        {
            int cu = u.Sign;
            if (q.IsZero) return cu;
            int cv = s * v.Sign;
            if (cu == 0) return cv;
            if (cv == 0) return cu;
            if (cu > 0 && cv > 0) return 1;
            if (cu < 0 && cv < 0) return -1;
            int cuu = (u * u).CompareTo(q * v * v);
            if (cuu == 0) return 0;
            return cuu > 0 ? cu : -cu;
        }

        private static bool OnSpan(int sgX, int sgM) => sgX == 0 || sgX == sgM;

        private static BigInteger Cross(BigInteger ax, BigInteger ay,
            BigInteger cx, BigInteger cy, BigInteger x, BigInteger y)
            => (cx - ax) * (y - ay) - (x - ax) * (cy - ay);

        private static BigInteger ArcD(BigInteger ax, BigInteger ay,
            BigInteger mx, BigInteger my, BigInteger cx, BigInteger cy)
            => 2 * (ax * (my - cy) + mx * (cy - ay) + cx * (ay - my));

        private static void ArcN(BigInteger ax, BigInteger ay, BigInteger mx, BigInteger my,
            BigInteger cx, BigInteger cy, out BigInteger nx, out BigInteger ny)
        {
            var na = ax * ax + ay * ay;
            var nm = mx * mx + my * my;
            var nc = cx * cx + cy * cy;
            nx = na * (my - cy) + nm * (cy - ay) + nc * (ay - my);
            ny = na * (cx - mx) + nm * (ax - cx) + nc * (mx - ax);
        }
    }
}
