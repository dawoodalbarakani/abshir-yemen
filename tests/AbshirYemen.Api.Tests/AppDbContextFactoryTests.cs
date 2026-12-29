using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Applications;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class AppDbContextFactoryTests
{
    [Fact]
    public void Design_time_factory_creates_context_with_the_postgresql_model()
    {
        var factory = new AppDbContextFactory();

        using var db = factory.CreateDbContext([]);

        Assert.IsType<AppDbContext>(db);
        Assert.NotNull(db.Model.FindEntityType(typeof(ServiceApplication)));
        Assert.Contains(db.Model.GetEntityTypes(), entity => entity.GetTableName() == "AspNetUsers");
    }
}
