
using GolfService.Domain.Entities.UserEntity;
using Microsoft.EntityFrameworkCore;
namespace GolfService.Application.Common.Interfaces
{
    public interface IApplicationDbContext
    {
        public DbSet<GolfService.Domain.Entities.ProductEntity.Products> products { get; set; }
        public DbSet<Tenants?> tenants { get; set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
