using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// The key goes only to Trading 212, and only with its secret.
/// </summary>
internal sealed class Trading212OptionsValidator : IValidateOptions<Trading212Options>
{
    public ValidateOptionsResult Validate(string? name, Trading212Options options)
    {
        var failures = new List<string>();

        if ((options.ApiKey is null) != (options.ApiSecret is null))
            failures.Add($"{Trading212Options.Section}: {nameof(Trading212Options.ApiKey)} and {nameof(Trading212Options.ApiSecret)} go together.");

        if (options.BaseUrl != Trading212Options.LiveUrl && options.BaseUrl != Trading212Options.DemoUrl)
            failures.Add($"{Trading212Options.Section}:{nameof(Trading212Options.BaseUrl)} is neither {Trading212Options.LiveUrl} nor {Trading212Options.DemoUrl}.");

        if (options.Interval < TimeSpan.FromMinutes(15) || options.Interval > TimeSpan.FromDays(1))
            failures.Add($"{Trading212Options.Section}:{nameof(Trading212Options.Interval)} is not between 15 minutes and a day.");

        if (!string.Equals(InvestmentName.ParseOrDefault(options.AccountName), options.AccountName, StringComparison.Ordinal)
            || !string.Equals(InvestmentName.ParseOrDefault(options.CashPortfolioName), options.CashPortfolioName, StringComparison.Ordinal))
        {
            failures.Add($"{Trading212Options.Section}: the account or the cash portfolio has no valid name.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
