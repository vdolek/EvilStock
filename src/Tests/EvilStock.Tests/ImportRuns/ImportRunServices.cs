using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.ImportRuns;

internal static class ImportRunServices
{
    public static ImportRunService Create(ApplicationDbContext context)
    {
        return new ImportRunService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new PortuTransferPairing(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context),
            TimeProvider.System,
            NullLogger<ImportRunService>.Instance);
    }
}
