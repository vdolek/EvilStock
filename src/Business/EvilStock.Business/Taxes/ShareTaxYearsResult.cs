using EvilBrains.EvilStock.Api.Contract.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

public readonly union ShareTaxYearsResult(ShareTaxYearsItem, ShareTaxYearFailure);
