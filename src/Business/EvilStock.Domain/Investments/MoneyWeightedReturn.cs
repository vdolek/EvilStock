namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The money-weighted return of a period.
/// </summary>
public static class MoneyWeightedReturn
{
    /// <summary>
    /// The rate over the whole period of <paramref name="length"/> days at which the start value and the flows, each for
    /// the rest of the period from its day's offset, grow into the end value; found by bisection, <see langword="null"/>
    /// where no rate between −100 % and 100 000 % solves them.
    /// </summary>
    public static double? Rate(decimal startValue, IReadOnlyList<DayFlow> flows, int length, decimal endValue)
    {
        if (startValue == 0 && flows.Count == 0)
            return null;

        var startAmount = (double)startValue;
        var endAmount = (double)endValue;
        var amounts = flows.Select(static flow => (double)flow.Amount).ToArray();
        var exponents = flows.Select(flow => (length - flow.Offset) / (double)length).ToArray();

        double Excess(double rate)
        {
            var grown = startAmount * (1 + rate);

            for (var flow = 0; flow < amounts.Length; flow++)
                grown += amounts[flow] * Math.Pow(1 + rate, exponents[flow]);

            return grown - endAmount;
        }

        var low = -0.9999;
        var high = 1000d;
        var lowExcess = Excess(low);
        var highExcess = Excess(high);

        if (double.IsNaN(lowExcess) || double.IsNaN(highExcess) || Math.Sign(lowExcess) == Math.Sign(highExcess))
            return null;

        var lowSign = Math.Sign(lowExcess);

        for (var iteration = 0; iteration < 200; iteration++)
        {
            var middle = (low + high) / 2;

            if (Math.Sign(Excess(middle)) == lowSign)
                low = middle;
            else
                high = middle;
        }

        return (low + high) / 2;
    }
}
