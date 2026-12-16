using System.Text.Json;
using System.Text.Json.Serialization;

namespace LinearRegression;

/// <summary>
///     Writes non-finite doubles as JSON null, and reads JSON null as <see cref="double.NaN" />.
///     ±∞ also become null, so a round-trip cannot distinguish infinity from NaN.
///     Shared by <see cref="StackedRegressionResult.ToJson" /> and <see cref="RegressionPvalue.ToJson" />.
/// </summary>
internal sealed class NonFiniteAsNullConverter : JsonConverter<double>
{
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return double.NaN;
        return reader.GetDouble();
    }

    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
    {
        if (double.IsFinite(value))
            writer.WriteNumberValue(value);
        else
            writer.WriteNullValue();
    }
}
