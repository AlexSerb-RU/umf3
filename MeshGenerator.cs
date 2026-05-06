using System;
using System.Collections.Generic;
using System.Linq;
using umf3;

namespace umf3;

public sealed class MeshGenerator
{
    private const double Eps = 1e-12;

    private readonly Dictionary<NodeKey, int> _nodeIds = new();
    private readonly HashSet<ElementKey> _elementKeys = new();

    public Mesh Generate(MeshInput input)
    {
        if (input.Subdomains.Count == 0)
            throw new ArgumentException("At least one subdomain must be specified.");

        var mesh = new Mesh();

        foreach (var subdomain in input.Subdomains)
        {
            ValidateSubdomain(subdomain);

            double[] xs = GenerateAxis(subdomain.X0, subdomain.X1, subdomain.Nx, subdomain.Qx);
            double[] ys = GenerateAxis(subdomain.Y0, subdomain.Y1, subdomain.Ny, subdomain.Qy);
            double[] zs = GenerateAxis(subdomain.Z0, subdomain.Z1, subdomain.Nz, subdomain.Qz);

            int[,,] localNodeIds = new int[
                subdomain.Nx + 1,
                subdomain.Ny + 1,
                subdomain.Nz + 1];

            for (int k = 0; k <= subdomain.Nz; k++)
            {
                for (int j = 0; j <= subdomain.Ny; j++)
                {
                    for (int i = 0; i <= subdomain.Nx; i++)
                    {
                        int nodeId = GetOrCreateNode(mesh, xs[i], ys[j], zs[k]);
                        localNodeIds[i, j, k] = nodeId;
                    }
                }
            }

            for (int k = 0; k < subdomain.Nz; k++)
            {
                for (int j = 0; j < subdomain.Ny; j++)
                {
                    for (int i = 0; i < subdomain.Nx; i++)
                    {
                        int n0 = localNodeIds[i, j, k];
                        int n1 = localNodeIds[i + 1, j, k];
                        int n2 = localNodeIds[i + 1, j + 1, k];
                        int n3 = localNodeIds[i, j + 1, k];

                        int n4 = localNodeIds[i, j, k + 1];
                        int n5 = localNodeIds[i + 1, j, k + 1];
                        int n6 = localNodeIds[i + 1, j + 1, k + 1];
                        int n7 = localNodeIds[i, j + 1, k + 1];

                        int[] nodeIds =
                        {
                            n0, n1, n2, n3,
                            n4, n5, n6, n7
                        };

                        var elementKey = new ElementKey(nodeIds);

                        if (_elementKeys.Contains(elementKey))
                        {
                            continue;
                        }

                        _elementKeys.Add(elementKey);

                        int elementId = mesh.Elements.Count;

                        var element = new HexElement(
                            elementId,
                            nodeIds,
                            subdomain.Lambda,
                            subdomain.Gamma);

                        mesh.Elements.Add(element);

                        AddBoundaryFacesIfNeeded(
                            mesh,
                            element,
                            i,
                            j,
                            k,
                            subdomain);
                    }
                }
            }
        }

        return mesh;
    }

    private static void ValidateSubdomain(SubdomainInput s)
    {
        if (s.X1 <= s.X0)
            throw new ArgumentException("X1 must be greater than X0.");

        if (s.Y1 <= s.Y0)
            throw new ArgumentException("Y1 must be greater than Y0.");

        if (s.Z1 <= s.Z0)
            throw new ArgumentException("Z1 must be greater than Z0.");

        if (s.Nx <= 0)
            throw new ArgumentException("Nx must be positive.");

        if (s.Ny <= 0)
            throw new ArgumentException("Ny must be positive.");

        if (s.Nz <= 0)
            throw new ArgumentException("Nz must be positive.");

        if (s.Qx <= 0.0)
            throw new ArgumentException("Qx must be positive.");

        if (s.Qy <= 0.0)
            throw new ArgumentException("Qy must be positive.");

        if (s.Qz <= 0.0)
            throw new ArgumentException("Qz must be positive.");
    }

