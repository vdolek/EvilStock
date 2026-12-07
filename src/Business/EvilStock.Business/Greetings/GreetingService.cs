using EvilBrains.EvilStock.Api.Contract.Greetings;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Greetings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Greetings;

internal sealed class GreetingService(ApplicationDbContext dbContext, ILogger<GreetingService> logger) : IGreetingService
{
    public async Task<IReadOnlyList<GreetingItem>> ListGreetings(CancellationToken token)
    {
        // Rows written in one transaction share Created; the time-ordered id breaks the tie.
        return await dbContext.Greetings
            .OrderByDescending(static greeting => greeting.Created)
            .ThenByDescending(static greeting => greeting.Id)
            .Select(static greeting => new GreetingItem { Id = greeting.Id, Text = greeting.Text, Created = greeting.Created })
            .ToListAsync(token);
    }

    public async Task<GreetingCreateResult> CreateGreeting(GreetingCreate request, CancellationToken token)
    {
        var text = GreetingText.ParseOrDefault(request.Text);

        if (text is null)
            return GreetingCreateFailure.InvalidText;

        var greeting = new Greeting { Text = text };

        dbContext.Greetings.Add(greeting);
        await dbContext.SaveChangesAsync(token);

        logger.LogInformation("Greeting {GreetingId} was created", greeting.Id);

        return new GreetingItem { Id = greeting.Id, Text = greeting.Text, Created = greeting.Created };
    }
}
