using EvilBrains.EvilStock.Business;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EvilBrains.EvilStock.Tests.Architecture;

public class ServiceInterfaceTests
{
    [Test]
    public void EveryBusinessServiceIsResolvedThroughAnInterface()
    {
        var services = new ServiceCollection().AddEvilStockBusiness().AddEvilStockPriceDownloads();

        var concrete = services
            .Where(static service => service.ServiceType.Assembly == typeof(Bootstrap).Assembly && !service.ServiceType.IsInterface)
            .Where(static service => !typeof(DelegatingHandler).IsAssignableFrom(service.ServiceType) && !typeof(IHostedService).IsAssignableFrom(service.ServiceType))
            .Select(static service => service.ServiceType.Name)
            .ToList();

        Assert.That(concrete, Is.Empty, "a class resolved from DI is consumed through an interface");
    }
}
