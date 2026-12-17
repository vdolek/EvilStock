using System.Reflection;
using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Migrations;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Architecture;

/// <summary>
/// An assembly reference exists only where a type of it is used, so a controller that reaches for the
/// DbContext fails here.
/// </summary>
public class LayerTests
{
    private static readonly Assembly Host = typeof(Program).Assembly;

    private static readonly Assembly Api = typeof(Api.Bootstrap).Assembly;

    private static readonly Assembly Contract = typeof(AccountItem).Assembly;

    private static readonly Assembly Business = typeof(Business.Bootstrap).Assembly;

    private static readonly Assembly Domain = typeof(InvestmentName).Assembly;

    private static readonly Assembly Data = typeof(ApplicationDbContext).Assembly;

    private static readonly Assembly Migrations = typeof(ApplicationDbContextFactory).Assembly;

    private static readonly Dictionary<Assembly, IReadOnlyList<Assembly>> Allowed = new()
    {
        [Host] = [Api, Business, Data, Migrations],
        [Api] = [Business, Contract, Domain],
        [Business] = [Data, Contract, Domain],
        [Contract] = [Domain],
        [Data] = [Domain],
        [Migrations] = [Data, Domain],
        [Domain] = [],
    };

    [Test]
    public void EveryProjectReferencesOnlyTheLayersItMay()
    {
        using (Assert.EnterMultipleScope())
        {
            foreach (var (assembly, allowed) in Allowed)
            {
                var names = allowed.Select(static reference => reference.GetName().Name);

                Assert.That(Ours(assembly), Is.SubsetOf(names), $"{assembly.GetName().Name} references a layer outside its allowed arrows");
            }
        }
    }

    [Test]
    public void TheApiReachesTheDatabaseThroughBusiness()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(References(Api, Business), "a controller calls a business service");
            Assert.That(References(Api, Data), Is.False, "a controller must not touch the DbContext");
        }
    }

    [Test]
    public void BusinessAnswersInTheContract()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(References(Business, Contract), "a business service returns contract DTOs");
            Assert.That(References(Business, Data), "a business service uses the DbContext directly");
        }
    }

    [Test]
    public void TheMigrationsAreBuiltFromTheModel()
    {
        Assert.That(References(Migrations, Data), "the design-time factory creates the runtime DbContext");
    }

    private static IEnumerable<string?> Ours(Assembly assembly)
    {
        return assembly
            .GetReferencedAssemblies()
            .Where(static reference => reference.Name?.StartsWith("EvilBrains.", StringComparison.Ordinal) == true)
            .Select(static reference => reference.Name);
    }

    private static bool References(Assembly assembly, Assembly referenced)
    {
        return Ours(assembly)
            .Contains(referenced.GetName().Name, StringComparer.Ordinal);
    }
}
