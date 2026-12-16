using System.Text.Json;
using System.Text.Json.Nodes;
using LinearRegression;

namespace RegressionTest;

/// <summary>
///     <see cref="RegressionPvalue.ToJson" /> / <see cref="RegressionPvalue.FromJson" />.
///     A round trip restores the stored points, ids and curve, and therefore the residuals and the
///     derived statistics. Points in the JSON are the linearized <c>DataPoints</c>, not the raw inputs.
/// </summary>
public class RegressionPvalueJsonTests
{
    private static readonly List<(double x, double y)> Tiny5 = [(1, 2), (2, 4), (3, 5), (4, 4), (5, 5)];

    // Positive x and y, so every built-in curve is in domain. Same set as CurveFitTests.Small.
    private static readonly List<(double x, double y)> Small =
        [(1, 2.1), (2, 3.9), (3, 6.2), (4, 7.8), (5, 10.5), (6, 11.9)];

    private static readonly List<(double x, double y)> Census =
    [
        (1890, 62947714), (1900, 75994575), (1910, 91972266), (1920, 105710620), (1930, 122775046),
        (1940, 131669275), (1950, 150697361), (1960, 179323175), (1970, 203235298)
    ];

    [Fact]
    public void ToJson_WritesSchemaVersionCurvePointsIds_InThatOrder_AndNoDerivedStatistics()
    {
        var r = new RegressionPvalue(new List<(string id, double x, double y)>
        {
            ("a", 1, 2), ("b", 2, 4), ("c", 3, 5)
        });

        var json = r.ToJson();
        Assert.Contains('\n', json); // indented, same as StackedRegressionResult

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(["schemaVersion", "curve", "points", "ids"], Names(doc.RootElement));
        Assert.Equal(1, RegressionPvalue.CurrentSchemaVersion);
        Assert.Equal(RegressionPvalue.CurrentSchemaVersion, doc.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("curve").ValueKind);
        Assert.Equal("linear", doc.RootElement.GetProperty("curve").GetString());

        var points = doc.RootElement.GetProperty("points");
        Assert.Equal(3, points.GetArrayLength());
        Assert.Equal(["x", "y"], Names(points[0]));
        Assert.Equal(1, points[0].GetProperty("x").GetDouble());
        Assert.Equal(2, points[0].GetProperty("y").GetDouble());
        Assert.Equal(JsonValueKind.Number, points[0].GetProperty("y").ValueKind);

        var ids = doc.RootElement.GetProperty("ids");
        Assert.Equal(JsonValueKind.Array, ids.ValueKind);
        Assert.Equal(["a", "b", "c"], ids.EnumerateArray().Select(e => e.GetString()).ToArray());

        Assert.False(doc.RootElement.TryGetProperty("slope", out _));
        Assert.False(doc.RootElement.TryGetProperty("intercept", out _));
        Assert.False(doc.RootElement.TryGetProperty("pValue", out _));
        Assert.False(doc.RootElement.TryGetProperty("rSquared", out _));
        Assert.False(doc.RootElement.TryGetProperty("SchemaVersion", out _));
    }

