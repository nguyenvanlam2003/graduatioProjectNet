using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace GolfService.Api.Filters;

public class PrefixDocumentFilter : IDocumentFilter
{
    private const string ModulePrefix = "golf";
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PrefixDocumentFilter(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {

        var request = _httpContextAccessor.HttpContext;

        bool isLocalhost = request != null ? request.Request.Host.Host.Contains("localhost") : false;
        var newPaths = new OpenApiPaths();
        if (!isLocalhost)
        {
            foreach (var (key, value) in swaggerDoc.Paths)
            {
                // Kiểm tra nếu path bắt đầu bằng /api/, chèn prefix vào sau /api
                if (key.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                {
                    var modifiedPath = key.Insert(5, ModulePrefix + "/"); // 5 là vị trí sau "/api/"
                    newPaths.Add(modifiedPath, value);
                }
                else
                {
                    // Giữ nguyên các path không bắt đầu bằng /api/
                    newPaths.Add(key, value);
                }
            }
            swaggerDoc.Paths = newPaths;
        }

    }
}
