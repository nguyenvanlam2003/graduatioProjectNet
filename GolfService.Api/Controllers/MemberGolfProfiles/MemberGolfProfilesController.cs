using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.MemberGolfProfiles;
using GolfService.Application.Common.Interfaces.MemberGolfProfiles;
using GolfService.Share.Handler;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.MemberGolfProfiles
{
    [ApiController]
    [Route("api/member/golf_profiles")]
    public class MemberGolfProfilesController : ControllerBase
    {
        private readonly IMemberGolfProfileRepository _repo;
        private readonly IDbConnection _db;

        public MemberGolfProfilesController(IMemberGolfProfileRepository repo, IDbConnection db)
        {
            _repo = repo;
            _db = db;
        }

        private static object Success(object data) => new
        {
            meta = new { status_code = 0, message = "Successfully" },
            data
        };

        [SwaggerOperation(Summary = "Lấy thông tin profile của tất cả hội viên", Description = "")]
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? member_id, CancellationToken ct)
        {
            var list = await _repo.GetAllAsync(ct);
            if (member_id.HasValue)
                list = list.Where(x => x.MemberId == member_id.Value).ToList();

            return Ok(Success(list));
        }

        [SwaggerOperation(Summary = "Thêm thông tin chi tiết profile của một hội viên", Description = "")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] MemberGolfProfileCreateDto dto, CancellationToken ct)
        {
            try
            {
                var memberMeta = await _db.QueryFirstOrDefaultAsync(
                    @"SELECT id, code, order_date 
                      FROM members 
                      WHERE id = @Id",
                    new { Id = dto.MemberId });

                if (memberMeta == null)
                {
                    return BadRequest(new
                    {
                        meta = new { status_code = 1001, message = "Member not found" },
                        data = new { }
                    });
                }

                var profileId = await _repo.CreateAsync(dto, ct);

                return Ok(Success(new
                {
                    id = (int)memberMeta.id,
                    order_code = (string?)(memberMeta.code ?? ""),
                    order_date = memberMeta.order_date != null
                        ? ((System.DateTime)memberMeta.order_date).ToString("yyyy-MM-dd HH:mm:ss")
                        : ""
                }));
            }
            catch (BadRequestException ex)
            {
                // Sửa lỗi 200 thay vì 400
                if (ex.Message == "Profile already exists for this member")
                {
                    return Ok(new
                    {
                        meta = new { status_code = 200, message = ex.Message },
                        data = new
                        {
                        }
                    });
                }

                return BadRequest(new
                {
                    meta = new { status_code = 1002, message = ex.Message },
                    data = new { }
                });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new
                {
                    meta = new { status_code = 1999, message = ex.Message },
                    data = new { }
                });
            }
        }

        /* Ẩn API Lấy thông tin profile hội viên theo ID
        [SwaggerOperation(Summary = "Lấy thông tin chi tiết profile của một hội viên theo ID", Description = "")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id, CancellationToken ct)
        {
            var data = await _repo.GetAsync(id, ct);
            if (data == null)
                return NotFound(new { meta = new { status_code = 1003, message = "Not found" }, data = new { } });

            return Ok(Success(data));
        }
        */

        [SwaggerOperation(Summary = "Cập nhật thông tin chi tiết profile của hội viên theo ID", Description = "")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] MemberGolfProfileUpdateDto dto, CancellationToken ct)
        {
            dto.Id = id;
            try
            {
                await _repo.UpdateAsync(dto, ct);

                var memberMeta = await _db.QueryFirstOrDefaultAsync(
                    @"SELECT m.id, m.code, m.order_date
                      FROM member_golf_profiles p
                      JOIN members m ON m.id = p.member_id
                      WHERE p.id = @ProfileId",
                    new { ProfileId = id });

                if (memberMeta != null)
                {
                    return Ok(Success(new
                    {
                        id = (int)memberMeta.id,
                        order_code = (string?)(memberMeta.code ?? ""),
                        order_date = memberMeta.order_date != null
                            ? ((System.DateTime)memberMeta.order_date).ToString("yyyy-MM-dd HH:mm:ss")
                            : ""
                    }));
                }

                return Ok(Success(new { id }));
            }
            catch (BadRequestException ex)
            {
                return BadRequest(new { meta = new { status_code = 1004, message = ex.Message }, data = new { } });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { meta = new { status_code = 1005, message = ex.Message }, data = new { } });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new
                {
                    meta = new { status_code = 1999, message = ex.Message },
                    data = new { }
                });
            }
        }

        [SwaggerOperation(Summary = "Xóa thông tin chi tiết profile của hội viên", Description = "")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            try
            {
                var memberMeta = await _db.QueryFirstOrDefaultAsync(
                    @"SELECT m.id, m.code, m.order_date
                      FROM member_golf_profiles p
                      JOIN members m ON m.id = p.member_id
                      WHERE p.id = @ProfileId",
                    new { ProfileId = id });

                await _repo.DeleteAsync(id, ct);

                if (memberMeta != null)
                {
                    return Ok(Success(new
                    {
                        id = (int)memberMeta.id,
                        order_code = (string?)(memberMeta.code ?? ""),
                        order_date = memberMeta.order_date != null
                            ? ((System.DateTime)memberMeta.order_date).ToString("yyyy-MM-dd HH:mm:ss")
                            : ""
                    }));
                }

                return Ok(Success(new { id }));
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { meta = new { status_code = 1006, message = ex.Message }, data = new { } });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new
                {
                    meta = new { status_code = 1999, message = ex.Message },
                    data = new { }
                });
            }
        }
    }
}
