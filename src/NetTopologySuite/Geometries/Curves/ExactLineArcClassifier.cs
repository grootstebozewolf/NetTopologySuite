// SPDX-License-Identifier: BSD-3-Clause
//
// AI assistance disclosure:
//   AI-drafted, human-reviewed and curated. Per the same convention used for the
//   companion JTS prototype at grootstebozewolf/jts#1, AI-generated portions are
//   dedicated to CC0-1.0; human curation falls under the NTS BSD-3-Clause grant.
//
// Exact chord × three-point-arc classifier. A line-for-line port of
// NetTopologySuite.Proofs theories/CircularCookLineArcZ.v (claimId
// 0007-line-arc-z; classify_signs / z_signs / I_line_arc_z), so the decision
// this file makes is the one the Rocq corpus locks with vm_compute witnesses.
//
// Every decision is a sign test on a polynomial in the coordinates: the
// circumcircle discriminant, f(0), f(1), the foot-parameter bounds, the arc
// side of chord A–C, and U² vs Δ·κ² for the side of the chord at an irrational
// root. No square root, no atan2, no tolerance. Doubles enter exactly: every
// finite double is m·2^e, so the ten coordinates are rescaled by a common power
// of two into BigIntegers (a positive scale leaves every sign unchanged — each
// tested quantity is a homogeneous polynomial in the coordinates).

using System.Numerics;

namespace NetTopologySuite.Geometries.Curves
{
    /// <summary>
    /// Exact classification of a chord P→P1 against the circular arc through
    /// A, M, C (ISO/IEC 13249-3 §7.3.1 Desc 8a). Port of the Rocq classifier
    /// <c>I_line_arc_z</c> (NetTopologySuite.Proofs, claimId 0007-line-arc-z).
    /// </summary>
    internal static class ExactLineArcClassifier
    {
        /// <summary>Outcome shape, mirroring <c>ILAResult</c>.</summary>
        public enum Kind
        {
            /// <summary>Both radical roots lie on the chord and on the arc (<c>ILAHit2</c>).</summary>
            Hit2,
            /// <summary>Only the larger-parameter root survives (<c>ILAHit1 RootPlus</c>).</summary>
            Hit1Plus,
            /// <summary>Only the smaller-parameter root survives (<c>ILAHit1 RootMinus</c>).</summary>
            Hit1Minus,
            /// <summary>Tangent kiss on both chord and arc (<c>ILATouch</c>).</summary>
            Touch,
            /// <summary>No common point (<c>ILAEmpty</c>).</summary>
            Empty,
            /// <summary>Degenerate input: collinear/coincident controls or a zero-length chord (<c>ILADecline</c>).</summary>
            Decline,
        }

        /// <summary>Where a root sits on the chord (<c>ChordEndTag</c>).</summary>
        public enum ChordEnd { Interior, Start, End }

        /// <summary>Where a root sits on the arc (<c>ArcEndTag</c>).</summary>
        public enum ArcEnd { Interior, AtStart, AtEnd }

        /// <summary>Endpoint tag of one root (<c>RootTag</c>).</summary>
        public readonly struct RootTag
        {
            public readonly ChordEnd Chord;
            public readonly ArcEnd Arc;

            public RootTag(ChordEnd chord, ArcEnd arc)
            {
                Chord = chord;
                Arc = arc;
            }

            public override string ToString() => $"({Chord},{Arc})";
        }

