using System;
using System.Collections.Generic;
using System.Linq;

namespace umf3;

public readonly struct MatrixEntry
{
    public readonly int Row;
    public readonly int Column;
    public readonly double Value;

    public MatrixEntry(int row, int column, double value)
    {
        Row = row;
        Column = column;
        Value = value;
    }
}

/// <summary>
/// Разреженный строчный формат хранения
///
/// Хранение:
/// RowPtr[i]..RowPtr[i + 1] - диапазон ненулевых элементов i-й строки.
/// Columns[k] - номер столбца k-го элемента.
/// Values[k] - значение k-го элемента.
/// </summary>
public sealed class SparseRowMatrix
{
    public int Size { get; }

    public int[] RowPtr { get; }

    public int[] Columns { get; }

    public double[] Values { get; }

    public int NonZeros => Values.Length;

    public SparseRowMatrix(
        int size,
        int[] rowPtr,
        int[] columns,
        double[] values,
        bool copyArrays = true)
    {
        if (size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));

        if (rowPtr == null)
            throw new ArgumentNullException(nameof(rowPtr));

        if (columns == null)
            throw new ArgumentNullException(nameof(columns));

        if (values == null)
            throw new ArgumentNullException(nameof(values));

        if (rowPtr.Length != size + 1)
            throw new ArgumentException("RowPtr length must be Size + 1.");

        if (columns.Length != values.Length)
            throw new ArgumentException("Columns and Values must have the same length.");

        if (rowPtr[0] != 0)
            throw new ArgumentException("RowPtr[0] must be 0.");

        if (rowPtr[size] != values.Length)
            throw new ArgumentException("RowPtr[Size] must be equal to Values.Length.");

        for (int i = 0; i < size; i++)
        {
            if (rowPtr[i] > rowPtr[i + 1])
                throw new ArgumentException("RowPtr must be nondecreasing.");

            int previousColumn = -1;

            for (int k = rowPtr[i]; k < rowPtr[i + 1]; k++)
            {
                int column = columns[k];

                if (column < 0 || column >= size)
                    throw new ArgumentException("Column index is out of range.");

                if (column <= previousColumn)
                    throw new ArgumentException(
                        "Column indices inside every CSR row must be strictly increasing.");

                previousColumn = column;
            }
        }

        Size = size;

        RowPtr = copyArrays ? (int[])rowPtr.Clone() : rowPtr;
        Columns = copyArrays ? (int[])columns.Clone() : columns;
        Values = copyArrays ? (double[])values.Clone() : values;
    }

    /// <summary>
    /// Создает CSR-матрицу из набора элементов.
    /// Повторяющиеся элементы с одинаковыми индексами суммируются.
    /// </summary>
    public static SparseRowMatrix FromEntries(
        int size,
        IEnumerable<MatrixEntry> entries,
        double dropTolerance = 0.0)
    {
        if (entries == null)
            throw new ArgumentNullException(nameof(entries));

        if (size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));

        if (dropTolerance < 0.0)
            throw new ArgumentOutOfRangeException(nameof(dropTolerance));

        var accumulator = new Dictionary<(int Row, int Column), double>();

        foreach (MatrixEntry entry in entries)
        {
            if (entry.Row < 0 || entry.Row >= size)
                throw new ArgumentOutOfRangeException(nameof(entry.Row));

            if (entry.Column < 0 || entry.Column >= size)
                throw new ArgumentOutOfRangeException(nameof(entry.Column));

            if (Math.Abs(entry.Value) <= dropTolerance)
                continue;

            var key = (entry.Row, entry.Column);

            if (accumulator.TryGetValue(key, out double oldValue))
                accumulator[key] = oldValue + entry.Value;
            else
                accumulator.Add(key, entry.Value);
        }

        List<MatrixEntry> ordered = accumulator
            .Where(pair => Math.Abs(pair.Value) > dropTolerance)
            .Select(pair => new MatrixEntry(
                pair.Key.Row,
                pair.Key.Column,
                pair.Value))
            .OrderBy(entry => entry.Row)
            .ThenBy(entry => entry.Column)
            .ToList();

        int[] rowPtr = new int[size + 1];

        foreach (MatrixEntry entry in ordered)
            rowPtr[entry.Row + 1]++;

        for (int i = 1; i <= size; i++)
            rowPtr[i] += rowPtr[i - 1];

        int[] columns = new int[ordered.Count];
        double[] values = new double[ordered.Count];

        int[] cursor = (int[])rowPtr.Clone();

        foreach (MatrixEntry entry in ordered)
        {
            int position = cursor[entry.Row]++;

            columns[position] = entry.Column;
            values[position] = entry.Value;
        }

        return new SparseRowMatrix(
            size,
            rowPtr,
            columns,
            values,
            copyArrays: false);
    }

    public double Get(int row, int column)
    {
        CheckIndex(row);
        CheckIndex(column);

        int start = RowPtr[row];
        int count = RowPtr[row + 1] - RowPtr[row];

        int position = Array.BinarySearch(
            Columns,
            start,
            count,
            column);

        return position >= 0 ? Values[position] : 0.0;
    }

    public double[] Multiply(double[] x)
    {
        if (x == null)
            throw new ArgumentNullException(nameof(x));

        if (x.Length != Size)
            throw new ArgumentException("Vector length must be equal to matrix size.");

        double[] result = new double[Size];

        for (int i = 0; i < Size; i++)
        {
            double sum = 0.0;

            for (int k = RowPtr[i]; k < RowPtr[i + 1]; k++)
                sum += Values[k] * x[Columns[k]];

            result[i] = sum;
        }

        return result;
    }

    public IEnumerable<MatrixEntry> EnumerateNonZeros()
    {
        for (int i = 0; i < Size; i++)
        {
            for (int k = RowPtr[i]; k < RowPtr[i + 1]; k++)
            {
                yield return new MatrixEntry(
                    i,
                    Columns[k],
                    Values[k]);
            }
        }
    }

    private void CheckIndex(int index)
    {
        if (index < 0 || index >= Size)
            throw new ArgumentOutOfRangeException(nameof(index));
    }
}

