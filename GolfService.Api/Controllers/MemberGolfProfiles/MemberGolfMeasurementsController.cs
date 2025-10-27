using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using Dapper;
using GolfService.Application.Common.Dtos.MemberGolfProfiles;
using GolfService.Application.Common.Interfaces.MemberGolfProfiles;
using GolfService.Share.Handler;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.MemberGolfProfiles
{
    [ApiController]
    [Route("api/member/golf_measurements")]
    public class MemberGolfMeasurementsController : ControllerBase
    {
        private readonly IMemberGolfMeasurementRepository _repo;
        private readonly IDbConnection _db;
        private readonly LinkGenerator _linkGenerator;

        public MemberGolfMeasurementsController(
            IMemberGolfMeasurementRepository repo,
            IDbConnection db,
            LinkGenerator linkGenerator)
        {
            _repo = repo;
            _db = db;
            _linkGenerator = linkGenerator;
        }

        private static object Success(object data) => new { meta = new { status_code = 0, message = "Successfully" }, data };

        private string BuildTrackmanUrl(int id) =>
            _linkGenerator.GetUriByAction(
                httpContext: HttpContext,
                action: nameof(MemberGolfMeasurementTrackmanController.GetImage),
                controller: "MemberGolfMeasurementTrackman",
                values: new { id }) ?? string.Empty;

        [SwaggerOperation(Summary = "Lấy thông tin chỉ số đo đạc của tất cả hội viên")]
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? member_id, CancellationToken ct)
        {
            var list = await _repo.GetAllAsync(member_id, ct);

            // Gán URL ảnh Trackman (không lưu DB)
            foreach (var m in list)
            {
                m.TrackmanImageUrl ??= BuildTrackmanUrl(m.Id);
            }

            return Ok(Success(list));
        }

        [SwaggerOperation(Summary = "Lấy thông tin chỉ số đo đạc theo ID")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id, CancellationToken ct)
        {
            var data = await _repo.GetAsync(id, ct);
            if (data == null)
                return NotFound(new { meta = new { status_code = 2101, message = "Not found" }, data = new { } });

            data.TrackmanImageUrl ??= BuildTrackmanUrl(data.Id);

            return Ok(Success(data));
        }

        [SwaggerOperation(Summary = "Thêm chỉ số đo đạc (JSON)")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] MemberGolfMeasurementCreateDto body, CancellationToken ct)
        {
            try
            {
                var member = await _db.QueryFirstOrDefaultAsync(
                    "SELECT id, code, order_date FROM members WHERE id=@Id",
                    new { Id = body.MemberId });

                if (member == null)
                    return BadRequest(new { meta = new { status_code = 2102, message = "Member not found" }, data = new { } });

                var id = await _repo.CreateAsync(body, ct);

                return Ok(Success(new
                {
                    id,
                    member_id = body.MemberId,
                    order_code = (string?)(member?.code ?? ""),
                    order_date = member?.order_date != null
                        ? ((DateTime)member.order_date).ToString("yyyy-MM-dd HH:mm:ss")
                        : ""
                }));
            }
            catch (BadRequestException ex)
            {
                return BadRequest(new { meta = new { status_code = 2102, message = ex.Message }, data = new { } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { meta = new { status_code = 2999, message = ex.Message }, data = new { } });
            }
        }

        // DTO dành riêng cho request UPDATE để ẩn memberId & measurementDate
        public class MemberGolfMeasurementUpdateRequest
        {
            public string? ClubType { get; set; }
            public int? CarryYards { get; set; }
            public int? TotalYards { get; set; }
            public decimal? AngleAttack { get; set; }
            public decimal? HeightFt { get; set; }
            public decimal? ClubPath { get; set; }
            public decimal? SwingDirection { get; set; }
            public decimal? FaceAngle { get; set; }
            public decimal? SpinRate { get; set; }
        }

        [SwaggerOperation(Summary = "Cập nhật chỉ số đo đạc")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] MemberGolfMeasurementUpdateRequest body, CancellationToken ct)
        {
            try
            {
                var existing = await _repo.GetAsync(id, ct);
                if (existing == null)
                    return NotFound(new { meta = new { status_code = 2104, message = "Not found" }, data = new { } });

                var dto = new MemberGolfMeasurementUpdateDto
                {
                    Id = id,
                    ClubType = body.ClubType,
                    CarryYards = body.CarryYards,
                    TotalYards = body.TotalYards,
                    AngleAttack = body.AngleAttack,
                    HeightFt = body.HeightFt,
                    ClubPath = body.ClubPath,
                    SwingDirection = body.SwingDirection,
                    FaceAngle = body.FaceAngle,
                    SpinRate = body.SpinRate
                };

                await _repo.UpdateAsync(dto, ct);
                return Ok(Success(new { id }));
            }
            catch (BadRequestException ex)
            {
                return BadRequest(new { meta = new { status_code = 2103, message = ex.Message }, data = new { } });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { meta = new { status_code = 2104, message = ex.Message }, data = new { } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { meta = new { status_code = 2999, message = ex.Message }, data = new { } });
            }
        }

        [SwaggerOperation(Summary = "Xóa chỉ số đo đạc")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            try
            {
                await _repo.DeleteAsync(id, ct);
                return Ok(Success(new { id }));
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { meta = new { status_code = 2105, message = ex.Message }, data = new { } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { meta = new { status_code = 2999, message = ex.Message }, data = new { } });
            }
        }
    }
}
