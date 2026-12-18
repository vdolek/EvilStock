using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Csu;

namespace EvilBrains.EvilStock.Tests.Prices.Csu;

public class CsuInflationTests
{
    [Test]
    public void TheMonthlyChangeIsReadFromAnAnswerOfTheCsu()
    {
        // Two months, newest first, and three indicators; the month change is the last one.
        const string answer = """
            {"version":"2.0","class":"dataset","id":["Uz0","CasM","IndicatorType"],"size":[1,2,3],
             "dimension":{
               "Uz0":{"label":"Území","category":{"index":{"CZ":0},"label":{"CZ":"Česko"}}},
               "CasM":{"label":"Měsíc","category":{"index":{"2026-11":0,"2026-10":1}}},
               "IndicatorType":{"label":"Ukazatel","category":{"index":{"6134J09":0,"6134J05":1,"6134J07":2}}}},
             "value":[2.0,2.4,-0.3,2.0,2.5,null]}
            """;

        var changes = CsuInflation.Read(JsonSerializer.Deserialize<CsuDataset>(answer, SourceJson.Options)!);

        Assert.That(changes, Is.EqualTo([new DayClose(new DateOnly(2026, 11, 30), -0.3m)]), "a month without a value is left out");
    }

    [Test]
    public void ADatasetWithoutTheIndicatorIsRefused()
    {
        var dataset = new CsuDataset(
            ["CasM", "IndicatorType"],
            [1, 1],
            new Dictionary<string, CsuDimension>(StringComparer.Ordinal)
            {
                ["CasM"] = new(new CsuCategory(new Dictionary<string, int>(StringComparer.Ordinal) { ["2026-11"] = 0 })),
                ["IndicatorType"] = new(new CsuCategory(new Dictionary<string, int>(StringComparer.Ordinal) { ["6134J05"] = 0 })),
            },
            [2.5m]);

        Assert.That(() => CsuInflation.Read(dataset), Throws.TypeOf<FormatException>());
    }
}
