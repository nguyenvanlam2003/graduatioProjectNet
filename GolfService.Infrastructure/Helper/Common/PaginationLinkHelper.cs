using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Infrastructure.Helper.Common
{
    public static class PaginationLinkHelper
    {
        public static dynamic GeneratePaginationLinks(string baseUrl, object dto, int totalPages)
        {
            var dtoType = dto.GetType();
            var props = dtoType.GetProperties();

            int page = 1;
            var queryParams = new List<string>();

            foreach (var prop in props)
            {
                var value = prop.GetValue(dto);

                if (value == null) continue;
                if (prop.Name.Equals("page", StringComparison.OrdinalIgnoreCase) && value is int pageValue)
                {
                    page = pageValue;
                    continue; // không thêm page hiện tại vào query
                }
                if (value is string strVal && string.IsNullOrWhiteSpace(strVal))
                    continue;

                // xử lý IEnumerable (List, Array, HashSet, ...) nhưng bỏ qua string
                if (value is System.Collections.IEnumerable enumerable && !(value is string))
                {
                    foreach (var val in enumerable)
                    {
                        queryParams.Add($"{prop.Name}={Uri.EscapeDataString(val.ToString())}");
                    }
                }
                else
                {
                    queryParams.Add($"{prop.Name}={Uri.EscapeDataString(value.ToString())}");
                }
            }

            //queryParams.Add($"pageLimit={pageLimit}");
            string commonParams = string.Join("&", queryParams);

            string? next = page < totalPages ? $"{baseUrl}?page={page + 1}&{commonParams}" : null;
            string? prev = page > 1 ? $"{baseUrl}?page={page - 1}&{commonParams}" : null;

            // Trả về dưới dạng dynamic object (anonymous object)
            return new
            {
                prev,
                next
            };
        }

    }
}