/// <summary>
/// Сборщик разреженной матрицы.
/// Добавление локальных вкладов конечных элементов в глобальную матрицу.
/// </summary>
public sealed class SparseRowBuilder
{
    private readonly int _size;
    private readonly Dictionary<(int Row, int Column), double> _entries = new();

    public SparseRowBuilder(int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

        _size = size;
    }

    public void Add(int row, int column, double value)
    {
        CheckIndex(row);
        CheckIndex(column);

        if (value == 0.0)
            return;

        var key = (row, column);

        if (_entries.TryGetValue(key, out double oldValue))
            _entries[key] = oldValue + value;
        else
            _entries.Add(key, value);
    }

    /// <summary>
    /// Добавление локальной матрицы конечного элемента в глобальную матрицу.
    /// globalNodes[a] - глобальный номер a-го локального узла.
    /// localMatrix[a,b] - локальный вклад.
    /// </summary>
    public void AddLocalMatrix(int[] globalNodes, double[,] localMatrix)
    {
        int localSize = globalNodes.Length;

        if (localMatrix.GetLength(0) != localSize ||
            localMatrix.GetLength(1) != localSize)
        {
            throw new ArgumentException(
                "Local matrix dimensions must be equal to globalNodes.Length.");
        }

        for (int i = 0; i < localSize; i++)
        {
            int globalI = globalNodes[i];
            CheckIndex(globalI);

            for (int j = 0; j < localSize; j++)
            {
                int globalJ = globalNodes[j];
                CheckIndex(globalJ);

                Add(globalI, globalJ, localMatrix[i, j]);
            }
        }
    }

    public SparseRowMatrix ToSparseRowMatrix(double dropTolerance = 0.0)
    {
        var entries = _entries.Select(pair =>
            new MatrixEntry(
                pair.Key.Row,
                pair.Key.Column,
                pair.Value));

        return SparseRowMatrix.FromEntries(
            _size,
            entries,
            dropTolerance);
    }

    private void CheckIndex(int index)
    {
        if (index < 0 || index >= _size)
            throw new ArgumentOutOfRangeException(nameof(index));
    }
}

