using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EvilBrains.EvilStock.Data.Interceptors;

/// <summary>
/// Stamps a new user row with the current user and refuses a write of another user's row.
/// </summary>
internal sealed class UserWriteInterceptor(IUserContext userContext) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        this.Apply(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        this.Apply(eventData.Context);

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
            return;

        var entries = context.ChangeTracker.Entries()
            .Where(static entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        // The user is read only for a user row, so signing in and a price download still write.
        foreach (var entry in entries)
        {
            if (entry.Entity is IUserEntity)
                this.ApplyUser(entry);
            else if (entry.Entity is ISharedOrUserEntity)
                this.CheckSharedOrUser(entry);
        }
    }

    private void ApplyUser(EntityEntry entry)
    {
        var property = entry.Property(nameof(IUserEntity.UserId));
        var userId = userContext.UserId;

        // A key part gets a temporary value when added without one.
        if (entry.State == EntityState.Added && (property.IsTemporary || (Guid)property.CurrentValue! == Guid.Empty))
        {
            property.CurrentValue = userId;
            property.IsTemporary = false;

            return;
        }

        if ((Guid)property.CurrentValue! != userId || (entry.State != EntityState.Added && (Guid)property.OriginalValue! != userId))
            throw new InvalidOperationException($"{entry.Metadata.DisplayName()} is written by user {userId} but carries {property.CurrentValue}.");
    }

    private void CheckSharedOrUser(EntityEntry entry)
    {
        var property = entry.Property(nameof(ISharedOrUserEntity.UserId));
        var owners = entry.State == EntityState.Added ? [(Guid?)property.CurrentValue] : new[] { (Guid?)property.CurrentValue, (Guid?)property.OriginalValue };

        foreach (var owner in owners.OfType<Guid>())
        {
            if (owner != userContext.UserId)
                throw new InvalidOperationException($"{entry.Metadata.DisplayName()} is written by user {userContext.UserIdOrDefault} but carries {owner}.");
        }
    }
}
