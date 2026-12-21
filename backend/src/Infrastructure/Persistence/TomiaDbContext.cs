using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class TomiaDbContext(DbContextOptions<TomiaDbContext> options) : DbContext(options)
{
}