/// <summary>
/// Несимметричный профильный формат.
///
/// Используется общий портрет для нижнего и верхнего треугольников.
///
/// Для строки i:
/// profileLength = Ig[i + 1] - Ig[i]
/// firstColumn = i - profileLength
///
/// Тогда для j от firstColumn до i - 1:
/// Lower[Ig[i] + j - firstColumn] хранит A[i,j]
/// Upper[Ig[i] + j - firstColumn] хранит A[j,i]
///
/// Диагональ хранится отдельно в Di.
/// </summary>
public sealed class NonSymmetricProfileMatrix
{
    public int Size { get; }

    /// <summary>
    /// Указатели на начало профиля каждой строки.
    /// Длина Size + 1.
    /// </summary>
    public int[] Ig { get; }

    /// <summary>
    /// Диагональ матрицы.
    /// </summary>
    public double[] Di { get; }

    /// <summary>
    /// Нижний треугольник.
    /// </summary>
    public double[] Lower { get; }

    /// <summary>
    /// Верхний треугольник.
    /// </summary>
    public double[] Upper { get; }

    public int ProfileSize => Lower.Length;

    public NonSymmetricProfileMatrix(
        int size,
        int[] ig,
        double[] di,
        double[] lower,
        double[] upper,
        bool copyArrays = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

        if (ig.Length != size + 1)
            throw new ArgumentException("Ig length must be Size + 1.");

        if (di.Length != size)
            throw new ArgumentException("Di length must be Size.");

        if (lower.Length != upper.Length)
            throw new ArgumentException("Lower and Upper must have the same length.");

        if (ig[0] != 0)
            throw new ArgumentException("Ig[0] must be 0.");

        if (ig[size] != lower.Length)
            throw new ArgumentException("Ig[Size] must be equal to profile arrays length.");

        for (int i = 0; i < size; i++)
        {
            if (ig[i] > ig[i + 1])
                throw new ArgumentException("Ig must be nondecreasing.");

            int profileLength = ig[i + 1] - ig[i];

            if (profileLength > i)
                throw new ArgumentException("Profile length for row i cannot be greater than i.");
        }

        Size = size;

        Ig = copyArrays ? (int[])ig.Clone() : ig;
        Di = copyArrays ? (double[])di.Clone() : di;
        Lower = copyArrays ? (double[])lower.Clone() : lower;
        Upper = copyArrays ? (double[])upper.Clone() : upper;
    }

    /// <summary>
    /// Конвертер CSR -> несимметричный профильный формат.
    ///
    /// Важный момент:
    /// профиль строится по объединенному портрету нижнего и верхнего треугольников.
    /// Если есть A[i,j] или A[j,i], где i > j, в профиль попадает пара позиций:
    /// Lower для A[i,j] и Upper для A[j,i].
    /// </summary>
    public static NonSymmetricProfileMatrix FromSparseRow(
        SparseRowMatrix sparse,
        double dropTolerance = 0.0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(dropTolerance, 0.0);

        int n = sparse.Size;

        int[] firstColumnInProfile = new int[n];

        for (int i = 0; i < n; i++)
            firstColumnInProfile[i] = i;

        // Первый проход: строим портрет.
        foreach (MatrixEntry entry in sparse.EnumerateNonZeros())
        {
            if (Math.Abs(entry.Value) <= dropTolerance)
                continue;

            int row = entry.Row;
            int column = entry.Column;

            if (row == column)
                continue;

            if (row > column)
            {
                // A[row, column] лежит в нижнем треугольнике строки row.
                firstColumnInProfile[row] =
                    Math.Min(firstColumnInProfile[row], column);
            }
            else
            {
                // A[row, column] лежит в верхнем треугольнике.
                // В профильном формате Upper хранится в строке column,
                // на позиции пары (column, row).
                firstColumnInProfile[column] =
                    Math.Min(firstColumnInProfile[column], row);
            }
        }

        int[] ig = new int[n + 1];
        ig[0] = 0;

        for (int i = 1; i <= n; i++)
        {
            int row = i - 1;
            int profileLength = row - firstColumnInProfile[row];

            ig[i] = ig[i - 1] + profileLength;
        }

        double[] di = new double[n];
        double[] lower = new double[ig[n]];
        double[] upper = new double[ig[n]];

        // Второй проход: раскладываем значения.
        foreach (MatrixEntry entry in sparse.EnumerateNonZeros())
        {
            if (Math.Abs(entry.Value) <= dropTolerance)
                continue;

            int row = entry.Row;
            int column = entry.Column;
            double value = entry.Value;

            if (row == column)
            {
                di[row] = value;
            }
            else if (row > column)
            {
                int position = GetProfilePosition(
                    ig,
                    rowGreater: row,
                    columnLess: column);

                lower[position] = value;
            }
            else
            {
                int position = GetProfilePosition(
                    ig,
                    rowGreater: column,
                    columnLess: row);

                upper[position] = value;
            }
        }

        return new NonSymmetricProfileMatrix(
            n,
            ig,
            di,
            lower,
            upper,
            copyArrays: false);
    }

