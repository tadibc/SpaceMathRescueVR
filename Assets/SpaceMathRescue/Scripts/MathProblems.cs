using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>Speed tier for the asteroids, derived from the grade (1-2, 3-4, 5-6).</summary>
    public enum Band { Cadet = 0, Pilot = 1, Commander = 2 }

    public enum Op { Add, Subtract, Multiply, Divide, FractionOf, Percent, Convert, Round, Equation }

    /// <summary>How an answer value is shown. Values are whole numbers in the given unit.</summary>
    public enum Fmt
    {
        Int,         // 42
        Tenths,      // 42 -> 4,2
        Hundredths,  // 425 -> 4,25
        Frac,        // value / den, simplified: 6 (den 8) -> 3/4
        Percent,     // 25 -> 25 %
        Euro,        // 5 -> 5 €
        Cents        // 450 -> 4,50 €
    }

    public struct NumStyle
    {
        public Fmt fmt;
        public int den;
        public NumStyle(Fmt f, int d = 1) { fmt = f; den = d < 1 ? 1 : d; }
        public static NumStyle Int { get { return new NumStyle(Fmt.Int); } }
    }

    /// <summary>One question for the asteroid storm.</summary>
    public class MathQuestion
    {
        public int a, b, answer;
        public Op op;
        public bool missing;
        public bool allowNegative;
        public NumStyle style = NumStyle.Int;
        public string text;    // what the child sees:   "7 + 5 = ?"
        public string solved;  // shown after success:  "7 + 5 = 12"
        public string hint;    // a strategy, shown after two misses
        public string spoken;  // what Nova reads aloud
        public List<int> mistakes = new List<int>();   // typical wrong answers (same unit as answer)
    }

    /// <summary>"Make the number" round for the crystal fuel lab.</summary>
    public class CrystalRound
    {
        public int target;
        public NumStyle style = NumStyle.Int;
        public List<int> crystals = new List<int>();
    }

    /// <summary>Space-pup rescue: pups in pods (adding groups, equal groups, fair sharing, a fraction or percent of the pups).</summary>
    public class RescueRound
    {
        public Op op;
        public int[] groupSizes;
        public int parts;           // FractionOf: how many pods the question is about
        public int answer;
        public string question, story, solved, hint, spoken;
        public int Total { get { int t = 0; foreach (int g in groupSizes) t += g; return t; } }
        public int Each { get { return groupSizes != null && groupSizes.Length > 0 ? groupSizes[0] : 0; } }
        public bool Deals { get { return op == Op.Divide || op == Op.FractionOf; } }
    }

    /// <summary>
    /// All the maths, by Finnish school grade (1.-6. luokka), following the national core curriculum
    /// (Perusopetuksen opetussuunnitelman perusteet 2014), split by school year the way municipal curricula do:
    ///  1: + and - within 10, then 20, number bonds, tens up to 100, euros
    ///  2: + and - within 100 with carrying, tables 1-5 and 10, sharing (division), halves and quarters
    ///  3: tables 6-9, numbers to 10 000, written + and -, 2-digit x 1-digit, division, unit fractions, units
    ///  4: numbers to 100 000, x and : by 10/100/1000, fractions, tenths, money, negative numbers
    ///  5: decimals (hundredths), rounding, percent, equations, fractions with different denominators
    ///  6: decimal x and :, percentages and discounts, negative numbers, two-step equations, fraction operations
    /// level 0..3 grows inside a grade (planet number + adaptive skill).
    /// Notation follows the language: Finnish 3 · 4, 12 : 3, 2,5 - English 3 × 4, 12 ÷ 3, 2.5.
    /// </summary>
    public static class MathProblems
    {
        const string Dot = "●";
        const char NBSP = ' ';

        static bool Fi { get { return SMRLoc.Current == Lang.Finnish; } }
        public static string TimesSign { get { return Fi ? "·" : "×"; } }
        public static string DivSign { get { return Fi ? ":" : "÷"; } }
        static string DecSep { get { return Fi ? "," : "."; } }

        static int R(int minInclusive, int maxInclusive) { return Random.Range(minInclusive, maxInclusive + 1); }
        static bool Chance(float p) { return Random.value < p; }
        static T Pick<T>(params T[] items) { return items[Random.Range(0, items.Length)]; }
        static string L(string key) { return SMRLoc.Get(key); }
        static string F(string key, params object[] a) { return SMRLoc.F(key, a); }

        // =================================================================== number formatting

        /// <summary>Whole number with thousands grouping (1 000 in Finnish, 1,000 in English).</summary>
        public static string Group(long v)
        {
            bool neg = v < 0;
            string s = System.Math.Abs(v).ToString();
            if (s.Length >= 4)
            {
                char sep = Fi ? NBSP : ',';
                var sb = new StringBuilder();
                int lead = s.Length % 3;
                for (int i = 0; i < s.Length; i++)
                {
                    if (i > 0 && (i - lead) % 3 == 0) sb.Append(sep);
                    sb.Append(s[i]);
                }
                s = sb.ToString();
            }
            return neg ? "-" + s : s;
        }

        static string Dec(int v, int places, bool keepZeros, bool group)
        {
            bool neg = v < 0;
            int a = Mathf.Abs(v), p = places == 1 ? 10 : 100;
            int whole = a / p, frac = a % p;
            string s = group ? Group(whole) : whole.ToString();
            string f = frac.ToString(places == 1 ? "0" : "00");
            if (keepZeros) s += DecSep + f;
            else if (frac != 0) s += DecSep + f.TrimEnd('0');
            return neg ? "-" + s : s;
        }

        static int Gcd(int a, int b) { a = Mathf.Abs(a); b = Mathf.Abs(b); while (b != 0) { int t = a % b; a = b; b = t; } return a == 0 ? 1 : a; }

        /// <summary>n/d simplified; whole numbers and mixed numbers when needed.</summary>
        public static string Frac(int n, int d)
        {
            if (d <= 1) return Group(n);
            if (n % d == 0) return Group(n / d);
            int g = Gcd(n, d); n /= g; d /= g;
            if (Mathf.Abs(n) > d) return (n / d) + " " + Mathf.Abs(n % d) + "/" + d;
            return n + "/" + d;
        }

        /// <summary>A value as the child sees it.</summary>
        public static string Show(int v, NumStyle s)
        {
            switch (s.fmt)
            {
                case Fmt.Tenths: return Dec(v, 1, false, true);
                case Fmt.Hundredths: return Dec(v, 2, false, true);
                case Fmt.Frac: return Frac(v, s.den);
                case Fmt.Percent: return Group(v) + (Fi ? NBSP + "%" : "%");
                case Fmt.Euro: return Fi ? Group(v) + NBSP + "€" : "€" + Group(v);
                case Fmt.Cents: return Fi ? Dec(v, 2, true, true) + NBSP + "€" : "€" + Dec(v, 2, true, true);
                default: return Group(v);
            }
        }

        static string ShowI(int v) { return Group(v); }
        static string Neg(int v) { return v < 0 ? "(" + Group(v) + ")" : Group(v); }   // 4 + (-3)

        static readonly string[] FracEnOne = { "", "", "half", "third", "quarter", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh", "twelfth" };
        static readonly string[] FracEnMany = { "", "", "halves", "thirds", "quarters", "fifths", "sixths", "sevenths", "eighths", "ninths", "tenths", "elevenths", "twelfths" };
        static readonly string[] FracFiOne = { "", "", "puolikas", "kolmasosa", "neljäsosa", "viidesosa", "kuudesosa", "seitsemäsosa", "kahdeksasosa", "yhdeksäsosa", "kymmenesosa", "yhdestoistaosa", "kahdestoistaosa" };
        static readonly string[] FracFiMany = { "", "", "puolikasta", "kolmasosaa", "neljäsosaa", "viidesosaa", "kuudesosaa", "seitsemäsosaa", "kahdeksasosaa", "yhdeksäsosaa", "kymmenesosaa", "yhdestoistaosaa", "kahdestoistaosaa" };

        /// <summary>Spoken fraction as written ("3 quarters", "3 neljäsosaa") - no simplifying.</summary>
        public static string SayFrac(int n, int d)
        {
            if (d == 100) return n + (Fi ? (n == 1 ? " sadasosa" : " sadasosaa") : (n == 1 ? " hundredth" : " hundredths"));
            if (d < 2 || d > 12) return n + (Fi ? " per " : " over ") + d;
            if (Fi) return n + " " + (n == 1 ? FracFiOne[d] : FracFiMany[d]);
            return n + " " + (n == 1 ? FracEnOne[d] : FracEnMany[d]);
        }

        // =================================================================== asteroid questions

        public static MathQuestion MakeQuestion(int grade, int level)
        {
            level = Mathf.Clamp(level, 0, 3);
            switch (Mathf.Clamp(grade, 1, 6))
            {
                case 1: return Grade1(level);
                case 2: return Grade2(level);
                case 3: return Grade3(level);
                case 4: return Grade4(level);
                case 5: return Grade5(level);
                default: return Grade6(level);
            }
        }

        // ---------- grade 1: 0-10, 0-20, tens to 100, euros
        static MathQuestion Grade1(int L)
        {
            float r = Random.value;
            switch (L)
            {
                case 0:
                    if (r < 0.6f) return Add(R(1, 5), R(1, 5), true);
                    { int a = R(3, 10); return Sub(a, R(1, a - 1)); }
                case 1:
                    if (r < 0.35f) { int s = R(5, 10); int a = R(1, s - 1); return Add(a, s - a, true); }
                    if (r < 0.7f) return MissingAdd(R(1, 9), 10);
                    { int a = R(5, 10); return Sub(a, R(1, a - 1)); }
                case 2:
                    if (r < 0.5f) { int a = R(5, 9); return Add(a, R(11 - a, 9), false); }   // crosses ten: 8 + 5
                    { int a = R(11, 18); return Sub(a, R(a - 9, 9)); }                    // 14 - 6
                default:
                    if (r < 0.3f) return Chance(0.5f) ? Add(R(1, 6) * 10, R(1, 3) * 10, false) : Sub(R(5, 9) * 10, R(1, 4) * 10);
                    if (r < 0.65f)
                    {
                        int t = R(2, 8) * 10, o = R(1, 5);
                        return Chance(0.5f) ? Add(t + o, R(1, 9 - o), false) : Sub(t + R(5, 9), R(1, 4));
                    }
                    return Chance(0.5f) ? Add(R(2, 9), R(2, 9), false, new NumStyle(Fmt.Euro)) : SubStyled(R(10, 20), R(2, 9), new NumStyle(Fmt.Euro));
            }
        }

        // ---------- grade 2: 0-100 with carrying, tables 1-5 and 10, sharing, halves and quarters
        static MathQuestion Grade2(int L)
        {
            float r = Random.value;
            switch (L)
            {
                case 0:
                    if (r < 0.35f) { int a = R(2, 6) * 10 + R(1, 4); return Add(a, R(1, 3) * 10 + R(1, 5), false); }   // no carrying
                    if (r < 0.75f) return Mul(Pick(2, 5, 10), R(1, 10));
                    { int a = R(4, 9) * 10 + R(5, 9); return Sub(a, R(1, 3) * 10 + R(1, 4)); }
                case 1:
                    if (r < 0.3f) { int a = R(2, 5) * 10 + R(5, 9); return Add(a, R(1, 3) * 10 + R(10 - a % 10, 9), false); }  // 38 + 27
                    if (r < 0.6f) { int a = R(4, 9) * 10 + R(0, 4); return Sub(a, R(1, 3) * 10 + R(a % 10 + 1, 9)); }        // 52 - 18
                    if (r < 0.85f) return Mul(Pick(1, 2, 3, 4, 5, 10), R(2, 10));
                    return Div(Pick(2, 5, 10), R(2, 10));
                case 2:
                    if (r < 0.25f) return MissingMul(Pick(2, 3, 4, 5), R(2, 10));
                    if (r < 0.5f) return Div(Pick(2, 3, 4, 5), R(2, 10));
                    if (r < 0.75f) return Chance(0.5f) ? FracOf(1, 2, R(2, 10) * 2) : FracOf(1, 4, R(2, 10) * 4);
                    return Sub(R(3, 9) * 10, R(11, 29));   // 70 - 26
                default:
                    if (r < 0.3f) return Mul(Pick(3, 4), R(2, 10));
                    if (r < 0.55f) return Div(Pick(3, 4, 5, 10), R(2, 10));
                    if (r < 0.8f) return Add(R(15, 49), R(15, 49), false, new NumStyle(Fmt.Euro));
                    return MissingAdd(R(11, 89), 100);
            }
        }

        // ---------- grade 3: tables 6-9, 1000s, written + and -, 2-digit x 1-digit, division, unit fractions, units
        static MathQuestion Grade3(int L)
        {
            float r = Random.value;
            switch (L)
            {
                case 0:
                    if (r < 0.5f) return Mul(R(6, 9), R(2, 10));
                    return Chance(0.5f) ? Add(R(1, 6) * 100 + R(0, 9) * 10, R(1, 3) * 100 + R(0, 9) * 10, false)
                                        : Sub(R(5, 9) * 100 + R(0, 9) * 10, R(1, 4) * 100 + R(0, 9) * 10);
                case 1:
                    if (r < 0.4f) return Div(R(6, 9), R(2, 10));
                    if (r < 0.7f) return Add(R(120, 580), R(110, 390), false);
                    return Sub(R(400, 900), R(110, 390));
                case 2:
                    if (r < 0.4f) return Mul(R(12, 39), R(2, 5));
                    if (r < 0.75f) { int d = Pick(2, 3, 4); return DivBig(d, R(11, 99 / d)); }
                    { int d = Pick(2, 3, 4, 5, 6); return FracOf(1, d, d * R(2, 9)); }
                default:
                    if (r < 0.35f) return Convert3();
                    if (r < 0.7f) return Chance(0.5f) ? Add(R(11, 49) * 100, R(5, 40) * 100, false) : Sub(R(30, 99) * 100, R(5, 25) * 100);
                    return Mul(R(6, 9), R(6, 9));
            }
        }

        // ---------- grade 4: to 100 000, x and : by 10/100/1000, fractions, tenths, money, negative numbers
        static MathQuestion Grade4(int L)
        {
            float r = Random.value;
            switch (L)
            {
                case 0:
                    if (r < 0.4f) return By10();
                    if (r < 0.7f) return Chance(0.5f) ? Add(R(5, 60) * 500, R(2, 30) * 500, false) : Sub(R(40, 98) * 1000, R(5, 35) * 500);
                    return Mul(R(110, 240), R(2, 4));
                case 1:
                    if (r < 0.4f) return FracSame();
                    if (r < 0.75f) { int d = Pick(3, 4, 5, 6, 8, 10); return FracOf(Coprime(d, 2, d - 1), d, d * R(2, 10)); }
                    { int d = Pick(2, 3, 4, 5); return DivBig(d, R(21, 199 / d)); }
                case 2:
                    if (r < 0.4f) return DecAddSub(1);
                    if (r < 0.7f) return MoneyAddSub();
                    return Convert4();
                default:
                    if (r < 0.45f) return Negative(false);
                    if (r < 0.75f) return FracSame();
                    return DecAddSub(1);
            }
        }

        // ---------- grade 5: hundredths, rounding, percent, equations, different denominators
        static MathQuestion Grade5(int L)
        {
            float r = Random.value;
            switch (L)
            {
                case 0:
                    if (r < 0.4f) return DecAddSub(2);
                    if (r < 0.7f) return DecBy10();
                    return RoundInt();
                case 1:
                    if (r < 0.4f) return PercentOf(Pick(50, 25, 10, 20, 75), false);
                    if (r < 0.7f) return ToPercent();
                    return Simplify();
                case 2:
                    if (r < 0.4f) return Equation(false);
                    if (r < 0.7f) return Negative(false);
                    return FracDiff(false);
                default:
                    if (r < 0.3f) return Mul(R(11, 19), R(11, 15));
                    if (r < 0.55f) return FracDiff(false);
                    if (r < 0.8f) return Equation(false);
                    return PercentOf(Pick(10, 20, 25, 50, 75), false);
            }
        }

        // ---------- grade 6: decimal x and :, percentages and discounts, negatives, two-step equations, fraction operations
        static MathQuestion Grade6(int L)
        {
            float r = Random.value;
            switch (L)
            {
                case 0:
                    if (r < 0.35f) return DecMul();
                    if (r < 0.65f) return DecDiv();
                    return RoundDec();
                case 1:
                    if (r < 0.4f) return PercentOf(Pick(15, 20, 30, 40, 60, 75), true);
                    if (r < 0.7f) return Discount();
                    return ToPercent();
                case 2:
                    if (r < 0.35f) return Negative(true);
                    if (r < 0.7f) return Equation(true);
                    return FracTimesInt();
                default:
                    if (r < 0.35f) return FracDiff(true);
                    if (r < 0.55f) return FracOfFrac();
                    if (r < 0.8f) return Equation(true);
                    return PercentOf(Pick(5, 15, 35, 45), true);
            }
        }

        // =================================================================== question atoms

        static MathQuestion Make(Op op, string shown, string said, int answer, NumStyle st, string hint, params int[] mistakes)
        {
            var q = new MathQuestion { op = op, answer = answer, style = st, hint = hint };
            q.text = shown + " = ?";
            q.solved = shown + " = " + Show(answer, st);
            q.spoken = F("say_q", said);
            q.mistakes.AddRange(mistakes);
            return q;
        }

        static MathQuestion Add(int a, int b, bool dots) { return Add(a, b, dots, NumStyle.Int); }

        static MathQuestion Add(int a, int b, bool dots, NumStyle st)
        {
            int ans = a + b;
            string hint;
            if (dots && ans <= 10) hint = F("hint_dots", Dots(a), Dots(b));
            else if (ans <= 20) { int big = Mathf.Max(a, b), small = Mathf.Min(a, b); hint = F("hint_counton", big, small, CountList(big + 1, ans, 1)); }
            else if (a % 10 == 0 && b % 10 == 0 && b <= 50) hint = F("hint_tens_jumps", ShowI(a), CountListBy(a + 10, ans, 10));
            else if (a < 100 && b < 100) { int ta = a / 10 * 10, tb = b / 10 * 10, oa = a % 10, ob = b % 10; hint = F("hint_tens", ta, tb, ta + tb, oa, ob, oa + ob); }
            else hint = L("hint_column");
            var list = new List<int> { Mathf.Abs(a - b) };
            if ((a % 10) + (b % 10) >= 10) list.Add(ans - 10);       // forgot to carry
            if (ans >= 100) { list.Add(ans + 100); list.Add(ans - 100); }
            string e = Show(a, st) + " + " + Show(b, st);
            var q = Make(Op.Add, e, e, ans, st, hint, list.ToArray());
            q.a = a; q.b = b;
            return q;
        }

        static MathQuestion Sub(int a, int b) { return SubStyled(a, b, NumStyle.Int); }

        static MathQuestion SubStyled(int a, int b, NumStyle st)
        {
            int ans = a - b;
            string hint;
            if (a <= 20) hint = F("hint_countback", a, b, CountList(a - 1, ans, -1));
            else if (a % 10 == 0 && b % 10 == 0 && b <= 50) hint = F("hint_tens_jumps", ShowI(a), CountListBy(a - 10, ans, -10));
            else if (a < 100 && b % 10 == 0) hint = F("hint_tens_jumps", ShowI(a), CountListBy(a - 10, ans, -10));
            else if (a < 100) { int tb = b / 10 * 10, ob = b % 10; hint = F("hint_tens_sub", a, tb, a - tb, ob); }
            else hint = L("hint_column_sub");
            var list = new List<int> { a + b };
            if ((a % 10) < (b % 10)) list.Add(ans + 10);             // forgot to borrow
            if (a >= 100) { list.Add(ans + 100); list.Add(ans - 100); }
            string e = Show(a, st) + " - " + Show(b, st);
            var q = Make(Op.Subtract, e, e, ans, st, hint, list.ToArray());
            q.a = a; q.b = b;
            return q;
        }

        static MathQuestion Mul(int a, int b)
        {
            if (Chance(0.5f) && a <= 10 && b <= 10) { int t = a; a = b; b = t; }
            int ans = a * b;
            string hint;
            if (a > 10 || b > 10)
            {
                int big = Mathf.Max(a, b), small = Mathf.Min(a, b);
                int tens = big / 10 * 10, ones = big % 10;
                hint = F("hint_split", ShowI(big) + " " + TimesSign + " " + small,
                    ShowI(tens) + " " + TimesSign + " " + small + " + " + ones + " " + TimesSign + " " + small,
                    ShowI(tens * small) + " + " + ShowI(ones * small));
            }
            else
            {
                int count = Mathf.Min(a, b), step = Mathf.Max(a, b);
                hint = F("hint_groups", count, step, SkipList(step, count));
            }
            string e = ShowI(a) + " " + TimesSign + " " + ShowI(b);
            var q = Make(Op.Multiply, e, e, ans, NumStyle.Int, hint, a + b, (a + 1) * b, (a - 1) * b, a * (b + 1));
            q.a = a; q.b = b;
            return q;
        }

        static MathQuestion Div(int d, int ans)
        {
            int total = d * ans;
            string e = ShowI(total) + " " + DivSign + " " + d;
            var q = Make(Op.Divide, e, e, ans, NumStyle.Int, F("hint_div", d, total, SkipList(d, ans)), total - d, d, ans * 2);
            q.a = total; q.b = d;
            return q;
        }

        /// <summary>2-3 digit number divided by a 1-digit number, digit by digit (84 : 4 = 80 : 4 + 4 : 4).</summary>
        static MathQuestion DivBig(int d, int ans)
        {
            int total = d * ans;
            int tens = total / (10 * d) * (10 * d);
            int rest = total - tens;
            string e = ShowI(total) + " " + DivSign + " " + d;
            string hint = F("hint_split", e, ShowI(tens) + " " + DivSign + " " + d + " + " + ShowI(rest) + " " + DivSign + " " + d,
                ShowI(tens / d) + " + " + ShowI(rest / d));
            var q = Make(Op.Divide, e, e, ans, NumStyle.Int, hint, ans + 10, ans - 10, ans + 1, total - d);
            q.a = total; q.b = d;
            return q;
        }

        static MathQuestion MissingAdd(int a, int c)
        {
            int b = c - a;
            var q = new MathQuestion { op = Op.Add, a = a, b = b, answer = b, missing = true, style = NumStyle.Int };
            q.text = ShowI(a) + " + ? = " + ShowI(c);
            q.solved = ShowI(a) + " + " + ShowI(b) + " = " + ShowI(c);
            q.spoken = F("say_missing_add", a, c);
            q.hint = c <= 20 ? F("hint_missing_add", a, c, CountList(a + 1, c, 1)) : F("hint_missing_tens", a, c);
            q.mistakes.Add(c + a); q.mistakes.Add(b + 10); q.mistakes.Add(b - 10);
            return q;
        }

        static MathQuestion MissingMul(int b, int a)
        {
            int c = a * b;
            var q = new MathQuestion { op = Op.Multiply, a = a, b = b, answer = a, missing = true, style = NumStyle.Int };
            q.text = "? " + TimesSign + " " + b + " = " + ShowI(c);
            q.solved = a + " " + TimesSign + " " + b + " = " + ShowI(c);
            q.spoken = F("say_missing_mul", b, c);
            q.hint = F("hint_missing_mul", b, c, SkipList(b, a));
            q.mistakes.Add(c - b); q.mistakes.Add(b);
            return q;
        }

        /// <summary>"3/4 of 20" (and 1/2, 1/4 of a number in grade 2).</summary>
        static MathQuestion FracOf(int n, int d, int total)
        {
            int one = total / d, ans = one * n;
            string fr = n + "/" + d;
            var q = new MathQuestion { op = Op.FractionOf, answer = ans, style = NumStyle.Int };
            q.text = F("of_q", fr, ShowI(total)) + " = ?";
            q.solved = F("of_q", fr, ShowI(total)) + " = " + ShowI(ans);
            q.spoken = F("say_q", F("of_q", SayFrac(n, d), total));
            q.hint = n == 1 ? F("hint_unitfrac", ShowI(total), d, DivSign)
                            : F("hint_fracof", ShowI(total), d, one, DivSign, n);
            q.mistakes.Add(one); q.mistakes.Add(total - ans); q.mistakes.Add(total * n); q.mistakes.Add(ans + one);
            return q;
        }

        // unit conversions: index into the tables below + factor
        static readonly int[][] Units3 = { new[] { 0, 60 }, new[] { 2, 1000 }, new[] { 3, 100 }, new[] { 5, 10 } };                     // h->min, kg->g, m->cm, l->dl
        static readonly int[][] Units4 = { new[] { 1, 60 }, new[] { 4, 1000 }, new[] { 3, 100 }, new[] { 6, 10 }, new[] { 2, 1000 } }; // min->s, km->m, m->cm, cm->mm, kg->g
        static readonly string[] UnitFrom = { "h", "min", "kg", "m", "km", "l", "cm" };
        static readonly string[] UnitTo = { "min", "s", "g", "cm", "m", "dl", "mm" };
        static readonly string[] UnitFromKey = { "u_hours", "u_minutes", "u_kilograms", "u_metres", "u_kilometres", "u_litres", "u_centimetres" };
        static readonly string[] UnitToKey = { "u_minutes", "u_seconds", "u_grams", "u_centimetres", "u_metres", "u_decilitres", "u_millimetres" };

        static MathQuestion Convert3() { var u = Units3[Random.Range(0, Units3.Length)]; return ConvertQ(u[0], u[1], R(2, 9)); }
        static MathQuestion Convert4() { var u = Units4[Random.Range(0, Units4.Length)]; return ConvertQ(u[0], u[1], R(2, 12)); }

        static MathQuestion ConvertQ(int kind, int factor, int amount)
        {
            int ans = amount * factor;
            var q = new MathQuestion { op = Op.Convert, answer = ans, style = NumStyle.Int };
            q.text = amount + " " + UnitFrom[kind] + " = ? " + UnitTo[kind];
            q.solved = amount + " " + UnitFrom[kind] + " = " + ShowI(ans) + " " + UnitTo[kind];
            q.spoken = F("say_convert", amount + " " + L(UnitFromKey[kind]), L(UnitToKey[kind]));
            q.hint = F("hint_convert", UnitFrom[kind], ShowI(factor), UnitTo[kind]);
            q.mistakes.Add(ans * 10); q.mistakes.Add(amount + factor);
            if (factor >= 100) q.mistakes.Add(ans / 10);
            if (factor == 60) q.mistakes.Add(amount * 100);
            return q;
        }

        /// <summary>x and : by 10, 100, 1000.</summary>
        static MathQuestion By10()
        {
            int p = Pick(1, 2, 3), f = p == 1 ? 10 : p == 2 ? 100 : 1000;
            int baseN = R(3, 99);
            if (Chance(0.5f))
            {
                int ans = baseN * f;
                string e = ShowI(baseN) + " " + TimesSign + " " + ShowI(f);
                return Make(Op.Multiply, e, baseN + " " + TimesSign + " " + f, ans, NumStyle.Int, F("hint_by10", ShowI(f), p),
                    ans * 10, ans / 10, baseN + f);
            }
            int total = baseN * f;
            string d = ShowI(total) + " " + DivSign + " " + ShowI(f);
            return Make(Op.Divide, d, total + " " + DivSign + " " + f, baseN, NumStyle.Int, F("hint_div10", ShowI(f), p),
                baseN * 10, total - f, baseN + f);
        }

        /// <summary>Same denominators: 2/5 + 1/5, 4/6 - 1/6.</summary>
        static MathQuestion FracSame()
        {
            int d = Pick(4, 5, 6, 8, 10);
            var st = new NumStyle(Fmt.Frac, d);
            if (Chance(0.55f))
            {
                int a = R(1, d - 2), b = R(1, d - 1 - a), ans = a + b;
                string e = a + "/" + d + " + " + b + "/" + d;
                return Make(Op.Add, e, SayFrac(a, d) + " + " + SayFrac(b, d), ans, st, F("hint_frac_same", a + " + " + b, d),
                    ans + 1, ans - 1, Mathf.Abs(a - b));
            }
            int x = R(2, d - 1), y = R(1, x - 1), res = x - y;
            string s = x + "/" + d + " - " + y + "/" + d;
            return Make(Op.Subtract, s, SayFrac(x, d) + " - " + SayFrac(y, d), res, st, F("hint_frac_same", x + " - " + y, d),
                x + y, res + 1, res - 1);
        }

        /// <summary>Decimals with tenths (places = 1) or hundredths (places = 2).</summary>
        static MathQuestion DecAddSub(int places)
        {
            var st = new NumStyle(places == 1 ? Fmt.Tenths : Fmt.Hundredths);
            int one = places == 1 ? 10 : 100;
            int a, b;
            if (places == 1) { a = R(11, 69); b = R(5, 39); }
            else { a = R(105, 495); b = Chance(0.5f) ? R(2, 9) * 10 : R(15, 95); }
            if (Chance(0.55f))
            {
                int ans = a + b;
                string e = Show(a, st) + " + " + Show(b, st);
                return Make(Op.Add, e, e, ans, st, L("hint_dec"), ans - one, ans + one, places == 2 ? a + b / 10 : ans + 1);
            }
            if (b > a) { int t = a; a = b; b = t; }
            int res = a - b;
            string s = Show(a, st) + " - " + Show(b, st);
            return Make(Op.Subtract, s, s, res, st, L("hint_dec"), res + one, a + b, res - (places == 1 ? 1 : 10));
        }

        static MathQuestion MoneyAddSub()
        {
            var st = new NumStyle(Fmt.Cents);
            int a = R(12, 79) * 10, b = R(5, 49) * 10;
            if (Chance(0.55f))
            {
                int ans = a + b;
                string e = Show(a, st) + " + " + Show(b, st);
                return Make(Op.Add, e, e, ans, st, L("hint_money"), ans - 100, ans + 10, ans - 10);
            }
            int big = R(3, 10) * 100;
            b = Mathf.Min(b, big - 50);
            int res = big - b;
            string s = Show(big, st) + " - " + Show(b, st);
            return Make(Op.Subtract, s, s, res, st, L("hint_money"), res + 100, res - 10, big + b);
        }

        /// <summary>Negative numbers - think of a thermometer.</summary>
        static MathQuestion Negative(bool harder)
        {
            int a, b; bool add;
            if (!harder)
            {
                if (Chance(0.5f)) { a = R(1, 8); b = R(a + 1, a + 9); add = false; }    // 3 - 7
                else { a = -R(1, 9); b = R(1, 12); add = true; }                          // -5 + 8
            }
            else
            {
                if (Chance(0.5f)) { a = -R(2, 12); b = R(2, 9); add = false; }           // -6 - 3
                else { a = R(-9, 9); b = -R(2, 9); add = true; }                          // 4 + (-6)
            }
            int ans = add ? a + b : a - b;
            string e = ShowI(a) + (add ? " + " : " - ") + Neg(b);
            int steps = Mathf.Abs(ans - a);
            string dir = ans >= a ? L("w_up") : L("w_down");
            var q = Make(add ? Op.Add : Op.Subtract, e, e, ans, NumStyle.Int, F("hint_neg", ShowI(a), steps, dir),
                -ans, ans + 1, ans - 1, ans + 2);
            q.allowNegative = true;
            return q;
        }

        static MathQuestion DecBy10()
        {
            var st = new NumStyle(Fmt.Hundredths);
            if (Chance(0.5f))
            {
                int f = Pick(10, 100), p = f == 10 ? 1 : 2;
                int v = R(105, 995);                                      // 1,05 .. 9,95
                int ans = v * f;
                string e = Show(v, st) + " " + TimesSign + " " + f;
                return Make(Op.Multiply, e, e, ans, st, F("hint_by10", f, p), ans / 10, ans * 10, v + f * 100);
            }
            int w = R(12, 98) * 10;                                       // 1,2 .. 9,8
            int res = w / 10;
            string d = Show(w, st) + " " + DivSign + " 10";
            return Make(Op.Divide, d, d, res, st, F("hint_div10", 10, 1), res * 10, Mathf.Max(1, res / 10), w + 10);
        }

        static MathQuestion RoundInt()
        {
            int place = Pick(10, 100, 1000);
            int v = place == 1000 ? R(1100, 98900) : place == 100 ? R(110, 9890) : R(11, 989);
            if (v % place == 0) v += place / 2 - 1;
            int down = v / place * place, up = down + place;
            int ans = (v - down) * 2 >= place ? up : down;
            string nearest = L(place == 10 ? "n_10" : place == 100 ? "n_100" : "n_1000");
            var q = new MathQuestion { op = Op.Round, answer = ans, style = NumStyle.Int };
            q.text = F("round_q", ShowI(v), nearest);
            q.solved = ShowI(v) + " ≈ " + ShowI(ans);
            q.spoken = F("round_q", v, nearest).Replace("\n", " ");
            q.hint = L("hint_round");
            q.mistakes.Add(ans == up ? down : up);
            q.mistakes.Add(ans + place);
            if (place >= 100) q.mistakes.Add(Mathf.RoundToInt(v / (place / 10f)) * (place / 10));
            return q;
        }

        static MathQuestion RoundDec()
        {
            var st = new NumStyle(Fmt.Tenths);
            var shown = new NumStyle(Fmt.Hundredths);
            int v = R(101, 999);   // hundredths
            if (v % 10 == 0) v += 4;
            int down = v / 10, ans = (v % 10) >= 5 ? down + 1 : down;
            var q = new MathQuestion { op = Op.Round, answer = ans, style = st };
            q.text = F("round_q", Show(v, shown), L("n_tenth"));
            q.solved = Show(v, shown) + " ≈ " + Show(ans, st);
            q.spoken = F("round_q", Show(v, shown), L("n_tenth")).Replace("\n", " ");
            q.hint = L("hint_round");
            q.mistakes.Add(ans == down ? down + 1 : down); q.mistakes.Add(ans + 10); q.mistakes.Add(v / 100 * 10);
            return q;
        }

        /// <summary>p % of N with a whole-number answer.</summary>
        static MathQuestion PercentOf(int p, bool harder)
        {
            int step = 100 / Gcd(p, 100);           // N must be a multiple of this
            int n = step * R(harder ? 2 : 1, harder ? 12 : 8);
            if (n < 20) n = step * Mathf.CeilToInt(20f / step);
            int ans = n * p / 100;
            var pctStyle = new NumStyle(Fmt.Percent);
            string pc = Show(p, pctStyle);
            var q = new MathQuestion { op = Op.Percent, answer = ans, style = NumStyle.Int };
            q.text = F("of_q", pc, ShowI(n)) + " = ?";
            q.solved = F("of_q", pc, ShowI(n)) + " = " + ShowI(ans);
            q.spoken = F("say_q", F("of_q", pc, n));
            q.hint = PercentHint(p, n);
            q.mistakes.Add(ans * 2); q.mistakes.Add(Mathf.Max(1, ans / 2)); q.mistakes.Add(n - ans); q.mistakes.Add(p); q.mistakes.Add(ans + n / 10);
            return q;
        }

        static string PercentHint(int p, int n)
        {
            string pc = Show(p, new NumStyle(Fmt.Percent));
            switch (p)
            {
                case 50: return F("hint_pct", pc, "1/2", ShowI(n) + " " + DivSign + " 2");
                case 25: return F("hint_pct", pc, "1/4", ShowI(n) + " " + DivSign + " 4");
                case 20: return F("hint_pct", pc, "1/5", ShowI(n) + " " + DivSign + " 5");
                case 10: return F("hint_pct", pc, "1/10", ShowI(n) + " " + DivSign + " 10");
                case 75: return F("hint_pct", pc, "3/4", "3 " + TimesSign + " (" + ShowI(n) + " " + DivSign + " 4)");
                default: return F("hint_pct10", ShowI(n), Show(n, new NumStyle(Fmt.Tenths)), pc, Show(p, new NumStyle(Fmt.Tenths)));
            }
        }

        /// <summary>1/4 = ? % or 0,35 = ? %.</summary>
        static MathQuestion ToPercent()
        {
            var st = new NumStyle(Fmt.Percent);
            var q = new MathQuestion { op = Op.Percent, style = st };
            if (Chance(0.5f))
            {
                int[][] fr = { new[] { 1, 2 }, new[] { 1, 4 }, new[] { 3, 4 }, new[] { 1, 5 }, new[] { 2, 5 }, new[] { 1, 10 }, new[] { 3, 10 }, new[] { 7, 10 }, new[] { 1, 20 } };
                var f = fr[Random.Range(0, fr.Length)];
                int ans = 100 * f[0] / f[1];
                q.answer = ans;
                q.text = f[0] + "/" + f[1] + " = ? %";
                q.solved = f[0] + "/" + f[1] + " = " + Show(ans, st);
                q.spoken = F("say_topct", SayFrac(f[0], f[1]));
                q.hint = F("hint_topct", f[0] + "/" + f[1], ans);
                q.mistakes.Add(f[0] * 10 + f[1]); q.mistakes.Add(f[1]); q.mistakes.Add(100 - ans);
            }
            else
            {
                int h = R(1, 19) * 5;                 // 0,05 .. 0,95
                var dec = new NumStyle(Fmt.Hundredths);
                q.answer = h;
                q.text = Show(h, dec) + " = ? %";
                q.solved = Show(h, dec) + " = " + Show(h, st);
                q.spoken = F("say_topct", Show(h, dec));
                q.hint = F("hint_topct", Show(h, dec), h);
                q.mistakes.Add(h * 10); q.mistakes.Add(Mathf.Max(1, h / 10)); q.mistakes.Add(100 - h);
            }
            return q;
        }

        /// <summary>6/8 = ? (simplest form).</summary>
        static MathQuestion Simplify()
        {
            int[] dens = { 4, 6, 8, 10, 12 };
            int d = dens[Random.Range(0, dens.Length)];
            int n, guard = 0;
            do { n = R(2, d - 1); } while (Gcd(n, d) == 1 && guard++ < 50);
            var st = new NumStyle(Fmt.Frac, d);
            var q = new MathQuestion { op = Op.Equation, answer = n, style = st };
            q.text = n + "/" + d + " = ?";
            q.solved = n + "/" + d + " = " + Show(n, st);
            q.spoken = F("say_simplify", SayFrac(n, d));
            int g = Gcd(n, d);
            q.hint = F("hint_simplify", n + "/" + d + " = " + (n / g) + "/" + (d / g) + "   (" + DivSign + " " + g + ")");
            q.mistakes.Add(n + 1); q.mistakes.Add(n - 1); q.mistakes.Add(d - n);
            return q;
        }

        /// <summary>Different denominators: 1/2 + 1/4, 1/3 + 1/6, 3/4 - 1/2.</summary>
        static MathQuestion FracDiff(bool harder)
        {
            int[][] pairs = harder
                ? new[] { new[] { 3, 6 }, new[] { 2, 6 }, new[] { 4, 8 }, new[] { 2, 8 }, new[] { 3, 12 }, new[] { 4, 12 }, new[] { 5, 10 } }
                : new[] { new[] { 2, 4 }, new[] { 2, 8 }, new[] { 4, 8 }, new[] { 5, 10 }, new[] { 3, 6 } };
            var p = pairs[Random.Range(0, pairs.Length)];
            int dSmall = p[0], dBig = p[1], k = dBig / dSmall;
            var st = new NumStyle(Fmt.Frac, dBig);
            int a = R(1, dSmall - 1);                    // a/dSmall
            int b = Coprime(dBig, 1, dBig - 1);          // b/dBig, never 2/4 or 4/8
            string conv = a + "/" + dSmall + " = " + (a * k) + "/" + dBig;
            if (Chance(0.6f) || a * k <= b)
            {
                if (a * k + b > dBig) b = Coprime(dBig, 1, Mathf.Max(1, dBig - a * k));
                int ans = a * k + b;
                string e = a + "/" + dSmall + " + " + b + "/" + dBig;
                return Make(Op.Add, e, SayFrac(a, dSmall) + " + " + SayFrac(b, dBig), ans, st, F("hint_frac_diff", conv),
                    a + b, ans - 1, ans + 1);
            }
            int res = a * k - b;
            string s = a + "/" + dSmall + " - " + b + "/" + dBig;
            return Make(Op.Subtract, s, SayFrac(a, dSmall) + " - " + SayFrac(b, dBig), res, st, F("hint_frac_diff", conv),
                Mathf.Max(1, a - b), res + 1, res + 2);
        }

        /// <summary>x + 7 = 15 (grade 5) or 3 · x + 2 = 17 (grade 6), solved by reasoning.</summary>
        static MathQuestion Equation(bool twoStep)
        {
            int x;
            string eq, back;
            var list = new List<int>();
            if (!twoStep)
            {
                switch (Random.Range(0, 4))
                {
                    case 0: { x = R(2, 15); int a = R(3, 25); eq = "x + " + a + " = " + (x + a); back = (x + a) + " - " + a; list.Add(x + a + a); break; }
                    case 1: { int a = R(2, 20); x = R(a + 1, a + 15); eq = "x - " + a + " = " + (x - a); back = (x - a) + " + " + a; list.Add(x - a - a); break; }
                    case 2: { x = R(2, 10); int a = R(2, 9); eq = a + " " + TimesSign + " x = " + (a * x); back = (a * x) + " " + DivSign + " " + a; list.Add(a * x - a); break; }
                    default: { int a = R(2, 6), y = R(2, 10); x = y * a; eq = "x " + DivSign + " " + a + " = " + y; back = y + " " + TimesSign + " " + a; list.Add(y); list.Add(x + a); break; }
                }
            }
            else
            {
                x = R(2, 12);
                int a = R(2, 6), b = R(1, 15);
                if (Chance(0.6f)) { eq = a + " " + TimesSign + " x + " + b + " = " + (a * x + b); back = "(" + (a * x + b) + " - " + b + ") " + DivSign + " " + a; list.Add(a * x); list.Add(x + b); }
                else { b = Mathf.Min(b, a * x - 1); eq = a + " " + TimesSign + " x - " + b + " = " + (a * x - b); back = "(" + (a * x - b) + " + " + b + ") " + DivSign + " " + a; list.Add(a * x - b); list.Add(x + b); }
            }
            var q = new MathQuestion { op = Op.Equation, answer = x, style = NumStyle.Int };
            q.text = eq + "\nx = ?";
            q.solved = eq + "\nx = " + x;
            q.spoken = F("say_eq", eq);
            q.hint = F("hint_eq", back);
            list.Add(x + 1); list.Add(x - 1);
            q.mistakes.AddRange(list);
            return q;
        }

        static MathQuestion DecMul()
        {
            var st = new NumStyle(Fmt.Tenths);
            int v = R(2, 35), n = R(2, 9);             // 0,2 .. 3,5 times 2..9
            int ans = v * n;
            string e = Show(v, st) + " " + TimesSign + " " + n;
            return Make(Op.Multiply, e, e, ans, st, F("hint_dec_mul", v + " " + TimesSign + " " + n + " = " + ans, 1),
                ans * 10, Mathf.Max(1, ans / 10), v + n * 10);
        }

        static MathQuestion DecDiv()
        {
            var st = new NumStyle(Fmt.Tenths);
            int n = R(2, 9), ans = R(2, 25), v = ans * n;
            string e = Show(v, st) + " " + DivSign + " " + n;
            return Make(Op.Divide, e, e, ans, st, F("hint_dec_mul", v + " " + DivSign + " " + n + " = " + ans, 1),
                ans * 10, Mathf.Max(1, ans / 10), ans + 10);
        }

        static MathQuestion Discount()
        {
            int p = Pick(10, 20, 25, 50);
            int step = 100 / Gcd(p, 100);
            int price = step * R(Mathf.Max(1, 20 / step), Mathf.Max(2, 120 / step));
            int off = price * p / 100, ans = price - off;
            var euro = new NumStyle(Fmt.Euro);
            string pc = Show(p, new NumStyle(Fmt.Percent));
            var q = new MathQuestion { op = Op.Percent, answer = ans, style = euro };
            q.text = F("disc_q", Show(price, euro), pc);
            q.solved = Show(price, euro) + " - " + Show(off, euro) + " = " + Show(ans, euro);
            q.spoken = F("say_discount", price, p);
            q.hint = F("hint_disc", pc, Show(price, euro), Show(off, euro));
            q.mistakes.Add(off); q.mistakes.Add(price + off); q.mistakes.Add(price - p);
            return q;
        }

        /// <summary>2/3 · 9 = 6.</summary>
        static MathQuestion FracTimesInt()
        {
            int d = Pick(2, 3, 4, 5, 6), n = Coprime(d, 1, d - 1), m = d * R(2, 6);
            int one = m / d, ans = one * n;
            string e = n + "/" + d + " " + TimesSign + " " + m;
            return Make(Op.FractionOf, e, SayFrac(n, d) + " " + TimesSign + " " + m, ans, NumStyle.Int,
                F("hint_fracof", ShowI(m), d, one, DivSign, n), m * n, one, m - ans);
        }

        /// <summary>1/2 · 1/4 = 1/8, 1/3 · 2/3 = 2/9.</summary>
        static MathQuestion FracOfFrac()
        {
            int a = Pick(2, 3), b = Pick(2, 3, 4), n = R(1, b - 1);
            int d = a * b;
            var st = new NumStyle(Fmt.Frac, d);
            string e = "1/" + a + " " + TimesSign + " " + n + "/" + b;
            return Make(Op.Multiply, e, SayFrac(1, a) + " " + TimesSign + " " + SayFrac(n, b), n, st,
                F("hint_fracfrac", "(1 " + TimesSign + " " + n + ")/(" + a + " " + TimesSign + " " + b + ") = " + n + "/" + d),
                n * a, n + 1, d - n > 0 ? d - n : n + 2);
        }

        // =================================================================== answer choices

        public static List<int> Choices(MathQuestion q, int count)
        {
            int ans = q.answer;
            int u = StepFor(q.style, ans);
            var cands = new List<int>(q.mistakes) { ans + u, ans - u, ans + 2 * u, ans - 2 * u };
            if (q.style.fmt == Fmt.Int && Mathf.Abs(ans) >= 20) { cands.Add(ans + 10); cands.Add(ans - 10); }
            return BuildChoices(ans, cands, count, q.allowNegative, u, q.style);
        }

        static int StepFor(NumStyle s, int ans)
        {
            switch (s.fmt)
            {
                case Fmt.Percent: return 5;
                case Fmt.Cents: return 10;
                case Fmt.Hundredths: return ans % 10 == 0 ? 10 : 5;
                default: return Mathf.Abs(ans) >= 1000 ? (Mathf.Abs(ans) % 100 == 0 ? 100 : 10) : 1;
            }
        }

        static List<int> BuildChoices(int ans, List<int> cands, int count, bool allowNeg, int step, NumStyle style)
        {
            Shuffle(cands);
            var result = new List<int> { ans };
            var labels = new HashSet<string> { Show(ans, style) };
            foreach (int c in cands)
            {
                if (result.Count >= count) break;
                if ((!allowNeg && c < 0) || c == ans || result.Contains(c)) continue;
                if ((style.fmt == Fmt.Frac || style.fmt == Fmt.Percent) && c <= 0) continue;
                if (!labels.Add(Show(c, style))) continue;
                result.Add(c);
            }
            int guard = 0;
            while (result.Count < count && guard++ < 200)
            {
                int c = ans + step * Random.Range(-5, 6);
                if ((!allowNeg && c < 0) || (c <= 0 && (style.fmt == Fmt.Frac || style.fmt == Fmt.Percent)) || result.Contains(c)) continue;
                if (!labels.Add(Show(c, style))) continue;
                result.Add(c);
            }
            Shuffle(result);
            return result;
        }

        // =================================================================== crystal fuel lab: "make the number"

        public static CrystalRound MakeCrystalRound(int grade, int level)
        {
            level = Mathf.Clamp(level, 0, 3);
            switch (Mathf.Clamp(grade, 1, 6))
            {
                case 1:
                    return FreeRound(level == 0 ? R(4, 7) : level < 3 ? R(6, 10) : R(11, 20), 4, level >= 3 ? 10 : 9);
                case 2:
                    if (level < 2)
                    {
                        int t = R(level == 0 ? 2 : 3, 9) * 10 + R(1, 9);     // tens and ones
                        return Pieces(t, new[] { 10, 20, 30, 40, 50, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 5, NumStyle.Int, 3);
                    }
                    return Pieces(100, new[] { 10, 20, 30, 40, 50, 60, 70, 80, 90, 5, 15, 25, 35, 45, 55, 65, 75, 85, 95 }, 5, NumStyle.Int, 2);
                case 3:
                    if (level < 2) return Pieces(1000, new[] { 100, 200, 300, 400, 500, 600, 700, 800, 900 }, 5, NumStyle.Int, 2);
                    return Pieces(R(6, 15) * 100, new[] { 50, 150, 250, 350, 450, 550, 650, 100, 200, 300, 400, 500 }, 5, NumStyle.Int, 3);
                case 4:
                    if (level < 2) return Pieces(8, new[] { 1, 2, 3, 4, 5, 6, 7 }, 5, new NumStyle(Fmt.Frac, 8), 3);            // make 1 whole
                    return Pieces(Pick(500, 1000), new[] { 200, 100, 50, 20, 10, 500 }, 6, new NumStyle(Fmt.Cents), 4);          // euro coins
                case 5:
                    if (level < 2) return Pieces(100, new[] { 5, 10, 20, 25, 30, 40, 45, 50, 55, 60, 70, 75 }, 5, new NumStyle(Fmt.Hundredths), 3);   // make 1
                    return Pieces(100, new[] { 10, 20, 25, 30, 40, 50, 60, 70, 75 }, 5, new NumStyle(Fmt.Percent), 3);                            // make 100 %
                default:
                    if (level < 2) return Pieces(12, new[] { 6, 4, 3, 2, 1, 8, 9, 5 }, 5, new NumStyle(Fmt.Frac, 12), 3);   // halves, thirds, quarters, sixths, twelfths
                    return Pieces(Pick(250, 300, 350), new[] { 25, 50, 75, 125, 150, 175, 225, 100 }, 5, new NumStyle(Fmt.Hundredths), 3);
            }
        }

        /// <summary>Any whole-number crystals (grade 1).</summary>
        static CrystalRound FreeRound(int t, int count, int maxVal)
        {
            var round = new CrystalRound { target = t };
            int x = R(Mathf.Max(1, t - maxVal), Mathf.Min(maxVal, t - 1));
            round.crystals.Add(x); round.crystals.Add(t - x);
            int guard = 0;
            while (round.crystals.Count < count && guard++ < 200)
            {
                int d = R(1, Mathf.Max(1, Mathf.Min(maxVal, t - 1)));
                if (round.crystals.Contains(d)) continue;
                round.crystals.Add(d);
            }
            Shuffle(round.crystals);
            return round;
        }

        /// <summary>Picks a solution of 2..maxParts pieces from the set that adds up to the target, then adds decoys.</summary>
        static CrystalRound Pieces(int target, int[] set, int count, NumStyle st, int maxParts)
        {
            var round = new CrystalRound { target = target, style = st };
            List<int> sol = null;
            for (int attempt = 0; attempt < 400 && sol == null; attempt++)
            {
                int parts = R(2, maxParts);
                var pick = new List<int>();
                int sum = 0;
                for (int i = 0; i < parts - 1; i++) { int v = set[Random.Range(0, set.Length)]; pick.Add(v); sum += v; }
                int last = target - sum;
                if (last <= 0 || System.Array.IndexOf(set, last) < 0) continue;
                pick.Add(last);
                sol = pick;
            }
            if (sol == null) { int a = target / 2; sol = new List<int> { a, target - a }; }
            round.crystals.AddRange(sol);
            int guard = 0;
            while (round.crystals.Count < count && guard++ < 200)
            {
                int v = set[Random.Range(0, set.Length)];
                if (v >= target || round.crystals.Contains(v)) continue;
                round.crystals.Add(v);
            }
            Shuffle(round.crystals);
            return round;
        }

        /// <summary>Can some subset of 'values' add up to exactly 'need'? (tiny lists, brute force)</summary>
        public static bool CanMake(List<int> values, int need)
        {
            if (need == 0) return true;
            if (need < 0) return false;
            int n = values.Count;
            for (int mask = 1; mask < (1 << n); mask++)
            {
                int s = 0;
                for (int i = 0; i < n; i++) if ((mask & (1 << i)) != 0) s += values[i];
                if (s == need) return true;
            }
            return false;
        }

        // =================================================================== rescue: pups in pods

        public static RescueRound MakeRescueRound(int grade, int level)
        {
            level = Mathf.Clamp(level, 0, 3);
            var r = new RescueRound();
            switch (Mathf.Clamp(grade, 1, 6))
            {
                case 1:
                    if (level >= 3) Equal(r, R(2, 3), R(2, 4), false);
                    else AddGroups(r, level == 0 ? 2 : R(2, 3), level == 0 ? 3 : 5);
                    break;
                case 2:
                    if (level < 2) Equal(r, R(2, 5), Pick(2, 3, 4, 5), true);
                    else Share(r, R(2, 5), R(2, 5));
                    break;
                case 3:
                    if (Chance(0.5f)) Equal(r, R(3, 4), R(6, 9), true);
                    else Share(r, R(3, 6), R(3, 6));
                    break;
                case 4:
                    { int d = R(3, 5); FractionOfPups(r, Coprime(d, 1, d - 1), d, R(2, 5)); }
                    break;
                case 5:
                    PercentOfPups(r, level >= 2, 5);
                    break;
                default:
                    if (Chance(0.5f)) PercentOfPups(r, true, 6);
                    else { int d = R(3, 6); FractionOfPups(r, Coprime(d, 2, d - 1), d, R(3, 6)); }
                    break;
            }
            return r;
        }

        static void AddGroups(RescueRound r, int pods, int max)
        {
            r.groupSizes = new int[pods];
            for (int i = 0; i < pods; i++) r.groupSizes[i] = R(1, max);
            r.op = Op.Add;
            r.answer = r.Total;
            var sb = new StringBuilder();
            for (int i = 0; i < pods; i++) { if (i > 0) sb.Append(" + "); sb.Append(r.groupSizes[i]); }
            r.question = sb + " = ?";
            r.solved = sb + " = " + r.answer;
            r.story = L("story_add");
            r.hint = L("hint_rescue_add");
            r.spoken = r.story;
        }

        static void Equal(RescueRound r, int pods, int each, bool showTimes)
        {
            r.op = Op.Multiply;
            r.groupSizes = new int[pods];
            for (int i = 0; i < pods; i++) r.groupSizes[i] = each;
            r.answer = pods * each;
            if (showTimes)
            {
                r.question = pods + " " + TimesSign + " " + each + " = ?";
                r.solved = pods + " " + TimesSign + " " + each + " = " + r.answer;
            }
            else
            {
                var sb = new StringBuilder();
                for (int i = 0; i < pods; i++) { if (i > 0) sb.Append(" + "); sb.Append(each); }
                r.question = sb + " = ?";
                r.solved = sb + " = " + r.answer;
            }
            r.story = F("story_mul", pods, each);
            r.hint = F("hint_rescue_mul", each, SkipList(each, pods));
            r.spoken = r.story;
        }

        static void Share(RescueRound r, int pods, int each)
        {
            r.op = Op.Divide;
            r.groupSizes = new int[pods];
            for (int i = 0; i < pods; i++) r.groupSizes[i] = each;
            r.answer = each;
            int total = pods * each;
            r.question = total + " " + DivSign + " " + pods + " = ?";
            r.solved = total + " " + DivSign + " " + pods + " = " + each;
            r.story = F("story_div", total, pods);
            r.hint = F("hint_rescue_div", pods, total, TimesSign);
            r.spoken = r.story;
        }

        static void FractionOfPups(RescueRound r, int n, int d, int each)
        {
            r.op = Op.FractionOf;
            r.groupSizes = new int[d];
            for (int i = 0; i < d; i++) r.groupSizes[i] = each;
            r.parts = n;
            int total = d * each;
            r.answer = n * each;
            string fr = n + "/" + d;
            r.question = F("of_q", fr, total) + " = ?";
            r.solved = F("of_q", fr, total) + " = " + r.answer;
            r.story = F("story_frac", total, d, n);
            r.hint = F("hint_fracof", total, d, each, DivSign, n);
            r.spoken = r.story;
        }

        static void PercentOfPups(RescueRound r, bool harder, int maxEach)
        {
            // percent as pods: 50 % = 1 of 2, 25 % = 1 of 4, 20 % = 1 of 5, 75 % = 3 of 4, 40 % = 2 of 5, 60 % = 3 of 5
            int[][] opts = harder
                ? new[] { new[] { 75, 3, 4 }, new[] { 40, 2, 5 }, new[] { 60, 3, 5 }, new[] { 25, 1, 4 }, new[] { 20, 1, 5 } }
                : new[] { new[] { 50, 1, 2 }, new[] { 25, 1, 4 }, new[] { 20, 1, 5 }, new[] { 50, 1, 2 } };
            var o = opts[Random.Range(0, opts.Length)];
            int each = R(2, maxEach);
            FractionOfPups(r, o[1], o[2], each);
            int total = o[2] * each;
            string pc = Show(o[0], new NumStyle(Fmt.Percent));
            r.question = F("of_q", pc, total) + " = ?";
            r.solved = F("of_q", pc, total) + " = " + r.answer;
            r.story = F("story_pct", pc, total, o[1] + "/" + o[2]);
            r.spoken = r.story;
            r.hint = F("hint_pct", pc, o[1] + "/" + o[2], total + " " + DivSign + " " + o[2] + (o[1] > 1 ? ", " + TimesSign + " " + o[1] : ""));
        }

        public static List<int> RescueChoices(RescueRound r, int count)
        {
            int ans = r.answer;
            var cands = new List<int> { ans + 1, ans - 1 };
            int g = r.Each;
            switch (r.op)
            {
                case Op.Divide:
                    cands.Add(r.groupSizes.Length); cands.Add(ans + 2); cands.Add(ans - 2);
                    break;
                case Op.FractionOf:
                    cands.Add(g); cands.Add(r.Total - ans); cands.Add(ans + g); cands.Add(ans - g);
                    break;
                default:
                    cands.Add(ans + g); cands.Add(ans - g);
                    if (r.op == Op.Multiply) cands.Add(r.groupSizes.Length + g);
                    break;
            }
            cands.RemoveAll(c => c <= 0);
            return BuildChoices(ans, cands, count, false, 1, NumStyle.Int);
        }

        // =================================================================== helpers

        public static string Dots(int n)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                if (i > 0 && i % 5 == 0) sb.Append(' ');
                sb.Append(Dot);
            }
            return sb.ToString();
        }

        static string CountList(int from, int to, int step)
        {
            var sb = new StringBuilder();
            int guard = 0;
            for (int v = from; step > 0 ? v <= to : v >= to; v += step)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(v);
                if (++guard > 25) break;
            }
            return sb.ToString();
        }

        static string CountListBy(int from, int to, int step)
        {
            var sb = new StringBuilder();
            int guard = 0;
            for (int v = from; step > 0 ? v <= to : v >= to; v += step)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(Group(v));
                if (++guard > 12) break;
            }
            return sb.ToString();
        }

        /// <summary>A numerator between min and max that has no common factor with d (so 2/4 never appears).</summary>
        static int Coprime(int d, int min, int max)
        {
            var ok = new List<int>();
            for (int n = Mathf.Max(1, min); n <= max; n++) if (Gcd(n, d) == 1) ok.Add(n);
            return ok.Count > 0 ? ok[Random.Range(0, ok.Count)] : Mathf.Clamp(min, 1, max);
        }

        static string SkipList(int step, int jumps)
        {
            var sb = new StringBuilder();
            for (int i = 1; i <= jumps && i <= 12; i++)
            {
                if (i > 1) sb.Append(", ");
                sb.Append(step * i);
            }
            return sb.ToString();
        }

        public static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }
    }
}
