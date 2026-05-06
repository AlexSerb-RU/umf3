using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace umf3;

public sealed class InputData
{
    [JsonPropertyName("analyticFunction")]
    public AnalyticFunctionKey AnalyticFunction { get; set; }

    [JsonPropertyName("omega")]
    public double Omega { get; set; }

    [JsonPropertyName("subdomains")]
    public List<SubdomainInput> Subdomains { get; set; } = new();

    public void Validate()
    {
        for (int i = 0; i < Subdomains.Count; i++)
        {
            if (Subdomains[i] == null)
                throw new InputDataException(
                    $"Subdomain #{i} is null.");

            Subdomains[i].Validate(i);
        }
    }
}

public sealed class SubdomainInput
{
    /// <summary>
    /// Границы подобласти по x: [x0, x1].
    /// </summary>
    [JsonPropertyName("x")]
    public double[] X { get; set; } = [];

    /// <summary>
    /// Границы подобласти по y: [y0, y1].
    /// </summary>
    [JsonPropertyName("y")]
    public double[] Y { get; set; } = [];

    /// <summary>
    /// Границы подобласти по z: [z0, z1].
    /// </summary>
    [JsonPropertyName("z")]
    public double[] Z { get; set; } = [];

    /// <summary>
    /// Количество разбиений по x, y, z.
    /// Например: [10, 10, 10].
    /// </summary>
    [JsonPropertyName("splits")]
    public int[] Splits { get; set; } = [];

    /// <summary>
    /// Коэффициенты разрядки сетки по x, y, z.
    /// q = 1 — равномерная сетка.
    /// Например: [1.0, 1.0, 1.0].
    /// </summary>
    [JsonPropertyName("q")]
    public double[] Q { get; set; } = [];

    [JsonPropertyName("lambda")]
    public double Lambda { get; set; }

    [JsonPropertyName("sigma")]
    public double Sigma { get; set; }

    [JsonPropertyName("chi")]
    public double Chi { get; set; }

    public Interval XInterval => Interval.FromArray(X, "x");
    public Interval YInterval => Interval.FromArray(Y, "y");
    public Interval ZInterval => Interval.FromArray(Z, "z");

    public int Nx => Splits[0];
    public int Ny => Splits[1];
    public int Nz => Splits[2];

    public double Qx => Q[0];
    public double Qy => Q[1];
    public double Qz => Q[2];

    public void Validate(int index)
    {
        string prefix = $"subdomains[{index}]";

        ValidateInterval(X, $"{prefix}.x");
        ValidateInterval(Y, $"{prefix}.y");
        ValidateInterval(Z, $"{prefix}.z");

        ValidateSplits(Splits, $"{prefix}.splits");
        ValidateQ(Q, $"{prefix}.q");

        if (!IsFinite(Lambda) || Lambda <= 0.0)
            throw new InputDataException(
                $"{prefix}.lambda must be a positive finite number.");

        if (!IsFinite(Sigma) || Sigma <= 0.0)
            throw new InputDataException(
                $"{prefix}.sigma must be a positive finite number.");
        
        if (!IsFinite(Chi) || Chi <= 0.0)
            throw new InputDataException(
                $"{prefix}.chi must be a positive finite number.");
    }

    private static void ValidateInterval(double[] values, string fieldName)
    {
        if (values == null || values.Length != 2)
            throw new InputDataException(
                $"Field '{fieldName}' must contain exactly two numbers: [min, max].");

        if (!IsFinite(values[0]) || !IsFinite(values[1]))
            throw new InputDataException(
                $"Field '{fieldName}' must contain finite numbers.");

        if (values[0] >= values[1])
            throw new InputDataException(
                $"Field '{fieldName}' must satisfy min < max.");
    }

    private static void ValidateSplits(int[] values, string fieldName)
    {
        if (values == null || values.Length != 3)
            throw new InputDataException(
                $"Field '{fieldName}' must contain exactly three integers: [nx, ny, nz].");

        for (int i = 0; i < 3; i++)
        {
            if (values[i] <= 0)
                throw new InputDataException(
                    $"All values in '{fieldName}' must be positive.");
        }
    }

    private static void ValidateQ(double[] values, string fieldName)
    {
        if (values == null || values.Length != 3)
            throw new InputDataException(
                $"Field '{fieldName}' must contain exactly three numbers: [qx, qy, qz].");

        for (int i = 0; i < 3; i++)
        {
            if (!IsFinite(values[i]) || values[i] <= 0.0)
                throw new InputDataException(
                    $"All values in '{fieldName}' must be positive finite numbers.");
        }
    }

    /// <summary>
    /// Проверяет, что число не является NaN или бесконечностью.
    /// </summary>
    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }
}

public readonly struct Interval
{
    public double Min { get; }
    public double Max { get; }

    public double Length => Max - Min;

    public Interval(double min, double max)
    {
        if (min >= max)
            throw new ArgumentException("Interval must satisfy min < max.");

        Min = min;
        Max = max;
    }

    public static Interval FromArray(double[] values, string name)
    {
        if (values == null || values.Length != 2)
            throw new ArgumentException(
                $"Interval '{name}' must contain exactly two values.");

        return new Interval(values[0], values[1]);
    }

    public override string ToString()
    {
        return $"[{Min.ToString(CultureInfo.InvariantCulture)}, {Max.ToString(CultureInfo.InvariantCulture)}]";
    }
}

public readonly struct AnalyticFunctionKey
{
    public string Value { get; }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Value);

    public bool IsNumber => int.TryParse(
        Value,
        NumberStyles.Integer,
        CultureInfo.InvariantCulture,
        out _);

    public int Number
    {
        get
        {
            if (!IsNumber)
                throw new InvalidOperationException(
                    $"Analytic function key '{Value}' is not an integer.");

            return int.Parse(Value, CultureInfo.InvariantCulture);
        }
    }

    public AnalyticFunctionKey(string value)
    {
        Value = value?.Trim() ?? string.Empty;
    }

    public override string ToString()
    {
        return Value;
    }
}

public sealed class AnalyticFunctionKeyJsonConverter
    : JsonConverter<AnalyticFunctionKey>
{
    public override AnalyticFunctionKey Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            int number = reader.GetInt32();

            return new AnalyticFunctionKey(
                number.ToString(CultureInfo.InvariantCulture));
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            string? value = reader.GetString();

            return new AnalyticFunctionKey(value ?? string.Empty);
        }

        throw new JsonException(
            "Analytic function key must be either integer or string.");
    }

    public override void Write(
        Utf8JsonWriter writer,
        AnalyticFunctionKey value,
        JsonSerializerOptions options)
    {
        if (value.IsNumber)
            writer.WriteNumberValue(value.Number);
        else
            writer.WriteStringValue(value.Value);
    }
}

public sealed class InputDataException(string message) : Exception(message)
{
}