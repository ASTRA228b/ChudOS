// SPDX-License-Identifier: GPL-3.0-only
namespace ChudOS.Mods.Preview;
internal static class Arithmetic
{
    internal static double Evaluate(string source)
    {
        if (source.Length > 128)
            throw new FormatException();
        int index = 0;
        double result = Sum(source, ref index);
        Skip(source, ref index);
        if (index != source.Length || double.IsNaN(result) || double.IsInfinity(result))
            throw new FormatException();
        return result;
    }

    private static void Skip(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i]))
            i++;
    }

    private static double Sum(string s, ref int i)
    {
        double v = Product(s, ref i);
        while (true)
        {
            Skip(s, ref i);
            if (i >= s.Length || s[i] != '+' && s[i] != '-')
                return v;
            char op = s[i++];
            double b = Product(s, ref i);
            v = op == '+' ? v + b : v - b;
        }
    }

    private static double Product(string s, ref int i)
    {
        double v = Atom(s, ref i);
        while (true)
        {
            Skip(s, ref i);
            if (i >= s.Length || s[i] != '*' && s[i] != '/')
                return v;
            char op = s[i++];
            double b = Atom(s, ref i);
            v = op == '*' ? v * b : v / b;
        }
    }

    private static double Atom(string s, ref int i)
    {
        Skip(s, ref i);
        if (i >= s.Length)
            throw new FormatException();
        if (s[i] == '+' || s[i] == '-')
        {
            bool negative = s[i++] == '-';
            return Atom(s, ref i) * (negative ? -1 : 1);
        }

        if (s[i] == '(')
        {
            i++;
            double value = Sum(s, ref i);
            Skip(s, ref i);
            if (i >= s.Length || s[i++] != ')')
                throw new FormatException();
            return value;
        }

        int start = i;
        while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.'))
            i++;
        return double.Parse(s.Substring(start, i - start), System.Globalization.CultureInfo.InvariantCulture);
    }
}
