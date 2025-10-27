using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace GolfService.Infrastructure.Helper.Common
{
    public static class GetValueHeader
    {
        public static dynamic GetData(HttpRequest request)
        {
            var tenantId = request.Headers["X-Tenant-Id"].ToString();
            var userId = request.Headers["X-User-Id"].ToString();
            var memberId = request.Headers["X-Member-Id"].ToString();

            return new { TenantId = tenantId, UserId = userId, MemberId = memberId };
        }
    }
}
