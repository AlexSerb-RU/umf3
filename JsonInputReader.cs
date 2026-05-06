using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace umf3;

public static class JsonInputReader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters =
        {
            new AnalyticFunctionKeyJsonConverter()
        }
    };

    public static InputData Read(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Input file path is empty.", nameof(path));

        if (!File.Exists(path))
            throw new FileNotFoundException("Input JSON file was not found.", path);

        try
        {
            using FileStream stream = File.OpenRead(path);

            InputData? data = JsonSerializer.Deserialize<InputData>(
                stream,
                Options) ?? throw new InputDataException("Input JSON file is empty.");
            data.Validate();

            return data;
        }
        catch (JsonException exception)
        {
            throw new InputDataException(
                $"Invalid JSON format: {exception.Message}");
        }
    }
}