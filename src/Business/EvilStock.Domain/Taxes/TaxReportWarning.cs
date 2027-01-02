namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A warning of the report with what it concerns, where it concerns one transaction, account or asset.
/// </summary>
public sealed record TaxReportWarning(TaxReportWarningKind Kind, Guid? TransactionId = null, DateOnly? Day = null, Guid? AccountId = null, Guid? AssetId = null, int? Year = null);
