using System;

namespace umf3;

public static class AnalyticalProblemFactory
{
    public static AnalyticalProblem Create(AnalyticFunctionKey key)
    {
        string value = key.Value.Trim().ToLowerInvariant();

        return value switch
        {
            "1" or "linear" => Linear(),

            "2" or "quadratic" => Quadratic(),

            "3" or "trigonometric" => Trigonometric(),

            _ => throw new ArgumentException(
                $"Unknown analytical function: '{key.Value}'.")
        };
    }

    private static AnalyticalProblem Linear()
    {
        return new AnalyticalProblem(
            us: (x, y, z) =>
                x + y + z,

            uc: (x, y, z) =>
                x - y + z,

            laplaceUs: (x, y, z) =>
                0.0,

            laplaceUc: (x, y, z) =>
                0.0);
    }

    private static AnalyticalProblem Quadratic()
    {
        return new AnalyticalProblem(
            us: (x, y, z) =>
                x * x + y * y + z * z,

            uc: (x, y, z) =>
                x * x - y * y + z * z,

            laplaceUs: (x, y, z) =>
                6.0,

            laplaceUc: (x, y, z) =>
                2.0);
    }

    /// <summary>
    /// Тригонометрический тест.
    ///
    /// us = sin(x) cos(y) + z
    ///
    /// us_xx = -sin(x) cos(y)
    /// us_yy = -sin(x) cos(y)
    /// us_zz = 0
    ///
    /// delta_us = -2 sin(x) cos(y)
    ///
    /// uc = cos(x) sin(z) + y
    ///
    /// uc_xx = -cos(x) sin(z)
    /// uc_yy = 0
    /// uc_zz = -cos(x) sin(z)
    ///
    /// delta_uc = -2 cos(x) sin(z)
    /// </summary>
    private static AnalyticalProblem Trigonometric()
    {
        return new AnalyticalProblem(
            us: (x, y, z) =>
                Math.Sin(x) * Math.Cos(y) + z,

            uc: (x, y, z) =>
                Math.Cos(x) * Math.Sin(z) + y,

            laplaceUs: (x, y, z) =>
                -2.0 * Math.Sin(x) * Math.Cos(y),

            laplaceUc: (x, y, z) =>
                -2.0 * Math.Cos(x) * Math.Sin(z));
    }
}