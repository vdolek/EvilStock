namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Converts amounts to korunas at the chosen rate kind; notes the currencies it converted and those without a rate.
/// </summary>
public sealed class TaxConverter(TaxRates rates, TaxRateKind kind, int year)
{
    private readonly HashSet<Guid> used = [];

    public HashSet<Guid> Missing { get; } = [];

    /// <summary>
    /// Whether an amount of the report's year with a daily rate took it because the year has no uniform rate.
    /// </summary>
    public bool Fallback { get; private set; }

    /// <summary>
    /// The amount in korunas at the rate of the day or of its year; a year without a uniform rate takes the daily one.
    /// Zero without any rate.
    /// </summary>
    public decimal Czk(TaxAmount amount, DateOnly day)
    {
        return this.CzkOrNone(amount, day) ?? 0;
    }

    /// <summary>
    /// The amount in korunas as <see cref="Czk"/> converts it; none without any rate.
    /// </summary>
    public decimal? CzkOrNone(TaxAmount amount, DateOnly day)
    {
        return this.CzkOrNone(amount, day, rateKind: null);
    }

    /// <summary>
    /// The amount in korunas at <paramref name="rateKind"/>, the report's without it; an earlier year decides the one
    /// of the cost of its shares.
    /// </summary>
    public decimal? CzkOrNone(TaxAmount amount, DateOnly day, TaxRateKind? rateKind)
    {
        this.used.Add(amount.CurrencyId);

        var chosen = rateKind ?? kind;
        var rate = chosen == TaxRateKind.Uniform ? rates.Uniform(amount.CurrencyId, day.Year)?.Rate : null;

        if (rate is null)
        {
            rate = rates.Daily(amount.CurrencyId, day);

            if (chosen == TaxRateKind.Uniform && day.Year == year && rate is not null)
                this.Fallback = true;
        }

        if (rate is { } known)
            return amount.Amount * known;

        this.Missing.Add(amount.CurrencyId);

        return null;
    }

    /// <summary>
    /// The amount in korunas at the daily rate whatever the rate kind; none without a rate.
    /// </summary>
    public decimal? DailyCzk(TaxAmount amount, DateOnly day)
    {
        if (rates.Daily(amount.CurrencyId, day) is { } rate)
            return amount.Amount * rate;

        this.Missing.Add(amount.CurrencyId);

        return null;
    }

    /// <summary>
    /// Whether the uniform rate of a converted currency is provisional in the year.
    /// </summary>
    public bool Provisional(int year)
    {
        return this.used.Any(currencyId => rates.Uniform(currencyId, year)?.Provisional == true);
    }
}
