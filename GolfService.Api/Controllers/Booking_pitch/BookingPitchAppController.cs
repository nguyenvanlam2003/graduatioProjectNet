using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using MassTransit.Internals.GraphValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.Booking_pitch
{
    [Route("api/golf/app/booking-pitch/")]
    [ApiController]
    public class BookingPitchAppController : BaseApiController
    {
        [SwaggerOperation(Summary = "Đặt lịch ngày trực quan cho app hội viên", Description = "")]
        [HttpPost("visual-day-booking-schedule")]
        public async Task<IActionResult> VisualDayBookingScheduleAppAsync([FromBody] BookingScheduleDto visualDayScheduleDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.BookingScheuleApp.Command.VisualDayBookingScheduleAppCommand
            {
                bookingScheduleDto = visualDayScheduleDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }

        [SwaggerOperation(Summary = "Thêm lịch đặt sân cho app hội viên", Description = "")]
        [HttpPost("add-member-booking-event")]
        public async Task<IActionResult> AddMemberBookingEventAppAsync([FromBody] BookingScheduleDto addMemberBookingEventDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.BookingScheuleApp.Command.AddMemberBookingEventAppCommand
            {
                addMemberBookingEventDto = addMemberBookingEventDto,
                cancellation = cancellation
            });
            return Content(result, "application/json");
        }

        [SwaggerOperation(Summary = "Yêu cầu xác minh thanh toán cho app hội viên", Description = "")]
        [HttpPost("request-verify-payment")]
        public async Task<IActionResult> RequestVerifyPaymentAppAsync([FromBody] VerifyPaymentAppReqDto verifyPaymentAppReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.BookingScheuleApp.Command.RequestVerifyPaymentAppCommand
            {
                VerifyPaymentAppReqDto = verifyPaymentAppReqDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }

        [SwaggerOperation(Summary = "Lấy lịch sử lịch đặt sân theo ngày cho app hội viên", Description = "")]
        [HttpGet("list-day-booking-schedule")]
        public async Task<IActionResult> ListDayBookingScheduleAppAsync([FromQuery] BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.BookingScheuleApp.Queries.ListDayBookingScheduleAppQuery
            {
                BaseRequestDto = baseRequestDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }

        [SwaggerOperation(Summary = "Lấy chi tiết lịch đặt sân theo ngày cho app hội viên", Description = "")]
        [HttpGet("detail-day-booking-schedule")]
        public async Task<IActionResult> DetailDayBookingScheduleAppAsync( [FromQuery] string code, [FromQuery] uint? member_id, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.BookingScheuleApp.Queries.DetailDayBookingScheduleAppQuery
            {
                Code = code,
                MemberId = member_id,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Lấy hạng cho app hội viên", Description = "")]
        [HttpGet("member-rank")]
        public async Task<IActionResult> GetMembershipRankAppAsync([FromQuery] uint? member_id = 46574u)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.BookingScheuleApp.Queries.GetMembershipRankAppQuery
            {
               
                member_id = member_id
            });
            return Content(result, "application/json");
        }
    }
}
