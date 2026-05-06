namespace umf3;

public sealed class MeshInput
{
    public List<SubdomainInput> Subdomains { get; set; } = new();
}

public sealed class SubdomainInput
{
    public double X0 { get; set; }
    public double X1 { get; set; }

    public double Y0 { get; set; }
    public double Y1 { get; set; }

    public double Z0 { get; set; }
    public double Z1 { get; set; }

    public int Nx { get; set; }
    public int Ny { get; set; }
    public int Nz { get; set; }

    public double Qx { get; set; } = 1.0;
    public double Qy { get; set; } = 1.0;
    public double Qz { get; set; } = 1.0;

    public double Lambda { get; set; }
    public double Gamma { get; set; }
}