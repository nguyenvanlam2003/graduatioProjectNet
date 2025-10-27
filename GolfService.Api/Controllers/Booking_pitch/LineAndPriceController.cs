using System.ComponentModel.DataAnnotations;
using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Common.Dtos.Line.RequestDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.Booking_pitch
{
    [Route("api/golf/booking-pitch/")]
    [ApiController]
    public class LineAndPriceController : BaseApiController
    {
        [SwaggerOperation(Summary = "Thêm sân  ", Description = "")]
        [HttpPost("add-line-pitch")]
        public async Task<IActionResult> AddLinePitchAsync([FromBody] LineReqDto addLineReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Command.AddLinePitchCommand
            {
                addLineReqDto = addLineReqDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Thêm giá sân  ", Description = "")]
        [HttpPost("add-line-price")]
        public async Task<IActionResult> AddLinePriceAsync([FromBody] LinePriceReqDto addLinePriceReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Command.AddLinePriceCommand
            {
                addLinePriceReqDto = addLinePriceReqDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa thông tin sân  ", Description = "")]
        [HttpPut("update-line-pitch")]
        public async Task<IActionResult> UpdateLinePitchAsync([FromBody] LineReqDto updateLineReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Command.UpdateLinePitchCommand
            {
                updateLineReqDto = updateLineReqDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa thông tin giá sân  ", Description = "")]
        [HttpPut("update-line-price")]
        public async Task<IActionResult> UpdateLinePriceAsync([FromBody] LinePriceReqDto updateLinePriceReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Command.UpdateLinePriceCommand
            {
                LinePriceReqDto = updateLinePriceReqDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Xóa sân  ", Description = "")]
        [HttpDelete("delete-line-pitch/{id}")]
        public async Task<IActionResult> DeleteLinePitchAsync(uint id, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Command.DeleteLinePitchCommand
            {
                id = id,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Xóa giá sân  ", Description = "")]
        [HttpDelete("delete-line-price/{id}")]
        public async Task<IActionResult> DeleteLinePriceAsync(uint id, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Command.DeleteLineAndPriceCommand
            {
                Id = id,
                Cancellation = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Lấy danh sách sân  ", Description = "")]
        [HttpGet("list-line-pitch")]
        public async Task<IActionResult> ListLinePitchAsync(CancellationToken cancellation,[FromQuery][Required] uint branch_id =1 )
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Queries.GetLineListQuery
            {
                branch_id = branch_id
            }, cancellation);
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Lấy danh sách giá sân  ", Description = "")]
        [HttpGet("list-line-price")]
        public async Task<IActionResult> LinePriceListAsync(CancellationToken cancellation, [FromQuery][Required] uint branch_id=1)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Queries.GetLinePriceQuery
            {
                branch_id = branch_id
            }, cancellation);
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Lấy thông tin sân theo id", Description = "")]
        [HttpGet("get-line-pitch/{id}")]
        public async Task<IActionResult> GetLinePitchAsync(uint id, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Queries.GetLineIdQuery
            {
                id = id,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Lấy thông tin giá sân theo id", Description = "")]
        [HttpGet("get-line-price/{id}")]
        public async Task<IActionResult> GetLinePriceAsync(uint id, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.LineAndPrice.Queries.GetLinePriceIdQuery
            {
                id = id,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
    }
}
