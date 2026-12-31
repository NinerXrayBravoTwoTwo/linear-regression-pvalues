namespace LinearRegression;

// Running sum of ln|T'(y)|, updated from raw y on Add/Dec. Ordinary double addition is enough:
// each term is O(ln|y|). A poison flag keeps a later finite Add from hiding an earlier bad term.
public partial class Regression
{
    private double _jacobianSum;
    private bool _jacobianValid;

    /// <summary>
    ///     Σ ln|T′(yᵢ)| over the points currently in the fit. NaN when a term was non-finite, DerivY
    ///     was missing, a raw sum was assigned, or the fit was built from sums of a y-transform.
    /// </summary>
    internal double JacobianSum => _jacobianValid ? _jacobianSum : double.NaN;

    private void AddJacobian(double rawY)
    {
        if (!_jacobianValid)
            return;
        var term = JacobianTerm(rawY);
        if (!double.IsFinite(term))
        {
            PoisonJacobian();
            return;
        }

        _jacobianSum += term;
    }

    private void RemoveJacobian(double rawY)
    {
        if (!_jacobianValid)
            return;
        var term = JacobianTerm(rawY);
        if (!double.IsFinite(term))
        {
            PoisonJacobian();
            return;
        }

        _jacobianSum -= term;
    }

    private double JacobianTerm(double rawY)
    {
        var deriv = _transform.DerivY;
        if (deriv is null || !double.IsFinite(rawY))
            return double.NaN;
        var d = deriv(rawY);
        if (!double.IsFinite(d) || d == 0)
            return double.NaN;
        var term = Math.Log(Math.Abs(d));
        return double.IsFinite(term) ? term : double.NaN;
    }

    private void MergeJacobian(Regression a, Regression b)
    {
        if (!a._jacobianValid || !b._jacobianValid)
        {
            PoisonJacobian();
            return;
        }

        _jacobianSum = a._jacobianSum + b._jacobianSum;
        _jacobianValid = double.IsFinite(_jacobianSum);
        if (!_jacobianValid)
            _jacobianSum = double.NaN;
    }

    private void PoisonJacobian()
    {
        _jacobianValid = false;
        _jacobianSum = double.NaN;
    }

    private void ResetJacobian()
    {
        _jacobianSum = 0;
        _jacobianValid = true;
    }

    /// <summary>
    ///     Replace the Jacobian sum after a rebuild that no longer has the original running total.
    ///     A non-finite value poisons the sum.
    /// </summary>
    internal void SetJacobianSum(double sum)
    {
        if (!double.IsFinite(sum))
        {
            PoisonJacobian();
            return;
        }

        _jacobianSum = sum;
        _jacobianValid = true;
    }

    /// <summary>
    ///     Sums-only fits have no original y. Identity y keeps Jacobian 0; a y-transform leaves ℓ NaN.
    /// </summary>
    internal void SetJacobianForSumsOnly()
    {
        if (_transform.TransformsY)
            PoisonJacobian();
        else
            ResetJacobian();
    }
}
