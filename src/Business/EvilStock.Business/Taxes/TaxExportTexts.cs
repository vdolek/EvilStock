using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

/// <summary>
/// The Czech texts of the exported tax report.
/// </summary>
internal static class TaxExportTexts
{
    public static string Category(TaxCategory category)
    {
        return category == TaxCategory.Crypto ? "Kryptoaktiva" : "Cenné papíry";
    }

    public static string Reward(TaxRewardKind kind)
    {
        return kind == TaxRewardKind.Staking ? "Odměny ze stakingu kryptoaktiv" : "Bezúplatné odměny kryptoaktiv";
    }

    public static string Rate(TaxRateKind rate)
    {
        return rate == TaxRateKind.Uniform ? "Jednotný kurz" : "Denní kurz ČNB";
    }

    public static string Kind(TaxDisposalKind kind)
    {
        return kind switch
        {
            TaxDisposalKind.Sale => "Prodej",
            TaxDisposalKind.Exchange => "Směna",
            TaxDisposalKind.Outflow => "Odchod bez příjmu",
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    public static string Status(TaxSaleStatus status)
    {
        return status switch
        {
            TaxSaleStatus.ExemptLimit => "Osvobozeno · limit",
            TaxSaleStatus.ExemptTest => "Osvobozeno · 3 roky",
            TaxSaleStatus.PartlyExempt => "Částečně osvobozeno",
            TaxSaleStatus.Taxable => "Zdanitelné",
            TaxSaleStatus.LossOffset => "Ztráta · započtena",
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    public static string Place(TaxFilingItem row)
    {
        return char.IsAsciiDigit(row.Row[0])
            ? string.Create(CultureInfo.InvariantCulture, $"Příloha {row.Attachment} · ř. {row.Row}")
            : string.Create(CultureInfo.InvariantCulture, $"Příloha {row.Attachment} · tabulka, druh {row.Row}{(row.Code is { } code ? $", kód {code}" : "")}");
    }

    public static string Line(TaxFilingLine line)
    {
        return line switch
        {
            TaxFilingLine.SharesIncome => "Příjem z přidělení zaměstnaneckých akcií, přičíst k příjmům podle § 7",
            TaxFilingLine.SecuritiesIncome => "Úplatný převod cenných papírů: příjmy",
            TaxFilingLine.SecuritiesExpenses => "Úplatný převod cenných papírů: výdaje",
            TaxFilingLine.SecuritiesDifference => "Úplatný převod cenných papírů: rozdíl",
            TaxFilingLine.CryptoIncome => "Úplatný převod kryptoaktiv: příjmy",
            TaxFilingLine.CryptoExpenses => "Úplatný převod kryptoaktiv: výdaje",
            TaxFilingLine.CryptoDifference => "Úplatný převod kryptoaktiv: rozdíl",
            TaxFilingLine.StakingIncome => "Odměny ze stakingu kryptoaktiv: příjmy",
            TaxFilingLine.StakingExpenses => "Odměny ze stakingu kryptoaktiv: výdaje",
            TaxFilingLine.StakingDifference => "Odměny ze stakingu kryptoaktiv: rozdíl",
            TaxFilingLine.GiftIncome => "Bezúplatné odměny kryptoaktiv: příjmy",
            TaxFilingLine.GiftExpenses => "Bezúplatné odměny kryptoaktiv: výdaje",
            TaxFilingLine.GiftDifference => "Bezúplatné odměny kryptoaktiv: rozdíl",
            TaxFilingLine.OtherIncome => "Příjmy podle § 10 celkem",
            TaxFilingLine.OtherExpenses => "Výdaje podle § 10 celkem",
            TaxFilingLine.OtherBase => "Dílčí základ daně podle § 10 (přenést na ř. 40)",
            TaxFilingLine.ForeignIncome => "Dividendy a úroky ze zahraničí",
            TaxFilingLine.ForeignBase => "Samostatný základ daně ze zahraničí",
            TaxFilingLine.SeparateBase => "Samostatný základ daně zaokrouhlený na celá sta Kč dolů",
            TaxFilingLine.SeparateTax => "Daň 15 % ze samostatného základu",
            TaxFilingLine.CreditIncome => "Příjmy ze zahraničí, u kterých se daň započítává",
            TaxFilingLine.TaxPaidAbroad => "Daň zaplacená v zahraničí",
            TaxFilingLine.Credit => "Započtená daň zaplacená v zahraničí",
            TaxFilingLine.TaxAfterCredit => "Daň ze samostatného základu po zápočtu (přenést na ř. 74a)",
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }
}
