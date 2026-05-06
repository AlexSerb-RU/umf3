using System;

namespace umf3;

public delegate double ScalarFunction3D(double x, double y, double z);

public readonly struct HarmonicComponents
{
    public double Us { get; }
    public double Uc { get; }

    public double LaplaceUs { get; }
    public double LaplaceUc { get; }

    public double Fs { get; }
    public double Fc { get; }

    public HarmonicComponents(
        double us,
        double uc,
        double laplaceUs,
        double laplaceUc,
        double fs,
        double fc)
    {
        Us = us;
        Uc = uc;

        LaplaceUs = laplaceUs;
        LaplaceUc = laplaceUc;

        Fs = fs;
        Fc = fc;
    }
}

public sealed class AnalyticalProblem(
    ScalarFunction3D us,
    ScalarFunction3D uc,
    ScalarFunction3D laplaceUs,
    ScalarFunction3D laplaceUc)
{
    private readonly ScalarFunction3D _us = us;
    private readonly ScalarFunction3D _uc = uc;

    private readonly ScalarFunction3D _laplaceUs = laplaceUs;
    private readonly ScalarFunction3D _laplaceUc = laplaceUc;

    public HarmonicComponents Evaluate(
        double x,
        double y,
        double z,
        double lambda,
        double sigma,
        double chi,
        double omega)
    {
        double us = _us(x, y, z);
        double uc = _uc(x, y, z);

        double laplaceUs = _laplaceUs(x, y, z);
        double laplaceUc = _laplaceUc(x, y, z);

        double omega2 = omega * omega;

        double fs =
            -lambda * laplaceUs
            - omega * sigma * uc
            - omega2 * chi * us;

        double fc =
            -lambda * laplaceUc
            + omega * sigma * us
            - omega2 * chi * uc;

        return new HarmonicComponents(
            us,
            uc,
            laplaceUs,
            laplaceUc,
            fs,
            fc);
    }

    public double Us(double x, double y, double z)
    {
        return _us(x, y, z);
    }

    public double Uc(double x, double y, double z)
    {
        return _uc(x, y, z);
    }

    public double LaplaceUs(double x, double y, double z)
    {
        return _laplaceUs(x, y, z);
    }

    public double LaplaceUc(double x, double y, double z)
    {
        return _laplaceUc(x, y, z);
    }

    public double Fs(
        double x,
        double y,
        double z,
        double lambda,
        double sigma,
        double chi,
        double omega)
    {
        return Evaluate(x, y, z, lambda, sigma, chi, omega).Fs;
    }

    public double Fc(
        double x,
        double y,
        double z,
        double lambda,
        double sigma,
        double chi,
        double omega)
    {
        return Evaluate(x, y, z, lambda, sigma, chi, omega).Fc;
    }
}