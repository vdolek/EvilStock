using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace EvilBrains.EvilStock.Business.Investments;

internal sealed class AccountService(ApplicationDbContext dbContext, ILogger<AccountService> logger) : IAccountService
{
    public async Task<IReadOnlyList<AccountItem>> ListAccounts(CancellationToken token)
    {
        // A name is unique within a platform and within an account.
        return await dbContext.Accounts
            .OrderBy(static account => account.Platform)
            .ThenBy(static account => account.Name)
            .Select(static account => new AccountItem
            {
                Id = account.Id,
                Platform = account.Platform,
                Name = account.Name,
                Portfolios = account.Portfolios
                    .OrderBy(static portfolio => portfolio.Name)
                    .Select(static portfolio => new PortfolioItem { Id = portfolio.Id, Name = portfolio.Name })
                    .ToList(),
            })
            .ToListAsync(token);
    }

    public async Task<AccountCreateResult> CreateAccount(AccountCreate request, CancellationToken token)
    {
        var name = InvestmentName.ParseOrDefault(request.Name);

        if (name is null)
            return AccountCreateFailure.InvalidName;

        var account = new Account { Platform = request.Platform, Name = name };

        dbContext.Accounts.Add(account);

        try
        {
            await dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return AccountCreateFailure.DuplicateName;
        }

        logger.LogInformation("Account {AccountId} was created", account.Id);

        return new AccountItem { Id = account.Id, Platform = account.Platform, Name = account.Name, Portfolios = [] };
    }
}
