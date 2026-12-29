using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
