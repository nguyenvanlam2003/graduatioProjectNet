using Microsoft.EntityFrameworkCore;
using GolfService.Application.Common.Interfaces;
using GolfService.Domain.Entities.ProductEntity;
using GolfService.Domain.Entities.UserEntity;

namespace GolfService.Infrastructure.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options), IApplicationDbContext
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
        }

        public DbSet<Products> products { get; set; }
        public DbSet<Tenants?> tenants { get; set; }
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}
