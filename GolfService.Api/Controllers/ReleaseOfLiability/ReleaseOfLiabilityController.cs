using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Common.Dtos.ReleaseOfLiability;
using GolfService.Application.ReleaseOfLiability.Commands;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.ReleaseOfLiability
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReleaseOfLiabilityController : BaseApiController
    {
        private static object SuccessResponse(object data) => new
        {
            meta = new { status_code = 0, message = "Successfully" },
            data
        };

        private static object ErrorResponse(int statusCode, string message) => new
        {
            meta = new { status_code = statusCode, message },
            data = new { }
        };

        [HttpPost("create-member")]
        [SwaggerOperation(Summary = "Tạo mới hội viên từ form Release Of Liability")]
        public async Task<IActionResult> CreateMember([FromBody] CreateMemberRequestDto request, CancellationToken ct = default)
        {
            try
            {
                var command = new CreateMemberCommand
                {
                    IsAdult = request.IsAdult,
                    ParentGuardianName = request.ParentGuardianName,
                    FullName = request.FullName,
                    Birthday = request.Birthday,
                    Email = request.Email,
                    PhoneNumber = request.PhoneNumber,
                    EmergencyContact = request.EmergencyContact,
                    AgreedTerms = request.AgreedTerms
                };

                var response = await Mediator.Send(command, ct);
                return Ok(SuccessResponse(response));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ErrorResponse(400, ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ErrorResponse(500, $"Internal server error: {ex.Message}"));
            }
        }
    }
}
