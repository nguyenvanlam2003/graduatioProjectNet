using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Booking_pitchs.MembershipRank.Command;
using GolfService.Application.Booking_pitchs.MembershipRank.Queries;
using GolfService.Application.Common.Dtos.MembershipRanks.RequestDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.Booking_pitch
{
    [Route("api/golf/membership-rank")]
    [ApiController]
    public class MembershipRankController : BaseApiController
    {
        [SwaggerOperation(Summary = "Thêm mới hạng hội viên")]
        [HttpPost("create-member-rank")]
        public async Task<IActionResult> AddMembershipRank([FromBody] List<MemberShipRankReqDto> memberShipRankReqDto, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(new AddMembershipRankCommand { MemberShipRankReqDtos= memberShipRankReqDto,
            CancellationToken = cancellationToken});
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Cập nhật hạng hội viên")]
        [HttpPut("update-member-rank")]
        public async Task<IActionResult> UpdateMembershipRank([FromBody] MemberShipRankReqDto memberShipRankReqDto, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(new UpdateMemberRankCommand
            {
                MemberShipRankReqDto = memberShipRankReqDto,
                CancellationToken = cancellationToken
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Nâng hạng hội viên")]
        [HttpPut("level-up-member/{member_id}")]
        public async Task<IActionResult> LevelUpMembershipRank([FromRoute] uint member_id, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(new LevelUpMembershipCommand
            {
                MemberId = member_id,
                CancellationToken = cancellationToken
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Xoá hạng hội viên")]
        [HttpDelete("delete-member-rank/{id}")]
        public async Task<IActionResult> DeleteMembershipRank(uint id, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(new DeleteMemberRankCommand { Id = id, CancellationToken = cancellationToken });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Lấy danh sách hạng hội viên")]
        [HttpGet("list-member-rank")]
        public async Task<IActionResult> ListMembershipRank(CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(new ListMemberShipRankQuery { CancellationToken = cancellationToken });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Lấy danh sách hạng hội viên theo id")]
        [HttpGet("get-member-rank/{id}")]
        public async Task<IActionResult> GetMembershipRankById(uint id, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(new GetMembershipRankByIdQuery { Id = id, CancellationToken = cancellationToken });
            return Content(result, "application/json");
        }
    }
    
}
