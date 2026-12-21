using EvilBrains.EvilStock.Api.Contract.Settings;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Business.Settings;

internal sealed class UserSettingService(IUserSettingStore store) : IUserSettingService
{
    public async Task<UserSettingsItem> GetSettings(CancellationToken token)
    {
        var privacy = await store.Find(UserSettingKeys.Privacy, token);
        var projection = await store.Read(UserSettingKeys.Projection, token);

        return new UserSettingsItem
        {
            Privacy = privacy?.Value,
            Projection = Item(projection),
            ProjectionDefault = Item(UserSettingKeys.Projection.Default),
        };
    }

    public async Task SavePrivacy(PrivacySave request, CancellationToken token)
    {
        await store.Write(UserSettingKeys.Privacy, request.Mode, token);
    }

    public async Task<bool> SaveProjection(ProjectionAssumptionsItem request, CancellationToken token)
    {
        var assumptions = new ProjectionAssumptions(
            Assumption(request.Currency),
            Assumption(request.Fund),
            Assumption(request.Stock),
            Assumption(request.Crypto),
            request.PriorMonths);

        if (!UserSettingKeys.Projection.IsValid(assumptions))
            return false;

        await store.Write(UserSettingKeys.Projection, assumptions, token);

        return true;
    }

    public async Task ResetProjection(CancellationToken token)
    {
        await store.Reset(UserSettingKeys.Projection, token);
    }

    private static ProjectionAssumptionsItem Item(ProjectionAssumptions assumptions)
    {
        return new ProjectionAssumptionsItem
        {
            Currency = Item(assumptions.Currency),
            Fund = Item(assumptions.Fund),
            Stock = Item(assumptions.Stock),
            Crypto = Item(assumptions.Crypto),
            PriorMonths = assumptions.PriorMonths,
        };
    }

    private static KindAssumptionItem Item(KindAssumption assumption)
    {
        return new KindAssumptionItem { AnnualReturn = assumption.AnnualReturn, AnnualVolatility = assumption.AnnualVolatility };
    }

    private static KindAssumption Assumption(KindAssumptionItem item)
    {
        return new KindAssumption(item.AnnualReturn, item.AnnualVolatility);
    }
}
