using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.MemberGolfProfiles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.MemberGolfProfiles
{
    [ApiController]
    [Route("api/member/golf_measurements")]
    public class MemberGolfMeasurementTrackmanController : ControllerBase
    {
        private readonly IMemberGolfMeasurementRepository _repo;
        public MemberGolfMeasurementTrackmanController(IMemberGolfMeasurementRepository repo)
        {
            _repo = repo;
        }

        public class TrackmanUploadRequest
        {
            [Required]
            public IFormFile? File { get; set; }
        }

        /// <summary>
        /// Xem ảnh Trackman theo measurement id (trả trực tiếp Content-Type: image/*).
        /// </summary>
        [HttpGet("{id:int}/trackman")]
        [SwaggerOperation(Summary = "Xem ảnh Trackman", Description = "Hiển thị trực tiếp trên Swagger/FE (<img src>).")]
        [ProducesResponseType(typeof(FileResult), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> GetImage(int id, CancellationToken ct)
        {
            var result = await _repo.GetTrackmanImageAsync(id, ct);
            if (result == null)
                return NotFound(new { meta = new { status_code = 404, message = "Image not found" } });

            Response.Headers["Cache-Control"] = "public,max-age=604800";
            return File(result.Value.Data, result.Value.ContentType);
        }

        /// <summary>
        /// Upload / thay thế ảnh Trackman (multipart/form-data field 'File').
        /// </summary>
        [HttpPost("{id:int}/trackman")]
        [Consumes("multipart/form-data")]
        [SwaggerOperation(Summary = "Upload ảnh Trackman", Description = "Field form-data: File")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Upload(int id, [FromForm] TrackmanUploadRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid || request.File == null || request.File.Length == 0)
                return BadRequest(new { meta = new { status_code = 1, message = "File required" } });

            if (request.File.Length > 10_000_000)
                return BadRequest(new { meta = new { status_code = 1, message = "File too large (>10MB)" } });

            var allowed = new[] { "image/png", "image/jpeg", "image/jpg", "image/webp", "image/gif" };
            var contentType = request.File.ContentType?.ToLowerInvariant() ?? "";
            if (System.Array.IndexOf(allowed, contentType) < 0)
                return BadRequest(new { meta = new { status_code = 1, message = "Unsupported content type" } });

            byte[] data;
            using (var ms = new MemoryStream())
            {
                await request.File.CopyToAsync(ms, ct);
                data = ms.ToArray();
            }

            var ok = await _repo.SetTrackmanImageAsync(id, data, contentType, request.File.Length, ct);
            if (!ok)
                return NotFound(new { meta = new { status_code = 404, message = "Measurement not found" } });

            return Ok(new
            {
                meta = new { status_code = 0, message = "Successfully" },
                data = new
                {
                    measurement_id = id,
                    size = request.File.Length,
                    content_type = contentType
                }
            });
        }

        /// <summary>
        /// Xóa ảnh Trackman khỏi measurement (reset về NULL).
        /// </summary>
        [HttpDelete("{id:int}/trackman")]
        [SwaggerOperation(Summary = "Xóa ảnh Trackman", Description = "Xóa dữ liệu BLOB đã lưu.")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> DeleteImage(int id, CancellationToken ct)
        {
            // Kiểm tra tồn tại measurement trước (tùy chọn)
            var meter = await _repo.GetAsync(id, ct);
            if (meter == null)
                return NotFound(new { meta = new { status_code = 404, message = "Measurement not found" } });

            var ok = await _repo.RemoveTrackmanImageAsync(id, ct);
            if (!ok)
                return NotFound(new { meta = new { status_code = 404, message = "Image not found or already removed" } });

            return Ok(new
            {
                meta = new { status_code = 0, message = "Successfully" },
                data = new { measurement_id = id, removed = true }
            });
        }
    }
}
