namespace LinearRegression;

// Keep DataPoints / IdPoints and the NaN/Inf flags in step with Add and Dec, and recompute min/max
// after Dec when the removed value was an extreme. See docs/MATH.md.
public partial class RegressionPvalue
{
    /// <summary>
    ///     Add a data point. With a curve fit, pass the raw x and y; the transform is applied before the sums
    ///     and <see cref="DataPoints" /> are updated (the stored coordinates are the linearized values).
    ///     When <see cref="IdPoints" /> is already in use, an empty id is appended so the two lists stay aligned;
    ///     use <see cref="Add(string, double, double)" /> to supply an id. O(1) amortized.
    ///     A sums-only fit has no points; this throws rather than attaching one point to sums that already
    ///     describe a different count.
    /// </summary>
    /// <exception cref="InvalidOperationException">This instance was built from sums (<see cref="FromSums(double, double, double, double, double, double, CurveFit, double?, double?, double?, double?)" />).</exception>
    /// <param name="x">X value of data (raw, when a curve is in use).</param>
    /// <param name="y">Y value of data (raw, when a curve is in use).</param>
    public override void Add(double x, double y)
    {
        ThrowIfSumsOnly();
        if (IsOutOfDomain(x, y))
        {
            ExcludedPointCount++;
            return;
        }

        var stored = StoredForm(x, y);
        base.Add(x, y);
        _dataPoints.Add(stored);
        if (_idPoints.Count > 0)
            _idPoints.Add("");
        if (double.IsNaN(stored.x) || double.IsNaN(stored.y))
            IsDataContainsNan = true;
        if (double.IsInfinity(stored.x) || double.IsInfinity(stored.y))
            IsDataContainsInf = true;
        InvalidatePValue();
    }

    /// <summary>
    ///     Add a data point with an id, kept in the same order as <see cref="DataPoints" />. If this instance
    ///     had points but no ids yet, the existing points are given empty ids so the lists stay the same length.
    /// </summary>
    /// <param name="id">Id for this point. Null is stored as an empty string. Ids need not be unique.</param>
    /// <param name="x">X value of data (raw, when a curve is in use).</param>
    /// <param name="y">Y value of data (raw, when a curve is in use).</param>
    public void Add(string id, double x, double y)
    {
        ThrowIfSumsOnly();
        if (IsOutOfDomain(x, y))
        {
            ExcludedPointCount++;
            return;
        }

        if (_idPoints.Count == 0 && _dataPoints.Count > 0)
            for (var i = 0; i < _dataPoints.Count; i++)
                _idPoints.Add("");
        Add(x, y);
        if (_idPoints.Count == 0)
            _idPoints.Add(id ?? "");
        else
            _idPoints[^1] = id ?? "";
    }

    /// <summary>
    ///     Constructor path for an (id, x, y) point. A null id is stored as null (the list constructors
    ///     always did). A dropped point contributes neither a coordinate nor an id.
    /// </summary>
    private void AddWithId(string? id, double x, double y)
    {
        if (IsOutOfDomain(x, y))
        {
            ExcludedPointCount++;
            return;
        }

        var hadIds = _idPoints.Count > 0;
        var hadPoints = _dataPoints.Count > 0;
        if (!hadIds && hadPoints)
            for (var i = 0; i < _dataPoints.Count; i++)
                _idPoints.Add("");

        Add(x, y);
        if (!hadIds && !hadPoints)
            _idPoints.Add(id!);
        else
            _idPoints[^1] = id!;
    }

    private bool IsOutOfDomain(double x, double y)
    {
        if (_outOfDomain != OutOfDomainPoints.Drop)
            return false;
        var (tx, ty) = StoredForm(x, y);
        return !double.IsFinite(tx) || !double.IsFinite(ty);
    }

    /// <summary>
    ///     Remove one matching occurrence of a previously added point. With a curve fit, pass the same raw x and y
    ///     that were added; the match is against the stored (linearized) coordinates. If several stored points are
    ///     equal, the first one is removed, and its id is removed from <see cref="IdPoints" /> when ids are in use.
    /// </summary>
    /// <param name="x">Previous X value of data (raw, when a curve is in use).</param>
    /// <param name="y">Previous Y value of data (raw, when a curve is in use).</param>
    /// <remarks>
    ///     If no stored point matches, this is a no-op: the sums, <see cref="DataPoints" /> and
    ///     <see cref="IdPoints" /> are left unchanged, and nothing is thrown. That keeps the stored points and the
    ///     sums from silently diverging (a <see cref="Regression"/> with no stored points still subtracts, as
    ///     before). After a removal that was an extreme value, min and max are rescanned from the remaining points;
    ///     an empty instance has the same min/max sentinels as <see cref="Regression()" />.
    ///     A sums-only fit has no points to match; this throws <see cref="InvalidOperationException" />.
    /// </remarks>
    public override void Dec(double x, double y)
    {
        ThrowIfSumsOnly();
        var stored = StoredForm(x, y);
        var i = IndexOfPoint(stored.x, stored.y);
        if (i < 0)
            return;
        RemoveAt(i, x, y);
    }