    public double Get(int row, int column)
    {
        CheckIndex(row);
        CheckIndex(column);

        if (row == column)
            return Di[row];

        if (row > column)
        {
            int position = TryGetProfilePosition(
                rowGreater: row,
                columnLess: column);

            return position >= 0 ? Lower[position] : 0.0;
        }
        else
        {
            int position = TryGetProfilePosition(
                rowGreater: column,
                columnLess: row);

            return position >= 0 ? Upper[position] : 0.0;
        }
    }

    public double[] Multiply(double[] x)
    {
        if (x == null)
            throw new ArgumentNullException(nameof(x));

        if (x.Length != Size)
            throw new ArgumentException("Vector length must be equal to matrix size.");

        double[] result = new double[Size];

        for (int i = 0; i < Size; i++)
            result[i] += Di[i] * x[i];

        for (int i = 1; i < Size; i++)
        {
            int start = Ig[i];
            int end = Ig[i + 1];

            int profileLength = end - start;
            int firstColumn = i - profileLength;

            for (int k = start; k < end; k++)
            {
                int j = firstColumn + (k - start);

                double aij = Lower[k]; // A[i,j]
                double aji = Upper[k]; // A[j,i]

                result[i] += aij * x[j];
                result[j] += aji * x[i];
            }
        }

        return result;
    }

    /// <summary>
    /// Обратная конвертация в CSR.
    /// Удобно для тестирования.
    /// </summary>
    public SparseRowMatrix ToSparseRow(double dropTolerance = 0.0)
    {
        if (dropTolerance < 0.0)
            throw new ArgumentOutOfRangeException(nameof(dropTolerance));

        var entries = new List<MatrixEntry>();

        for (int i = 0; i < Size; i++)
        {
            if (Math.Abs(Di[i]) > dropTolerance)
                entries.Add(new MatrixEntry(i, i, Di[i]));
        }

        for (int i = 1; i < Size; i++)
        {
            int start = Ig[i];
            int end = Ig[i + 1];

            int profileLength = end - start;
            int firstColumn = i - profileLength;

            for (int k = start; k < end; k++)
            {
                int j = firstColumn + (k - start);

                if (Math.Abs(Lower[k]) > dropTolerance)
                    entries.Add(new MatrixEntry(i, j, Lower[k]));

                if (Math.Abs(Upper[k]) > dropTolerance)
                    entries.Add(new MatrixEntry(j, i, Upper[k]));
            }
        }

        return SparseRowMatrix.FromEntries(Size, entries, dropTolerance);
    }

    private static int GetProfilePosition(
        int[] ig,
        int rowGreater,
        int columnLess)
    {
        int start = ig[rowGreater];
        int end = ig[rowGreater + 1];

        int profileLength = end - start;
        int firstColumn = rowGreater - profileLength;

        if (columnLess < firstColumn || columnLess >= rowGreater)
        {
            throw new InvalidOperationException(
                "Requested element is outside of the matrix profile.");
        }

        return start + columnLess - firstColumn;
    }

    private int TryGetProfilePosition(
        int rowGreater,
        int columnLess)
    {
        int start = Ig[rowGreater];
        int end = Ig[rowGreater + 1];

        int profileLength = end - start;
        int firstColumn = rowGreater - profileLength;

        if (columnLess < firstColumn || columnLess >= rowGreater)
            return -1;

        return start + columnLess - firstColumn;
    }

    private void CheckIndex(int index)
    {
        if (index < 0 || index >= Size)
            throw new ArgumentOutOfRangeException(nameof(index));
    }
}