        /// <summary>
        /// Classifier result plus the exact quadratic f(t) = a t² + b t + c
        /// (all scaled by the same positive factor), from which callers derive
        /// root parameters. Plus is the larger root, minus the smaller (a &gt; 0).
        /// </summary>
        public readonly struct Result
        {
            public readonly Kind Kind;
            /// <summary>Tag of the plus root (Hit2, Hit1Plus) or of the kiss (Touch).</summary>
            public readonly RootTag PlusTag;
            /// <summary>Tag of the minus root (Hit2, Hit1Minus).</summary>
            public readonly RootTag MinusTag;
            public readonly BigInteger A, B, C, Disc;
            /// <summary>True when the signs came from the certified double filter.</summary>
            public readonly bool Filtered;
            /// <summary>Filtered-path f(t) coefficients and discriminant (double).</summary>
            public readonly double FA, FB, FC, FDisc;

            public Result(Kind kind, RootTag plus, RootTag minus,
                BigInteger a, BigInteger b, BigInteger c, BigInteger disc)
            {
                Kind = kind;
                PlusTag = plus;
                MinusTag = minus;
                A = a;
                B = b;
                C = c;
                Disc = disc;
                Filtered = false;
                FA = FB = FC = FDisc = 0;
            }

            public Result(Kind kind, RootTag plus, RootTag minus,
                double a, double b, double c, double disc)
            {
                Kind = kind;
                PlusTag = plus;
                MinusTag = minus;
                A = B = C = Disc = BigInteger.Zero;
                Filtered = true;
                FA = a;
                FB = b;
                FC = c;
                FDisc = disc;
            }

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

        // -------------------------------------------------------------------
        // Integer entry point: I_line_arc_z.
        // -------------------------------------------------------------------

        /// <summary><c>I_line_arc_z P P1 A M C</c> over integers.</summary>
        public static Result Classify(
            BigInteger px, BigInteger py, BigInteger p1x, BigInteger p1y,
            BigInteger ax, BigInteger ay, BigInteger mx, BigInteger my,
            BigInteger cx, BigInteger cy)
        {
            var d = ArcD(ax, ay, mx, my, cx, cy);
            if (d.IsZero || (p1x == px && p1y == py))
                return new Result(Kind.Decline, default, default,
                    BigInteger.Zero, BigInteger.Zero, BigInteger.Zero, BigInteger.Zero);
            return ClassifySigns(px, py, p1x, p1y, ax, ay, mx, my, cx, cy, d);
        }

        /// <summary>
        /// <c>I_line_arc_z</c> on double coordinates, decided exactly: the ten
        /// finite doubles are rescaled by one power of two into integers.
        /// Non-finite input returns <see cref="Kind.Decline"/>.
        /// </summary>
        public static Result Classify(Coordinate p, Coordinate p1,
            Coordinate a, Coordinate m, Coordinate c)
        {
            if (TryFiltered(p.X, p.Y, p1.X, p1.Y, a.X, a.Y, m.X, m.Y, c.X, c.Y, out var filtered))
                return filtered;
            var v = new[] { p.X, p.Y, p1.X, p1.Y, a.X, a.Y, m.X, m.Y, c.X, c.Y };
            var z = ToCommonScaleIntegers(v);
            if (z == null)
                return new Result(Kind.Decline, default, default,
                    BigInteger.Zero, BigInteger.Zero, BigInteger.Zero, BigInteger.Zero);
            return Classify(z[0], z[1], z[2], z[3], z[4], z[5], z[6], z[7], z[8], z[9]);
        }

        // -------------------------------------------------------------------
        // z_signs + classify_signs, fused.
        // -------------------------------------------------------------------

        private static Result ClassifySigns(
            BigInteger px, BigInteger py, BigInteger p1x, BigInteger p1y,
            BigInteger ax, BigInteger ay, BigInteger mx, BigInteger my,
            BigInteger cx, BigInteger cy, BigInteger d)
        {
            // z_signs: every point X replaced by D·(X − O); the centre is never formed.
            var dx = p1x - px;
            var dy = p1y - py;
            var na = ax * ax + ay * ay;
            var nm = mx * mx + my * my;
            var nc = cx * cx + cy * cy;
            var nx = na * (my - cy) + nm * (cy - ay) + nc * (ay - my);   // D·ox
            var ny = na * (cx - mx) + nm * (ax - cx) + nc * (mx - ax);   // D·oy
            var pxs = d * px - nx;
            var pys = d * py - ny;
            var axs = d * ax - nx;
            var ays = d * ay - ny;
            var dxs = d * dx;
            var dys = d * dy;
            var qa = dxs * dxs + dys * dys;
            var qb = 2 * (pxs * dxs + pys * dys);
            var qc = pxs * pxs + pys * pys - (axs * axs + ays * ays);
            var disc = qb * qb - 4 * qa * qc;
            var kap = (cx - ax) * dy - dx * (cy - ay);
            var u = 2 * qa * Cross(ax, ay, cx, cy, px, py) - qb * kap;

            int sgDisc = disc.Sign;
            int sgF0 = qc.Sign;
            int sgF1 = (qa + qb + qc).Sign;
            int sgB = qb.Sign;
            int sgB2a = (qb + 2 * qa).Sign;
            int sgM = Cross(ax, ay, cx, cy, mx, my).Sign;
            int sgU = u.Sign;
            int sgKappa = kap.Sign;
            int sgU2VsDiscKappa2 = (u * u).CompareTo(disc * kap * kap);
            int sgASide = Cross(px, py, p1x, p1y, ax, ay).Sign;
            int sgTAMinusS = (2 * ((axs - pxs) * dxs + (ays - pys) * dys) + qb).Sign;

            var dec = Decide(sgDisc, sgF0, sgF1, sgB, sgB2a, sgM, sgU, sgKappa, sgU2VsDiscKappa2,
                sgASide, sgTAMinusS);
            return new Result(dec.Kind, dec.Plus, dec.Minus, qa, qb, qc, disc);
        }

        /// <summary><c>classify_signs</c>: the decision tree over the eleven exact signs.</summary>
        private static Decision Decide(int sgDisc, int sgF0, int sgF1, int sgB, int sgB2a, int sgM,
            int sgU, int sgKappa, int sgU2VsDiscKappa2, int sgASide, int sgTAMinusS)
        {
            bool sGe0 = sgB <= 0;
            bool sLe1 = sgB2a >= 0;

            int SgnSig(int cv) => CompSignLinRad(sgU, cv, sgU2VsDiscKappa2);

            ArcEnd ArcTag(int sg, int rootSign)
            {
                if (sg != 0)
                    return ArcEnd.Interior;
                return sgASide == 0 && sgTAMinusS == rootSign ? ArcEnd.AtStart : ArcEnd.AtEnd;
            }

            if (sgDisc < 0)
                return new Decision(Kind.Empty, default, default);

            if (sgDisc == 0)
            {
                int sgF = sgU;
                if (sGe0 && sLe1 && OnSpan(sgF, sgM))
                {
                    var ct = sgB == 0 ? ChordEnd.Start
                        : sgB2a == 0 ? ChordEnd.End : ChordEnd.Interior;
                    return new Decision(Kind.Touch, new RootTag(ct, ArcTag(sgF, 0)), default);
                }
                return new Decision(Kind.Empty, default, default);
            }

            int cP = sgF0, cQ = sgF1;
            bool plusIn01 = (cP <= 0 || sGe0) && (cQ >= 0 && sLe1);
            bool minusIn01 = (cP >= 0 && sGe0) && (cQ <= 0 || sLe1);
            int sgPlus = SgnSig(sgKappa);
            int sgMinus = SgnSig(-sgKappa);
            bool keepPlus = plusIn01 && OnSpan(sgPlus, sgM);
            bool keepMinus = minusIn01 && OnSpan(sgMinus, sgM);
            var ctPlus = cP == 0 && sgB > 0 ? ChordEnd.Start
                : cQ == 0 && sgB2a > 0 ? ChordEnd.End : ChordEnd.Interior;
            var ctMinus = cP == 0 && sgB < 0 ? ChordEnd.Start
                : cQ == 0 && sgB2a < 0 ? ChordEnd.End : ChordEnd.Interior;
            var tagPlus = new RootTag(ctPlus, ArcTag(sgPlus, 1));
            var tagMinus = new RootTag(ctMinus, ArcTag(sgMinus, -1));

            if (keepPlus && keepMinus) return new Decision(Kind.Hit2, tagPlus, tagMinus);
            if (keepPlus) return new Decision(Kind.Hit1Plus, tagPlus, default);
            if (keepMinus) return new Decision(Kind.Hit1Minus, default, tagMinus);
            return new Decision(Kind.Empty, default, default);
        }

        private readonly struct Decision
        {
            public readonly Kind Kind;
            public readonly RootTag Plus, Minus;

            public Decision(Kind kind, RootTag plus, RootTag minus)
            {
                Kind = kind;
                Plus = plus;
                Minus = minus;
            }
        }

        /// <summary>Sign of u + v·√R from sign u, sign v and compare(u², R·v²) — <c>comp_sign_lin_rad</c>.</summary>
        private static int CompSignLinRad(int cu, int cv, int cuu)
        {
            if (cu == 0) return cv;
            if (cv == 0) return cu;
            if (cu > 0 && cv > 0) return 1;
            if (cu < 0 && cv < 0) return -1;
            if (cuu == 0) return 0;
            return cuu > 0 ? cu : -cu;
        }

        /// <summary>Same side of chord A–C as M, or on A/C — <c>on_span_b</c>.</summary>
        private static bool OnSpan(int sgX, int sgM) => sgX == 0 || sgX == sgM;

        /// <summary><c>zcross A C X</c>.</summary>
        private static BigInteger Cross(BigInteger ax, BigInteger ay,
            BigInteger cx, BigInteger cy, BigInteger x, BigInteger y)
            => (cx - ax) * (y - ay) - (x - ax) * (cy - ay);

        /// <summary><c>zarc_D A M C</c>.</summary>
        private static BigInteger ArcD(BigInteger ax, BigInteger ay,
            BigInteger mx, BigInteger my, BigInteger cx, BigInteger cy)
            => 2 * (ax * (my - cy) + mx * (cy - ay) + cx * (ay - my));


        // -------------------------------------------------------------------
        // Certified double filter (the laser's fast lane).
        // -------------------------------------------------------------------
        //
        // The eleven sign polynomials of z_signs are homogeneous in the
        // coordinates, so their signs on the raw doubles equal their signs on
        // the scaled integers. Each quantity is carried as (value, bound) with
        // |exact − value| ≤ bound under the standard model fl(x∘y) = (x∘y)(1+δ),
        // |δ| ≤ 2^-53, the bound itself inflated for its own rounding and an
        // absolute term for underflow. A sign is used only when |value| > bound;
        // any uncertified sign (an exact zero, cancellation, overflow) returns
        // false and the caller takes the BigInteger path. Decisions therefore
        // stay exactly those of I_line_arc_z.

        private const double FilterU = 1.1102230246251565e-16;   // 2^-53
        private const double FilterSlack = 1.0000000000000009;   // 1 + 4·2^-53
        private const double FilterEta = 1e-300;                 // underflow allowance

        private readonly struct Fe
        {
            public readonly double V, E;
            public Fe(double v, double e) { V = v; E = e; }
            public static Fe Exact(double v) => new Fe(v, 0);
            public static Fe operator +(Fe x, Fe y)
            {
                double v = x.V + y.V;
                return new Fe(v, ((x.E + y.E) + FilterU * System.Math.Abs(v)) * FilterSlack + FilterEta);
            }
            public static Fe operator -(Fe x, Fe y)
            {
                double v = x.V - y.V;
                return new Fe(v, ((x.E + y.E) + FilterU * System.Math.Abs(v)) * FilterSlack + FilterEta);
            }
            public static Fe operator *(Fe x, Fe y)
            {
                double v = x.V * y.V;
                double e = System.Math.Abs(x.V) * y.E + System.Math.Abs(y.V) * x.E + x.E * y.E
                           + FilterU * System.Math.Abs(v);
                return new Fe(v, e * FilterSlack + FilterEta);
            }
            public static Fe operator *(double k, Fe x)
            {
                // k is a small power of two (2 or 4): exact scaling.
                return new Fe(k * x.V, k * x.E);
            }
            /// <summary>Certified sign, or 2 when the sign cannot be certified.</summary>
            public int Sign()
            {
                if (double.IsNaN(V) || double.IsInfinity(V) || double.IsInfinity(E) || double.IsNaN(E))
                    return 2;
                if (V > E) return 1;
                if (-V > E) return -1;
                return 2;
            }
        }

        private static bool TryFiltered(double pxd, double pyd, double p1xd, double p1yd,
            double axd, double ayd, double mxd, double myd, double cxd, double cyd, out Result result)
        {
            result = default;
            if (pxd == p1xd && pyd == p1yd)
                return false;                                  // zero-length chord: exact path declines
            Fe px = Fe.Exact(pxd), py = Fe.Exact(pyd), p1x = Fe.Exact(p1xd), p1y = Fe.Exact(p1yd);
            Fe ax = Fe.Exact(axd), ay = Fe.Exact(ayd), mx = Fe.Exact(mxd), my = Fe.Exact(myd);
            Fe cx = Fe.Exact(cxd), cy = Fe.Exact(cyd);

            var d = 2 * (ax * (my - cy) + mx * (cy - ay) + cx * (ay - my));
            if (d.Sign() == 2)
                return false;                                  // possibly collinear: exact path
            var dx = p1x - px;
            var dy = p1y - py;
            var na = ax * ax + ay * ay;
            var nm = mx * mx + my * my;
            var nc = cx * cx + cy * cy;
            var nx = na * (my - cy) + nm * (cy - ay) + nc * (ay - my);
            var ny = na * (cx - mx) + nm * (ax - cx) + nc * (mx - ax);
            var pxs = d * px - nx;
            var pys = d * py - ny;
            var axs = d * ax - nx;
            var ays = d * ay - ny;
            var dxs = d * dx;
            var dys = d * dy;
            var qa = dxs * dxs + dys * dys;
            var qb = 2 * (pxs * dxs + pys * dys);
            var qc = pxs * pxs + pys * pys - (axs * axs + ays * ays);
            var disc = qb * qb - 4 * (qa * qc);
            var kap = (cx - ax) * dy - dx * (cy - ay);
            var crossAcp = (cx - ax) * (py - ay) - (px - ax) * (cy - ay);
            var u = 2 * (qa * crossAcp) - qb * kap;

            int sgDisc = disc.Sign();
            int sgB = qb.Sign();
            int sgB2a = (qb + 2 * qa).Sign();
            int sgM = ((cx - ax) * (my - ay) - (mx - ax) * (cy - ay)).Sign();
            int sgKappa = kap.Sign();

            // Structural zeros at joints, from bitwise-equal input vertices:
            //   P ∈ {A, C}  ⇒ f(0) = 0, U = −b·κ (σ(P) = 0), U² = Δκ²;
            //   P1 ∈ {A, C} ⇒ f(1) = 0, U² = Δκ² (a root lies on chord A–C);
            //   A = P ⇒ A-side 0 and t_A − s ∝ b;  A = P1 ⇒ A-side 0 and t_A − s ∝ b + 2a.
            bool pIsA = pxd == axd && pyd == ayd, pIsC = pxd == cxd && pyd == cyd;
            bool p1IsA = p1xd == axd && p1yd == ayd, p1IsC = p1xd == cxd && p1yd == cyd;
            bool pOnEnds = pIsA || pIsC, p1OnEnds = p1IsA || p1IsC;
            if (pOnEnds && p1OnEnds)
                return false;                                  // chord = the arc's own chord: exact path
            int sgF0 = pOnEnds ? 0 : qc.Sign();
            int sgF1 = p1OnEnds ? 0 : (qa + qb + qc).Sign();
            int sgU = pOnEnds ? -(sgB * sgKappa) : u.Sign();
            int sgU2 = pOnEnds || p1OnEnds ? 0 : (u * u - disc * (kap * kap)).Sign();
            int sgASide = pIsA || p1IsA ? 0 : ((p1x - px) * (ay - py) - (ax - px) * (p1y - py)).Sign();
            int sgTA = pIsA ? sgB
                : p1IsA ? sgB2a
                : (2 * ((axs - pxs) * dxs + (ays - pys) * dys) + qb).Sign();
            if (sgDisc == 2 || sgF0 == 2 || sgF1 == 2 || sgB == 2 || sgB2a == 2 || sgM == 2
                || sgU == 2 || sgKappa == 2 || sgU2 == 2 || sgASide == 2 || sgTA == 2)
                return false;

            var dec = Decide(sgDisc, sgF0, sgF1, sgB, sgB2a, sgM, sgU, sgKappa, sgU2, sgASide, sgTA);
            // Root coordinates come from the double coefficients; require them
            // accurate enough that the contact point is (relative 2^-30) right.
            const double Rel = 9.313225746154785e-10;           // 2^-30
            if (dec.Kind != Kind.Empty
                && (qa.E > Rel * System.Math.Abs(qa.V)
                    || disc.E > Rel * System.Math.Abs(disc.V) && dec.Kind != Kind.Touch
                    || qb.E > Rel * (System.Math.Abs(qb.V) + System.Math.Sqrt(System.Math.Abs(disc.V)))))
                return false;
            result = new Result(dec.Kind, dec.Plus, dec.Minus, qa.V, qb.V, qc.V, disc.V);
            return true;
        }

        // -------------------------------------------------------------------
        // Doubles → integers at one common power-of-two scale (exact).
        // -------------------------------------------------------------------

        /// <summary>
        /// Writes each finite double as m·2^e and returns the integers
        /// m·2^(e − E) for E the least exponent; <c>null</c> on NaN/∞.
        /// </summary>
        internal static BigInteger[] ToCommonScaleIntegers(double[] values)
            => ToCommonScaleIntegers(values, out _);

        /// <summary>
        /// As <see cref="ToCommonScaleIntegers(double[])"/>; <paramref name="exponent"/>
        /// receives E, so that value_i = result_i · 2^E.
        /// </summary>
        internal static BigInteger[] ToCommonScaleIntegers(double[] values, out int exponent)
        {
            exponent = 0;
            var mant = new long[values.Length];
            var exp = new int[values.Length];
            int minExp = int.MaxValue;
            for (int i = 0; i < values.Length; i++)
            {
                double v = values[i];
                if (double.IsNaN(v) || double.IsInfinity(v))
                    return null;
                Decompose(v, out mant[i], out exp[i]);
                if (mant[i] != 0 && exp[i] < minExp)
                    minExp = exp[i];
            }
            if (minExp == int.MaxValue)
                minExp = 0;
            exponent = minExp;
            var result = new BigInteger[values.Length];
            for (int i = 0; i < values.Length; i++)
                result[i] = mant[i] == 0
                    ? BigInteger.Zero
                    : new BigInteger(mant[i]) << (exp[i] - minExp);
            return result;
        }

        /// <summary>Exact v = mantissa · 2^exponent (mantissa signed, 0 for ±0).</summary>
        private static void Decompose(double v, out long mantissa, out int exponent)
        {
            long bits = System.BitConverter.DoubleToInt64Bits(v);
            bool negative = bits < 0;
            int rawExp = (int)((bits >> 52) & 0x7FF);
            long frac = bits & 0xFFFFFFFFFFFFFL;
            if (rawExp == 0)
            {
                if (frac == 0)
                {
                    mantissa = 0;
                    exponent = 0;
                    return;
                }
                exponent = -1074;          // subnormal
            }
            else
            {
                frac |= 1L << 52;
                exponent = rawExp - 1075;
            }
            mantissa = negative ? -frac : frac;
        }

        // -------------------------------------------------------------------
        // Root parameters (coordinates only; every decision above is exact).
        // -------------------------------------------------------------------

        /// <summary>
        /// Chord parameters (t_minus, t_plus) of the two radical roots of the
        /// exact quadratic, evaluated in double after a common power-of-two
        /// shift (so huge scaled integers do not overflow), with the
        /// cancellation-free form q = −(b + sign(b)√Δ)/2, roots q/a and c/q.
        /// </summary>
        public static void RootParameters(in Result r, out double tMinus, out double tPlus)
        {
            if (r.Filtered)
            {
                double sqf = System.Math.Sqrt(System.Math.Max(r.FDisc, 0));
                double qf = -0.5 * (r.FB + (r.FB >= 0 ? sqf : -sqf));
                double f1 = qf / r.FA;
                double f2 = qf != 0 ? r.FC / qf : f1;
                tMinus = System.Math.Min(f1, f2);
                tPlus = System.Math.Max(f1, f2);
                return;
            }
            int shift = System.Math.Max(System.Math.Max(BitLength(r.A), BitLength(r.B)),
                            System.Math.Max(BitLength(r.C), (BitLength(r.Disc) + 1) / 2)) - 900;
            if (shift < 0) shift = 0;
            double a = (double)(r.A >> shift);
            double b = (double)(r.B >> shift);
            double c = (double)(r.C >> shift);
            double disc = r.Disc.Sign <= 0 ? 0 : (double)(r.Disc >> (2 * shift));
            double sq = System.Math.Sqrt(disc);
            double q = -0.5 * (b + (b >= 0 ? sq : -sq));
            double t1 = q / a;
            double t2 = q != 0 ? c / q : t1;
            tMinus = System.Math.Min(t1, t2);
            tPlus = System.Math.Max(t1, t2);
        }

        /// <summary>Kiss parameter s = −b / (2a) of a tangency.</summary>
        public static double TouchParameter(in Result r)
        {
            if (r.Filtered)
                return -r.FB / (2 * r.FA);
            int shift = System.Math.Max(BitLength(r.A), BitLength(r.B)) - 900;
            if (shift < 0) shift = 0;
            return -(double)(r.B >> shift) / (2 * (double)(r.A >> shift));
        }

        private static int BitLength(BigInteger x)
        {
            if (x.IsZero) return 0;
            var abs = BigInteger.Abs(x);
            // byte count × 8 is an upper bound within 8 bits — enough for a shift.
            return abs.ToByteArray().Length * 8;
        }
    }
}
