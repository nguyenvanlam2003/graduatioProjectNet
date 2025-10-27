using System.Text;

namespace GolfService.Share.Handler
{
  public static class MethodCommon
  {
        // chuẩn cấu trúc resfull
        public class ResponseData<T>
        {
            public Meta meta { get; set; } = new Meta();
            public T? data { get; set; }
            public int? recordsFiltered { get; set; }
            public int? recordsTotal { get; set; }
        }

        public class Meta
        {
            public PaginatedData? pagination { get; set; }
            public int status_code { get; set; }
            public string message { get; set; } = "";
        }


        // chuẩn cấu trúc phân trang
        public class PaginatedData
        {
            public int total { get; set; }
            public int count { get; set; }
            public int per_page { get; set; }
            public int current_page { get; set; }
            public int total_pages { get; set; }

            public PaginatedData(int total, int count, int per_page, int current_page, int total_pages)
            {
                this.total = total;
                this.count = count;
                this.per_page = per_page;
                this.current_page = current_page;
                this.total_pages = total_pages;

            }
        }

        public class ErrorResponse
        {
            public int Status { get; set; }
            public string Message { get; set; }

            public ErrorResponse(int status, string message)
            {
                Status = status;
                Message = message;
            }
        }


        // Tạo ra mã code
        public static string GenerateCode()
        {
            // Tạo phần ngẫu nhiên 12 ký tự (chữ hoa, chữ thường và số)
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var random = new Random();
            var randomPart = new StringBuilder();

            for (int i = 0; i < 8; i++)
            {
                randomPart.Append(chars[random.Next(chars.Length)]);
            }

            // Lấy thời gian hiện tại
            var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss"); // Năm, tháng, ngày, giờ, phút, giây

            // Kết hợp phần ngẫu nhiên với thời gian
            return $"{randomPart}-{timestamp}";
        }
    }
}
