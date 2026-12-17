using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EvilBrains.EvilStock.Tests.Data;

public class EnumColumnTests
{
    [Test]
    public void EveryEnumColumnIsAPostgresEnumOfItsNameAndValuesInOrder()
    {
        using var context = TestDatabase.CreateContext("Host=unused");
        var model = context.GetService<IDesignTimeModel>().Model;
        var enums = model.GetPostgresEnums().ToDictionary(static type => type.Name, static type => type.Labels, StringComparer.Ordinal);

        var properties = model.GetEntityTypes()
            .SelectMany(static entity => entity.GetProperties())
            .Select(static property => (Property: property, Type: Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType))
            .Where(static column => column.Type.IsEnum)
            .ToList();

        Assert.That(properties, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            foreach (var (property, type) in properties)
            {
                Assert.That(property.GetColumnType(), Is.EqualTo($"\"{type.Name}\""), $"{property.DeclaringType.ShortName()}.{property.Name} is stored as the enum type of its name");
                Assert.That(enums.GetValueOrDefault(type.Name), Is.EqualTo(Enum.GetNames(type)).AsCollection, $"the enum type {type.Name} has the values in their declaration order");
            }
        }
    }
}
