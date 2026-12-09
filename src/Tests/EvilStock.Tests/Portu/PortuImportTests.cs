using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Tests.Portu;

public class PortuImportTests
{
    private static readonly Guid AccountId = Guid.CreateVersion7();

    private static readonly IReadOnlyList<PortuRow> Rows = PortuCsv.Parse(
        PortuCsv.Header + "\r\n05.01.2026;Main;Vklad z bankovního účtu;;;;;;1,00;CZK;;\r\n05.01.2026;New;Vklad z bankovního účtu;;;;;;1,00;CZK;;\r\n",
        new DateOnly(2000, 1, 1),
        new DateOnly(2100, 1, 1));

    [Test]
    public void APortfolioTheAccountLacksIsMissing()
    {
        var missing = PortuImport.MissingPortfolios(AccountId, Rows, [new PortuPortfolio(Guid.CreateVersion7(), AccountId, "Main")]);

        Assert.That(missing, Is.EqualTo(["New"]));
    }

    [Test]
    public void APortfolioOfAnotherAccountRefusesItsFirstRow()
    {
        Assert.That(
            static () => PortuImport.MissingPortfolios(AccountId, Rows, [new PortuPortfolio(Guid.CreateVersion7(), Guid.CreateVersion7(), "New")]),
            Throws.InstanceOf<PortuFormatException>().With.Property(nameof(PortuFormatException.Line)).EqualTo(3));
    }
}
