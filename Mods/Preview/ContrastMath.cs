// SPDX-License-Identifier: GPL-3.0-only
namespace ChudOS.Mods.Preview;
internal static class ContrastMath
{
    private static double Linear(double value) => value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
    internal static double Ratio(double r1, double g1, double b1, double r2, double g2, double b2)
    {
        double a = .2126 * Linear(r1) + .7152 * Linear(g1) + .0722 * Linear(b1), b = .2126 * Linear(r2) + .7152 * Linear(g2) + .0722 * Linear(b2);
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }
}
