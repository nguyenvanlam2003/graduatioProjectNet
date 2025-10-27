using GolfService.Application.Common.Interfaces;
using GolfService.Share.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GolfService.Application.Helper.Common;
public class TenantProvider
{
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly IApplicationDbContext _dbContext;
    public TenantProvider(IHttpContextAccessor contextAccessor, IApplicationDbContext dbContext)
    {
        _contextAccessor = contextAccessor;
        _dbContext = dbContext;
    }

    public async Task<int> GetTenantIdAsync(CancellationToken cancellationToken)
    {
        var httpContext = _contextAccessor.HttpContext;
        /* Prioritize header*/
        var tenantFromHeader = httpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        if (!string.IsNullOrEmpty(tenantFromHeader) && int.TryParse(tenantFromHeader, out var tenantIdFromHeader))
        {
            var tenantExists = await _dbContext.tenants.AnyAsync(x => x.id == tenantIdFromHeader, cancellationToken);
            if (!tenantExists)
            {
                throw new NotFoundException("TenantId does not exist!");
            }
            return tenantIdFromHeader;
        }

        /* Fallback to JWT claim*/
        var tenantClaim = httpContext?.User.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrEmpty(tenantClaim) && int.TryParse(tenantClaim, out var tenantIdFromClaim))
        {
            var tenantExists = await _dbContext.tenants.AnyAsync(x => x.id == tenantIdFromClaim, cancellationToken);
            if (!tenantExists)
            {
                throw new NotFoundException("TenantId does not exist!");
            }
            return tenantIdFromClaim;
        }
        throw new UnauthorizedAccessException("Missing tenant_id from both header and token.");
    }

    public async Task<string> ExcuteGetTenantCode(int tenantId, CancellationToken cancellation)
    {
        var query = await _dbContext.tenants.FirstOrDefaultAsync(x => x.id == tenantId);
        if (query == null)
        {
            throw new Exception($"{tenantId} does not exist");
        }
        return query.tenant_code;
    }
}
