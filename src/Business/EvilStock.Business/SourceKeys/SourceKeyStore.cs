using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.SourceKeys;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.SourceKeys;

internal sealed class SourceKeyStore(ApplicationDbContext dbContext, ISourceKeyCipher cipher, ILogger<SourceKeyStore> logger) : ISourceKeyStore
{
    public async Task<SourceSecret?> FindSourceSecret(KeySource source, CancellationToken token)
    {
        if (!cipher.Configured)
            return null;

        var encrypted = await dbContext.SourceKeys
            .Where(key => key.Source == source)
            .Select(static key => key.Secret)
            .SingleOrDefaultAsync(token);

        if (encrypted is null)
            return null;

        var secret = cipher.Decrypt(source, encrypted);

        if (secret is null)
            logger.LogWarning("The key of {Source} cannot be decrypted with the key of the deployment", source);

        return secret;
    }
}