    [Fact]
    public void ToJson_WithoutIds_WritesIdsNull()
    {
        using var doc = JsonDocument.Parse(new RegressionPvalue(Tiny5).ToJson());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("ids").ValueKind);
        Assert.Equal(JsonValueKind.Array, doc.RootElement.GetProperty("points").ValueKind);
        Assert.Empty(RegressionPvalue.FromJson(new RegressionPvalue(Tiny5).ToJson()).IdPoints);
    }

    [Theory]
    [InlineData(CurveFit.Linear)]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void RoundTrip_BuiltInCurve_RestoresPointsIdsCurveAndStatistics(CurveFit curve)
    {
        var plain = new RegressionPvalue(Small, curve);
        using (var doc = JsonDocument.Parse(plain.ToJson()))
        {
            Assert.Equal(curve.ToString().ToLowerInvariant(), doc.RootElement.GetProperty("curve").GetString());
            Assert.Equal(Small.Count, doc.RootElement.GetProperty("points").GetArrayLength());
        }

        AssertSame(plain, RegressionPvalue.FromJson(plain.ToJson()));

        var tagged = Small.Select((p, i) => ($"id{i}", p.x, p.y)).ToList();
        var withIds = new RegressionPvalue(tagged, curve);
        var back = RegressionPvalue.FromJson(withIds.ToJson());
        AssertSame(withIds, back);
        Assert.Equal(tagged.Select(p => p.Item1).ToArray(), back.IdPoints.ToArray());
    }

    [Fact]
    public void ToJson_Exponential_WritesLinearizedY_NotTheRawY()
    {
        var raw = new List<(double x, double y)> { (1, 2), (2, 4), (3, 8) };
        var r = new RegressionPvalue(raw, CurveFit.Exponential);
        using var doc = JsonDocument.Parse(r.ToJson());
        var points = doc.RootElement.GetProperty("points");
        Assert.Equal("exponential", doc.RootElement.GetProperty("curve").GetString());
        Assert.Equal(1, points[0].GetProperty("x").GetDouble());
        Assert.Equal(Math.Log(2), points[0].GetProperty("y").GetDouble());
        Assert.Equal(Math.Log(4), points[1].GetProperty("y").GetDouble());
        Assert.Equal(Math.Log(8), points[2].GetProperty("y").GetDouble());

        var back = RegressionPvalue.FromJson(r.ToJson());
        Assert.Equal(Math.Log(2), back.DataPoints.ElementAt(0).y); // not ln(ln 2)
        AssertSame(r, back);
    }

    [Fact]
    public void RoundTrip_CensusExponential_MatchesExactly() =>
        AssertSame(
            new RegressionPvalue(Census, CurveFit.Exponential),
            RegressionPvalue.FromJson(new RegressionPvalue(Census, CurveFit.Exponential).ToJson()));

    [Fact]
    public void RoundTrip_Linear_NegativeZeroAndLargeX()
    {
        var data = new List<(double x, double y)>
        {
            (-2, 1), (0, 0.5), (3, -1), (4, 2), (1e9 + 1, 2), (1e9 + 2, 4), (1e9 + 3, 5)
        };
        AssertSame(new RegressionPvalue(data), RegressionPvalue.FromJson(new RegressionPvalue(data).ToJson()));
    }

    [Theory]
    [InlineData(CurveFit.Linear)]
    [InlineData(CurveFit.Exponential)]
    [InlineData(CurveFit.Power)]
    [InlineData(CurveFit.Logarithmic)]
    public void RoundTrip_EmptyBuiltInCurve(CurveFit curve)
    {
        var r = new RegressionPvalue(curve);
        using var doc = JsonDocument.Parse(r.ToJson());
        Assert.Equal(0, doc.RootElement.GetProperty("points").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("ids").ValueKind);
        Assert.Equal(curve.ToString().ToLowerInvariant(), doc.RootElement.GetProperty("curve").GetString());

        var back = RegressionPvalue.FromJson(r.ToJson());
        AssertSame(r, back);

        // The installed curve still applies to points added after a round trip.
        back.Add(2, 4);
        var fresh = new RegressionPvalue([(2, 4.0)], curve);
        AssertSame(fresh, back);
    }

    [Fact]
    public void RoundTrip_OnePoint_AndTwoPoints()
    {
        AssertSame(new RegressionPvalue([(1, 2)]), RegressionPvalue.FromJson(new RegressionPvalue([(1, 2)]).ToJson()));
        var two = new RegressionPvalue([(1, 2), (3, 5)]);
        var back = RegressionPvalue.FromJson(two.ToJson());
        AssertSame(two, back);
        Assert.Equal(0, back.RootMeanSquareError);
        Assert.True(double.IsNaN(back.ResidualStandardError));
        Assert.True(double.IsNaN(back.PValue));
    }

    [Fact]
    public void RoundTrip_AllXEqual_WithIds_AndAllYEqual_AndPerfectFit()
    {
        var flatX = new RegressionPvalue(new List<(string id, double x, double y)>
        {
            ("a", 2, 1), ("b", 2, 3), ("c", 2, 5)
        });
        AssertSame(flatX, RegressionPvalue.FromJson(flatX.ToJson()));
        Assert.True(double.IsNaN(flatX.Slope));

        var flatY = new RegressionPvalue([(1, 4.0), (2, 4), (3, 4), (4, 4)]);
        AssertSame(flatY, RegressionPvalue.FromJson(flatY.ToJson()));
        Assert.Equal(0, flatY.Slope);
        Assert.True(double.IsNaN(flatY.PValue));
        Assert.True(double.IsNaN(flatY.RSquared));

        var perfect = new RegressionPvalue([(1, 3.0), (2, 5), (3, 7), (4, 9)]);
        var back = RegressionPvalue.FromJson(perfect.ToJson());
        AssertSame(perfect, back);
        Assert.Equal(0, back.PValue);
        Assert.Equal(0, back.ResidualStandardError);
        Assert.Equal(1, back.AdjustedRSquared);
    }

    [Fact]
    public void RoundTrip_NaNData_WritesNull_AndReadsNaN()
    {
        var r = new RegressionPvalue([(1, 2), (2, double.NaN), (3, 5), (4, 6)]);
        using var doc = JsonDocument.Parse(r.ToJson());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("points")[1].GetProperty("y").ValueKind);
        Assert.Equal(JsonValueKind.Number, doc.RootElement.GetProperty("points")[0].GetProperty("y").ValueKind);

        var back = RegressionPvalue.FromJson(r.ToJson());
        Assert.True(double.IsNaN(back.DataPoints.ElementAt(1).y));
        AssertSame(r, back);
        Assert.True(double.IsNaN(back.Slope));
        Assert.True(double.IsNaN(back.PValue));
        Assert.True(double.IsNaN(back.ResidualStandardError));
    }

    [Fact]
    public void RoundTrip_Infinity_IsWrittenAsNull_AndReadBackAsNaN()
    {
        var r = new RegressionPvalue([(1, 2), (double.PositiveInfinity, 3), (4, double.NegativeInfinity)]);
        using var doc = JsonDocument.Parse(r.ToJson());
        var points = doc.RootElement.GetProperty("points");
        Assert.Equal(JsonValueKind.Null, points[1].GetProperty("x").ValueKind);
        Assert.Equal(JsonValueKind.Null, points[2].GetProperty("y").ValueKind);

        var back = RegressionPvalue.FromJson(r.ToJson());
        Assert.Equal(1, back.DataPoints.ElementAt(0).x);
        Assert.Equal(2, back.DataPoints.ElementAt(0).y);
        Assert.True(double.IsNaN(back.DataPoints.ElementAt(1).x));
        Assert.True(double.IsNaN(back.DataPoints.ElementAt(2).y));
        Assert.Equal(CurveFit.Linear, back.Curve);

        // ±∞ and NaN are the same JSON null, so the stored coordinates are not preserved.
        // Statistics that infinity made NaN are still NaN.
        double[] values =
        [
            r.Slope, back.Slope, r.YIntercept, back.YIntercept, r.RSquared, back.RSquared,
            r.PValue, back.PValue, r.InterceptPValue, back.InterceptPValue,
            r.SlopeStandardError, back.SlopeStandardError,
            r.InterceptStandardError, back.InterceptStandardError,
            r.ResidualStandardError, back.ResidualStandardError,
            r.RootMeanSquareError, back.RootMeanSquareError,
            r.AdjustedRSquared, back.AdjustedRSquared
        ];
        Assert.All(values, v => Assert.True(double.IsNaN(v)));
        Assert.Equal(r.Residuals().Count, back.Residuals().Count);
        Assert.True(double.IsPositiveInfinity(r.Residuals()[1].X));
        Assert.True(double.IsNaN(back.Residuals()[1].X));
        Assert.True(double.IsNaN(r.Residuals()[1].Fit));
        Assert.True(double.IsNaN(back.Residuals()[1].Residual));
    }

    [Fact]
    public void RoundTrip_ExponentialOutsideDomain_KeepsNaNPointAndCurve()
    {
        var r = new RegressionPvalue([(1, 2), (2, -1), (3, 4), (4, 8)], CurveFit.Exponential);
        Assert.True(double.IsNaN(r.DataPoints.ElementAt(1).y));
        Assert.True(double.IsNaN(r.PValue));
        var back = RegressionPvalue.FromJson(r.ToJson());
        Assert.Equal(CurveFit.Exponential, back.Curve);
        AssertSame(r, back);
    }

    [Fact]
    public void RoundTrip_AfterDec_MatchesTheReducedPointSet()
    {
        var r = new RegressionPvalue(Tiny5);
        r.Dec(3, 5);
        AssertSame(r, RegressionPvalue.FromJson(r.ToJson()));
    }

    [Fact]
    public void RoundTrip_Exponential_AddAndDecRawPoints_MatchAFreshFit()
    {
        var copy = RegressionPvalue.FromJson(new RegressionPvalue(Small, CurveFit.Exponential).ToJson());
        copy.Add(7, 14.2);
        AssertSame(new RegressionPvalue(Small.Append((7, 14.2)).ToList(), CurveFit.Exponential), copy);

        copy.Dec(1, 2.1);
        var remaining = Small.Skip(1).Append((7, 14.2)).ToList();
        // Dec subtracts from the raw sums, so Σy can differ by 1 ulp from a fresh sum of the
        // remaining points. The streaming statistics, points and curve still match.
        AssertSame(new RegressionPvalue(remaining, CurveFit.Exponential), copy, rawSums: false);
    }

    [Fact]
    public void RoundTrip_IdsBackfilledWhenAnIdIsAddedLater_AndDuplicateAndEscapedIds()
    {
        var r = new RegressionPvalue([(1, 2.0), (2, 3), (3, 4)]);
        r.Add("tail", 4, 5);
        Assert.Equal(["", "", "", "tail"], r.IdPoints.ToArray());
        AssertSame(r, RegressionPvalue.FromJson(r.ToJson()));

        var tagged = new RegressionPvalue(new List<(string id, double x, double y)>
        {
            ("a\"b", 1, 2), ("a\"b", 2, 3), ("λ", 3, 5), ("", 4, 4)
        });
        var back = RegressionPvalue.FromJson(tagged.ToJson());
        AssertSame(tagged, back);
        Assert.Equal(["a\"b", "a\"b", "λ", ""], back.IdPoints.ToArray());
    }

    [Fact]
    public void FromJson_RebuildsSumsFromTheStoredPoints_NotFromADirectSumOverride()
    {
        var r = new RegressionPvalue(Tiny5);
        var slope = r.Slope;
        r.Sx = 0; // drops the streaming state; the raw-sum formulas then disagree with the points
        Assert.False(slope.Equals(r.Slope));

        var back = RegressionPvalue.FromJson(r.ToJson());
        AssertSame(new RegressionPvalue(Tiny5), back);
        AssertDouble(slope, back.Slope, "slope");
    }

    [Fact]
    public void FromJson_QValueInstance_ComesBackAsRegressionPvalue()
    {
        var q = new RegressionQValue(Tiny5);
        var back = RegressionPvalue.FromJson(q.ToJson());
        Assert.IsType<RegressionPvalue>(back);
        AssertSame(q, back);
    }

    [Fact]
    public void FromJson_MissingKeys_MeanLinearEmptyOrZero_AndUnknownKeysAreIgnored()
    {
        AssertSame(new RegressionPvalue(), RegressionPvalue.FromJson("{}"));
        AssertSame(new RegressionPvalue(), RegressionPvalue.FromJson("""{"points":null,"ids":null}"""));

        var logEmpty = RegressionPvalue.FromJson("""{"curve":"logarithmic","points":null}""");
        AssertSame(new RegressionPvalue(CurveFit.Logarithmic), logEmpty);

        // Absent x or y is the System.Text.Json default, 0. JSON written by ToJson always has both keys.
        var missing = RegressionPvalue.FromJson("""
            {"points":[{"y":4},{"x":2},{"x":3,"y":6}]}
            """);
        AssertSame(new RegressionPvalue([(0, 4.0), (2, 0), (3, 6)]), missing);

        var withNote = RegressionPvalue.FromJson("""
            {
              "schemaVersion": 1,
              "note": "ignored",
              "points": [ {"x": 1, "y": 2, "z": 9}, {"x": 2, "y": 4}, {"x": 3, "y": 5} ],
              "extra": true
            }
            """);
        AssertSame(new RegressionPvalue([(1, 2.0), (2, 4), (3, 5)]), withNote);
    }

    [Fact]
    public void FromJson_NullCoordinateIsNaN_AndNullIdIsEmpty()
    {
        var nan = RegressionPvalue.FromJson("""
            {"points":[{"x":1,"y":null},{"x":2,"y":4},{"x":3,"y":6}]}
            """);
        AssertSame(new RegressionPvalue([(1, double.NaN), (2, 4.0), (3, 6)]), nan);

        var ids = RegressionPvalue.FromJson("""
            {"points":[{"x":1,"y":2},{"x":2,"y":3},{"x":3,"y":4}],"ids":[null,"b","c"]}
            """);
        Assert.Equal(["", "b", "c"], ids.IdPoints.ToArray());
        AssertSame(new RegressionPvalue(new List<(string id, double x, double y)>
        {
            ("", 1, 2), ("b", 2, 3), ("c", 3, 4)
        }), ids);
    }

    [Fact]
    public void FromJson_DoesNotRequireSchemaVersion_AndToJsonWritesTheCurrentOne()
    {
        var node = JsonNode.Parse(new RegressionPvalue(Tiny5).ToJson())!;
        node.AsObject().Remove("schemaVersion");
        AssertSame(new RegressionPvalue(Tiny5), RegressionPvalue.FromJson(node.ToJsonString()));

        node = JsonNode.Parse(new RegressionPvalue(Tiny5).ToJson())!;
        node["schemaVersion"] = 99;
        var back = RegressionPvalue.FromJson(node.ToJsonString());
        AssertSame(new RegressionPvalue(Tiny5), back);
        using var doc = JsonDocument.Parse(back.ToJson());
        Assert.Equal(1, doc.RootElement.GetProperty("schemaVersion").GetInt32());
    }

    [Fact]
    public void FromJson_AcceptsAnyCurveCasing_IntegerValues_AndCaseInsensitiveNames()
    {
        var exponential = new RegressionPvalue(Small, CurveFit.Exponential);
        var json = exponential.ToJson();
        Assert.Contains("\"curve\": \"exponential\"", json);
        AssertSame(exponential, RegressionPvalue.FromJson(json.Replace("\"curve\": \"exponential\"", "\"curve\": \"Exponential\"")));
        AssertSame(exponential, RegressionPvalue.FromJson(json.Replace("\"curve\": \"exponential\"", "\"curve\": \"EXPONENTIAL\"")));

        var fromNames = RegressionPvalue.FromJson("""
            {"SchemaVersion":1,"Curve":"Power","Points":[{"X":1,"Y":2},{"X":2,"Y":4},{"X":3,"Y":8}],"Ids":null}
            """);
        Assert.Equal(CurveFit.Power, fromNames.Curve);
        Assert.Equal([(1.0, 2.0), (2.0, 4.0), (3.0, 8.0)], fromNames.DataPoints.ToArray());
        var linear = new RegressionPvalue([(1, 2.0), (2, 4), (3, 8)]);
        AssertDouble(linear.Slope, fromNames.Slope, "slope");
        Assert.False(linear.PredictY(2).Equals(fromNames.PredictY(2)));

        // Integer 2 is CurveFit.Power. The numbers are stored coordinates, not raw inputs to transform again.
        var fromInt = RegressionPvalue.FromJson("""
            {"curve":2,"points":[{"x":1,"y":2},{"x":2,"y":4},{"x":3,"y":8}]}
            """);
        Assert.Equal(CurveFit.Power, fromInt.Curve);
        Assert.Equal([(1.0, 2.0), (2.0, 4.0), (3.0, 8.0)], fromInt.DataPoints.ToArray());
        AssertDouble(new RegressionPvalue([(1, 2.0), (2, 4), (3, 8)]).Slope, fromInt.Slope, "slope");
    }

    [Fact]
    public void FromJson_EmptyIdsArray_WithNoPoints_MeansNoIds()
    {
        var back = RegressionPvalue.FromJson("""{"points":[],"ids":[]}""");
        AssertSame(new RegressionPvalue(), back);
        Assert.Empty(back.IdPoints);
    }

    [Fact]
    public void FromJson_IdsLengthMustMatchPoints()
    {
        var ex = Assert.Throws<JsonException>(() => RegressionPvalue.FromJson("""
            {"points":[{"x":1,"y":2},{"x":2,"y":3},{"x":3,"y":4}],"ids":["only-one"]}
            """));
        Assert.Contains("ids has 1", ex.Message);
        Assert.Contains("points has 3", ex.Message);

        Assert.Throws<JsonException>(() => RegressionPvalue.FromJson("""
            {"points":[{"x":1,"y":2},{"x":2,"y":3},{"x":3,"y":4}],"ids":[]}
            """));
    }

    [Fact]
    public void FromJson_NullArgument_ThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => RegressionPvalue.FromJson(null!));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"curve\":")]
    [InlineData("{\"schemaVersion\":\"1\"}")]
    [InlineData("{\"curve\":null}")]
    [InlineData("{\"points\":{\"x\":1}}")]
    [InlineData("{\"points\":[null]}")]
    [InlineData("{\"points\":[{\"x\":\"1\",\"y\":2}]}")]
    [InlineData("{\"points\":[{\"x\":1,\"y\":2}],\"ids\":\"a\"}")]
    public void FromJson_InvalidJson_ThrowsJsonException(string json) =>
        Assert.Throws<JsonException>(() => RegressionPvalue.FromJson(json));

    [Fact]
    public void FromJson_JsonNullDocument_SaysSo()
    {
        var ex = Assert.Throws<JsonException>(() => RegressionPvalue.FromJson("null"));
        Assert.Contains("null", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomCurve_CannotBeWrittenOrRead()
    {
        var custom = new CurveTransform(x: null, y: v => v > 0 ? Math.Log(v) : double.NaN, inverseY: Math.Exp);
        var r = new RegressionPvalue([(1, 2.0), (2, 4), (3, 8), (4, 16)], custom);
        Assert.Equal(CurveFit.Custom, r.Curve);
        var write = Assert.Throws<InvalidOperationException>(() => r.ToJson());
        Assert.Contains("custom", write.Message, StringComparison.OrdinalIgnoreCase);

        var read = Assert.Throws<JsonException>(() => RegressionPvalue.FromJson("""{"curve":"custom"}"""));
        Assert.Contains("custom", read.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<JsonException>(() => RegressionPvalue.FromJson("""{"curve":4}"""));
        Assert.Throws<JsonException>(() => RegressionPvalue.FromJson("""{"curve":"quadratic"}"""));
        Assert.Throws<JsonException>(() => RegressionPvalue.FromJson("""{"curve":99}"""));
    }

    private static void AssertSame(RegressionPvalue expected, RegressionPvalue actual, bool rawSums = true)
    {
        Assert.Equal(expected.Curve, actual.Curve);
        Assert.Equal(expected.N, actual.N);
        AssertPoints(expected, actual);

        AssertDouble(expected.Slope, actual.Slope, "Slope");
        AssertDouble(expected.YIntercept, actual.YIntercept, "YIntercept");
        AssertDouble(expected.RSquared, actual.RSquared, "RSquared");
        AssertDouble(expected.PValue, actual.PValue, "PValue");
        AssertDouble(expected.InterceptPValue, actual.InterceptPValue, "InterceptPValue");
        AssertDouble(expected.SlopeStandardError, actual.SlopeStandardError, "SlopeStandardError");
        AssertDouble(expected.InterceptStandardError, actual.InterceptStandardError, "InterceptStandardError");
        AssertDouble(expected.ResidualStandardError, actual.ResidualStandardError, "ResidualStandardError");
        AssertDouble(expected.RootMeanSquareError, actual.RootMeanSquareError, "RootMeanSquareError");
        AssertDouble(expected.AdjustedRSquared, actual.AdjustedRSquared, "AdjustedRSquared");
        AssertDouble(expected.CurveB, actual.CurveB, "CurveB");
        AssertDouble(expected.PredictY(2), actual.PredictY(2), "PredictY(2)");

        AssertPair(expected.ConfidenceInterval(), actual.ConfidenceInterval(), "ConfidenceInterval");
        AssertPair(expected.InterceptConfidenceInterval(), actual.InterceptConfidenceInterval(), "InterceptConfidenceInterval");
        AssertTriple(expected.MeanResponseInterval(2), actual.MeanResponseInterval(2), "MeanResponseInterval");
        AssertTriple(expected.PredictionInterval(2), actual.PredictionInterval(2), "PredictionInterval");
        AssertTriple(expected.CurveMeanResponseInterval(2), actual.CurveMeanResponseInterval(2), "CurveMeanResponseInterval");
        AssertTriple(expected.CurvePredictionInterval(2), actual.CurvePredictionInterval(2), "CurvePredictionInterval");
        AssertPair(expected.MarginOfError(), actual.MarginOfError(), "MarginOfError");

        Assert.Equal(expected.Residuals(), actual.Residuals());
        Assert.Equal(expected.CurveResiduals(), actual.CurveResiduals());

        if (rawSums)
        {
            AssertDouble(expected.Sx, actual.Sx, "Sx");
            AssertDouble(expected.Sy, actual.Sy, "Sy");
            AssertDouble(expected.Sx2, actual.Sx2, "Sx2");
            AssertDouble(expected.Sy2, actual.Sy2, "Sy2");
            AssertDouble(expected.Sxy, actual.Sxy, "Sxy");
        }

        AssertDouble(expected.MinX, actual.MinX, "MinX");
        AssertDouble(expected.MaxX, actual.MaxX, "MaxX");
        AssertDouble(expected.MinY, actual.MinY, "MinY");
        AssertDouble(expected.MaxY, actual.MaxY, "MaxY");
    }

    private static void AssertPoints(RegressionPvalue expected, RegressionPvalue actual)
    {
        var e = expected.DataPoints.ToList();
        var a = actual.DataPoints.ToList();
        Assert.Equal(e.Count, a.Count);
        for (var i = 0; i < e.Count; i++)
        {
            AssertDouble(e[i].x, a[i].x, $"point[{i}].x");
            AssertDouble(e[i].y, a[i].y, $"point[{i}].y");
        }

        Assert.Equal(expected.IdPoints.ToArray(), actual.IdPoints.ToArray());
    }

    private static void AssertDouble(double expected, double actual, string name) =>
        Assert.True(expected.Equals(actual), $"{name}: expected {expected:R}, got {actual:R}");

    private static void AssertPair((double, double) expected, (double, double) actual, string name)
    {
        AssertDouble(expected.Item1, actual.Item1, name + "[0]");
        AssertDouble(expected.Item2, actual.Item2, name + "[1]");
    }

    private static void AssertTriple((double, double, double) expected, (double, double, double) actual, string name)
    {
        AssertDouble(expected.Item1, actual.Item1, name + "[0]");
        AssertDouble(expected.Item2, actual.Item2, name + "[1]");
        AssertDouble(expected.Item3, actual.Item3, name + "[2]");
    }

    private static string[] Names(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).ToArray();
}
