using System.Text.Json;
using System.Text.Json.Serialization;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Settings;

internal sealed class UserSettingStore(ApplicationDbContext dbContext, IUserContext userContext, ILogger<UserSettingStore> logger) : IUserSettingStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) } };

    public async Task<T> Read<T>(UserSettingKey<T> key, CancellationToken token)
        where T : notnull
    {
        var saved = await this.Find(key, token);

        return saved is null ? key.Default : saved.Value;
    }

    public async Task<SavedSetting<T>?> Find<T>(UserSettingKey<T> key, CancellationToken token)
        where T : notnull
    {
        var stored = await dbContext.UserSettings
            .Where(setting => setting.Name == key.Name)
            .Select(static setting => setting.Value)
            .SingleOrDefaultAsync(token);

        if (stored is null)
            return null;

        T? value;

        try
        {
            value = JsonSerializer.Deserialize<T>(stored, Json);
        }
        catch (JsonException)
        {
            value = default;
        }

        if (value is not null && key.IsValid(value))
            return new SavedSetting<T>(value);

        logger.LogWarning("The setting {Setting} cannot be read and takes its default", key.Name);

        return new SavedSetting<T>(key.Default);
    }

    public async Task Write<T>(UserSettingKey<T> key, T value, CancellationToken token)
        where T : notnull
    {
        if (!key.IsValid(value))
            throw new ArgumentException($"The setting {key.Name} does not accept the value.", nameof(value));

        var json = JsonSerializer.Serialize(value, Json);
        var userId = userContext.UserId;

        // One statement, so two writes at once leave the later value instead of a failure.
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "UserSettings" ("UserId", "Name", "Value") VALUES ({userId}, {key.Name}, CAST({json} AS jsonb))
            ON CONFLICT ("UserId", "Name") DO UPDATE SET "Value" = excluded."Value"
            """,
            token);
    }

    public async Task Reset<T>(UserSettingKey<T> key, CancellationToken token)
        where T : notnull
    {
        await dbContext.UserSettings
            .Where(setting => setting.Name == key.Name)
            .ExecuteDeleteAsync(token);
    }
}
