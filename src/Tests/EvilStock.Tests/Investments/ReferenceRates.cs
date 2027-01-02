namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// Every money-weighted rate that solves a period's flows, found independently of the application: a scan of ln(1 + R)
/// over −99.99 % to 100 000 % and a bisection of each change of sign.
/// </summary>
internal static class ReferenceRates
{
    private const int Steps = 2000;

    public static IReadOnlyList<double> Solve(decimal startValue, IReadOnlyList<ReferenceFlow> flows, int length, decimal endValue)
    {
        var amounts = flows.Select(static flow => (double)flow.Amount).Prepend((double)startValue).ToArray();
        var shares = flows.Select(flow => (length - flow.Time) / (double)length).Prepend(1).ToArray();
        var end = (double)endValue;

        double Excess(double log)
        {
            var grown = -end;

            for (var flow = 0; flow < amounts.Length; flow++)
                grown += amounts[flow] * Math.Exp(log * shares[flow]);

            return grown;
        }

        var lowest = Math.Log(1 - 0.9999);
        var step = (Math.Log(1001) - lowest) / Steps;
        List<double> rates = [];

        for (var index = 0; index < Steps; index++)
        {
            var (low, high) = (lowest + (index * step), lowest + ((index + 1) * step));
            var negative = Excess(low) < 0;

            if (negative == (Excess(high) < 0))
                continue;

            for (var iteration = 0; iteration < 100; iteration++)
            {
                var middle = (low + high) / 2;

                if ((Excess(middle) < 0) == negative)
                    low = middle;
                else
                    high = middle;
            }

            rates.Add(double.ExpM1((low + high) / 2));
        }

        return rates;
    }
}