    /// <summary>
    ///     Remove the first stored point that matches both <paramref name="id" /> and the (transformed) coordinates.
    ///     If <see cref="IdPoints" /> is empty or no such point exists, this is a no-op.
    /// </summary>
    /// <param name="id">Id to match. Null is treated as an empty string.</param>
    /// <param name="x">Previous X value of data (raw, when a curve is in use).</param>
    /// <param name="y">Previous Y value of data (raw, when a curve is in use).</param>
    public void Dec(string id, double x, double y)
    {
        ThrowIfSumsOnly();
        if (_idPoints.Count == 0)
            return;
        var stored = StoredForm(x, y);
        var want = id ?? "";
        for (var i = 0; i < _dataPoints.Count; i++)
        {
            var (px, py) = _dataPoints[i];
            if (i < _idPoints.Count && _idPoints[i] == want && SameValue(px, stored.x) && SameValue(py, stored.y))
            {
                RemoveAt(i, x, y);
                return;
            }
        }
    }

    private void RemoveAt(int i, double rawX, double rawY)
    {
        var stored = _dataPoints[i];
        base.Dec(rawX, rawY);
        _dataPoints.RemoveAt(i);
        if (_idPoints.Count > 0)
            _idPoints.RemoveAt(i);
        if (IsDataContainsNan && (double.IsNaN(stored.x) || double.IsNaN(stored.y)))
            IsDataContainsNan = _dataPoints.Any(p => double.IsNaN(p.x) || double.IsNaN(p.y));
        if (IsDataContainsInf && (double.IsInfinity(stored.x) || double.IsInfinity(stored.y)))
            IsDataContainsInf = _dataPoints.Any(p => double.IsInfinity(p.x) || double.IsInfinity(p.y));
        // Adding NaN or ∞ poisons the running sums (x + NaN is NaN, and cannot be undone by subtraction).
        // Once no non-finite points remain, rebuild the sums from the stored points so the instance
        // matches a fresh one built from the same set.
        if ((!double.IsFinite(stored.x) || !double.IsFinite(stored.y))
            && !IsDataContainsNan && !IsDataContainsInf)
        {
            CopySumsFrom(new Regression(_dataPoints));
            RebuildJacobianFromStoredPoints();
        }
        else
            RefreshMinMaxIfNeeded(stored.x, stored.y);
        InvalidatePValue();
    }

    private (double x, double y) StoredForm(double x, double y) =>
        Transform.IsIdentity ? (x, y) : Transform.Apply(x, y);

    private int IndexOfPoint(double x, double y)
    {
        for (var i = 0; i < _dataPoints.Count; i++)
        {
            var (px, py) = _dataPoints[i];
            if (SameValue(px, x) && SameValue(py, y))
                return i;
        }
        return -1;
    }

    private static bool SameValue(double a, double b) => a == b || (double.IsNaN(a) && double.IsNaN(b));

    private void RefreshMinMaxIfNeeded(double x, double y)
    {
        if (_dataPoints.Count == 0
            || !double.IsFinite(x) || !double.IsFinite(y)
            || double.IsNaN(MinX) || double.IsNaN(MaxX) || double.IsNaN(MinY) || double.IsNaN(MaxY)
            || x == MinX || x == MaxX || y == MinY || y == MaxY)
            RefreshMinMax();
    }

    private void RefreshMinMax()
    {
        if (_dataPoints.Count == 0)
        {
            MinX = double.MaxValue;
            MinY = double.MaxValue;
            MaxX = double.MinValue;
            MaxY = double.MinValue;
            return;
        }

        var minX = double.MaxValue;
        var minY = double.MaxValue;
        var maxX = double.MinValue;
        var maxY = double.MinValue;
        foreach (var (x, y) in _dataPoints)
        {
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        MinX = minX;
        MaxX = maxX;
        MinY = minY;
        MaxY = maxY;
    }

    private void InvalidatePValue() => _isSavedPvalue = false;

    private void ThrowIfSumsOnly()
    {
        if (!_sumsOnly)
            return;
        throw new InvalidOperationException(
            "This regression was built from sums and has no points to add or remove.");
    }
}
