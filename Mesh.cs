using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace umf3;

public sealed class Mesh
{
    public List<Node> Nodes { get; } = new();
    public List<HexElement> Elements { get; } = new();
    public List<BoundaryFace> BoundaryFaces { get; } = new();
}

public sealed class Node
{
    public int Id { get; }
    public double X { get; }
    public double Y { get; }
    public double Z { get; }

    public Node(int id, double x, double y, double z)
    {
        Id = id;
        X = x;
        Y = y;
        Z = z;
    }
}

public sealed class HexElement
{
    public int Id { get; }

    /// <summary>
    /// Индексы 8 узлов элемента.
    /// Порядок:
    /// 0: (i,   j,   k)
    /// 1: (i+1, j,   k)
    /// 2: (i+1, j+1, k)
    /// 3: (i,   j+1, k)
    /// 4: (i,   j,   k+1)
    /// 5: (i+1, j,   k+1)
    /// 6: (i+1, j+1, k+1)
    /// 7: (i,   j+1, k+1)
    /// </summary>
    public int[] NodeIds { get; }

    public double Lambda { get; }
    public double Gamma { get; }

    public HexElement(
        int id,
        int[] nodeIds,
        double lambda,
        double gamma)
    {
        if (nodeIds.Length != 8)
            throw new ArgumentException("Hex element must contain exactly 8 nodes.");

        Id = id;
        NodeIds = nodeIds;
        Lambda = lambda;
        Gamma = gamma;
    }
}

public sealed class BoundaryFace
{
    public int ElementId { get; }

    /// <summary>
    /// 4 узла грани.
    /// </summary>
    public int[] NodeIds { get; }

    public BoundaryType Type { get; }

    public BoundaryFace(int elementId, int[] nodeIds, BoundaryType type)
    {
        if (nodeIds.Length != 4)
            throw new ArgumentException("Boundary face must contain exactly 4 nodes.");

        ElementId = elementId;
        NodeIds = nodeIds;
        Type = type;
    }
}

public enum BoundaryType
{
    XMin,
    XMax,
    YMin,
    YMax,
    ZMin,
    ZMax
}