    private static double[] GenerateAxis(
        double start,
        double end,
        int intervals,
        double q)
    {
        double[] coordinates = new double[intervals + 1];
        coordinates[0] = start;
        coordinates[intervals] = end;

        double length = end - start;

        if (Math.Abs(q - 1.0) < Eps)
        {
            double h = length / intervals;

            for (int i = 1; i < intervals; i++)
            {
                coordinates[i] = start + i * h;
            }

            return coordinates;
        }

        double h0 = length * (q - 1.0) / (Math.Pow(q, intervals) - 1.0);

        double current = start;

        for (int i = 1; i < intervals; i++)
        {
            current += h0 * Math.Pow(q, i - 1);
            coordinates[i] = current;
        }

        return coordinates;
    }

    private int GetOrCreateNode(Mesh mesh, double x, double y, double z)
    {
        var key = new NodeKey(x, y, z);

        if (_nodeIds.TryGetValue(key, out int existingId))
        {
            return existingId;
        }

        int id = mesh.Nodes.Count;
        var node = new Node(id, x, y, z);

        mesh.Nodes.Add(node);
        _nodeIds[key] = id;

        return id;
    }

    private static void AddBoundaryFacesIfNeeded(
        Mesh mesh,
        HexElement element,
        int i,
        int j,
        int k,
        SubdomainInput s)
    {
        int[] n = element.NodeIds;

        if (i == 0)
        {
            mesh.BoundaryFaces.Add(new BoundaryFace(
                element.Id,
                new[] { n[0], n[3], n[7], n[4] },
                BoundaryType.XMin));
        }

        if (i == s.Nx - 1)
        {
            mesh.BoundaryFaces.Add(new BoundaryFace(
                element.Id,
                new[] { n[1], n[2], n[6], n[5] },
                BoundaryType.XMax));
        }

        if (j == 0)
        {
            mesh.BoundaryFaces.Add(new BoundaryFace(
                element.Id,
                new[] { n[0], n[1], n[5], n[4] },
                BoundaryType.YMin));
        }

        if (j == s.Ny - 1)
        {
            mesh.BoundaryFaces.Add(new BoundaryFace(
                element.Id,
                new[] { n[3], n[2], n[6], n[7] },
                BoundaryType.YMax));
        }

        if (k == 0)
        {
            mesh.BoundaryFaces.Add(new BoundaryFace(
                element.Id,
                new[] { n[0], n[1], n[2], n[3] },
                BoundaryType.ZMin));
        }

        if (k == s.Nz - 1)
        {
            mesh.BoundaryFaces.Add(new BoundaryFace(
                element.Id,
                new[] { n[4], n[5], n[6], n[7] },
                BoundaryType.ZMax));
        }
    }

    private readonly struct NodeKey : IEquatable<NodeKey>
    {
        private const double Scale = 1e12;

        private readonly long _x;
        private readonly long _y;
        private readonly long _z;

        public NodeKey(double x, double y, double z)
        {
            _x = Quantize(x);
            _y = Quantize(y);
            _z = Quantize(z);
        }

        private static long Quantize(double value)
        {
            return (long)Math.Round(value * Scale);
        }

        public bool Equals(NodeKey other)
        {
            return _x == other._x &&
                   _y == other._y &&
                   _z == other._z;
        }

        public override bool Equals(object? obj)
        {
            return obj is NodeKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_x, _y, _z);
        }
    }

    private readonly struct ElementKey : IEquatable<ElementKey>
    {
        private readonly int _n0;
        private readonly int _n1;
        private readonly int _n2;
        private readonly int _n3;
        private readonly int _n4;
        private readonly int _n5;
        private readonly int _n6;
        private readonly int _n7;

        public ElementKey(int[] nodeIds)
        {
            int[] sorted = nodeIds.OrderBy(id => id).ToArray();

            _n0 = sorted[0];
            _n1 = sorted[1];
            _n2 = sorted[2];
            _n3 = sorted[3];
            _n4 = sorted[4];
            _n5 = sorted[5];
            _n6 = sorted[6];
            _n7 = sorted[7];
        }

        public bool Equals(ElementKey other)
        {
            return _n0 == other._n0 &&
                   _n1 == other._n1 &&
                   _n2 == other._n2 &&
                   _n3 == other._n3 &&
                   _n4 == other._n4 &&
                   _n5 == other._n5 &&
                   _n6 == other._n6 &&
                   _n7 == other._n7;
        }

        public override bool Equals(object? obj)
        {
            return obj is ElementKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_n0, _n1, _n2, _n3, _n4, _n5, _n6, _n7);
        }
    }
}