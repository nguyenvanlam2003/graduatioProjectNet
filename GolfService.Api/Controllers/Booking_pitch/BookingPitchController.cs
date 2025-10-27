using System.ComponentModel.DataAnnotations;
using System.Threading;
using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Booking_pitchs.DayBookingSchedule.Command;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Dtos.Line.RequestDto;
using MassTransit.Internals.GraphValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.Booking_pitch
{
    [Route("api/golf/booking-pitch/")]
    [ApiController]
    public class Booking_pitch : BaseApiController
    {
        [SwaggerOperation(Summary = "Đặt lịch ngày trực quan", Description = "")]
        [HttpPost("visual-day-booking-schedule")]
        public async Task<IActionResult> VisualDayBookingScheduleAsync([FromBody] BookingScheduleDto visualDayScheduleDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new VisualDayBookingScheduleCommand
            {
                visualDayScheduleDto = visualDayScheduleDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Đặt lịch ngày linh hoạt", Description = "")]
        [HttpPost("flexible-day-booking-schedule")]
        public async Task<IActionResult> FlexibleDayBookingScheduleAsync([FromBody] BookingScheduleDto flexibleDayScheduleDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new FlexibleBookingDayScheduleCommand
            {
                flexibleDayScheduleDto = flexibleDayScheduleDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Đặt lịch ngày nhanh", Description = "")]
        [HttpPost("quick-booking-day-schedule")]
        public async Task<IActionResult> QuickBookingDayScheduleAsync([FromBody] BookingScheduleDto quickBookingDayScheduleDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new QuickBookingDayScheduleCommand
            {
                quickBookingDayScheduleDto = quickBookingDayScheduleDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Đặt lịch ngày theo chu kỳ tháng", Description = "")]
        [HttpPost("booking-schedule-cycle-month")]
        public async Task<IActionResult> BookingScheduleCycleMonthAsync([FromBody] BookingScheduleDto bookingScheduleCycleMonthDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.BookingScheduleCycleMonthCommand
            {
                bookingScheduleCycleMonth = bookingScheduleCycleMonthDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Đặt lịch ngày theo tháng cố định", Description = "")]
        [HttpPost("booking-schedule-fixed-month")]
        public async Task<IActionResult> BookingScheduleFixedMonthAsync([FromBody] BookingScheduleDto bookingScheduleFixedMonthDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.BookingScheduleFixedMonthCommand
            {
                bookingScheduleFixedMonthDto = bookingScheduleFixedMonthDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Đặt lịch ngày sự kiện", Description = "")]
        [HttpPost("booking-schedule-event")]
        public async Task<IActionResult> BookingScheduleEventAsync([FromBody] BookingScheduleDto bookingScheduleEventDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.BookingScheduleEventCommand
            {
                bookingScheduleEventDto = bookingScheduleEventDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Thêm vé hội viên vào sự kiện", Description = "")]
        [HttpPost("add-member-booking-event")]
        public async Task<IActionResult> AddMemberBookingEventAsync([FromBody] BookingScheduleDto addMemberBookingEventDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.AddMemeberBookingEventCommand
            {
                addMemberBookingEventDto = addMemberBookingEventDto,
                cancellation = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Thanh toán đặt lịch ", Description = "")]
        [HttpPost("payment-booking-schedule")]
        public async Task<IActionResult> PaymentBookingScheduleAsync([FromBody] PaymentBookingScheduleReqDto paymentBookingScheduleReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.PaymentBookingScheduleCommand
            {
                paymentBookingScheduleReqDto = paymentBookingScheduleReqDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Thanh toán vé sự kiện ", Description = "")]
        [HttpPost("payment-ticket-event")]
        public async Task<IActionResult> PaymentTicketEventAsync([FromBody] PaymentTicketEventReqDto paymentTicketEventReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.PaymentTicketEnvetCommand
            {
                Request = paymentTicketEventReqDto,
                Cancellation = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Xác nhận thanh toán admin", Description = "")]
        [HttpPost("verify-payment-admin")]
        public async Task<IActionResult> VerifyPaymentAdminAsyn([FromBody] VerifyPaymentAdminReqDto verifyPaymentAdminReqDto , CancellationToken cancellation)
        {
            var result = await Mediator.Send(new VerifyPaymentAdminCommand
            {
                VerifyPaymentAdminReqDto = verifyPaymentAdminReqDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Chuyển lịch con trong đặt lịch tháng", Description = "")]
        [HttpPost("move-schedule-month-child")]
        public async Task<IActionResult> MoveScheduleChildAsync([FromBody] MoveScheduleReqDto moveScheduleReqDto , CancellationToken cancellation)
        {
            var result = await Mediator.Send(new MoveBookingScheduleCommand
            {
                moveScheduleReqDto = moveScheduleReqDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }

        [SwaggerOperation(Summary = "Sửa đặt lịch trực quan", Description = "")]
        [HttpPut("update-visual-booking-schedule")]
        public async Task<IActionResult> UpdateVisualDayBookingScheduleAsync([FromBody] BookingScheduleDto updateVisualDayScheduleDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.UpdateVisualDayBookingScheduleCommand
            {
                updateVisualDayBookingScheduleDto = updateVisualDayScheduleDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa đặt lịch ngày linh hoạt", Description = "")]
        [HttpPut("update-flexible-booking-schedule")]
        public async Task<IActionResult> UpdateFlexibleBookingScheduleAsync([FromBody] BookingScheduleDto updateFlexibleDayScheduleDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.UpdateFlexibleBookingDayScheduleCommand
            {
                updateFlexibleBookingDayDto = updateFlexibleDayScheduleDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa đặt lịch ngày nhanh", Description = "")]
        [HttpPut("update-quick-booking-schedule")]
        public async Task<IActionResult> UpdateQuickBookingDayScheduleAsync([FromBody] BookingScheduleDto updateQuickBookingDayScheduleDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.UpdateQuickBookingDayScheduleCommand
            {
                updateQuickBookingDayDto = updateQuickBookingDayScheduleDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa đặt lịch ngày theo chu kỳ tháng", Description = "")]
        [HttpPut("update-booking-schedule-cycle-month")]
        public async Task<IActionResult> UpdateBookingScheduleCycleMonthAsync([FromBody] BookingScheduleDto updateBookingScheduleCycleMonthDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.UpdateBookingScheduleCycleMonthCommand
            {
                updateBookingScheduleCycleMonthDto = updateBookingScheduleCycleMonthDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa đặt lịch ngày theo tháng cố định", Description = "")]
        [HttpPut("update-booking-schedule-fixed-month")]
        public async Task<IActionResult> UpdateBookingScheduleFixedMonthAsync([FromBody] BookingScheduleDto updateBookingScheduleFixedMonthDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.UpdateBookingScheduleFixedMonthCommand
            {
                updateBookingScheduleFixedMonthDto = updateBookingScheduleFixedMonthDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa đặt lịch sự kiện", Description = "")]
        [HttpPut("update-booking-schedule-event")]
        public async Task<IActionResult> UpdateBookingScheduleEventAsync([FromBody] BookingScheduleDto updateBookingScheduleEventDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.UpdateBookingScheduleEventCommand
            {
                updateBookingScheduleEventDto = updateBookingScheduleEventDto,
                cancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Hủy lịch đặt", Description = "")]
        [HttpPut("cancel-booking-schedule")]
        public async Task<IActionResult> CancelBookingScheduleAsync([FromBody] CancelReqDto cancelReqDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.CancelBookingScheduleCommand
            {
                CancelReqDto = cancelReqDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Sửa lịch con trong đặt lịch tháng", Description = "")]
        [HttpPut("update-booking-schedule-month-child")]
        public async Task<IActionResult> UpdateBookingScheduleMonthChildAsync([FromBody] BookingScheduleDto updateBookingScheduleMonthChildDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.UpdateBookingScheduleMonthChildCommand
            {
                BookingScheduleDto = updateBookingScheduleMonthChildDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary ="Thay đổi trạng thái lịch con: hủy/khôi phục " , Description ="")]
        [HttpPut("change-booking-schedule-month-child")]
        public async Task<IActionResult> ChangeBookingScheduleMonthChildAsync([FromBody] ChangeBookingScheduleMonthChildCommand request , CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(request, cancellationToken );
            return Content(result, "application/json");
        }
        //[SwaggerOperation (Summary ="Xóa lịch con trong tháng" )]
        //[HttpDelete("delete-booking-schedule-month-child")]
        //public async Task<IActionResult> DeleteBookingScheduleMonthChildAsync([FromQuery, SwaggerParameter("ID của lịch con cần xóa", Required = true)] int id,
        //                                                                        [FromQuery, SwaggerParameter("Mã code của lịch", Required = true)] string code, CancellationToken cancellation)
        //{
        //    var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Command.DeleteBookingScheduleMonthChildCommand
        //    {
        //        id  = id ,
        //        code = code ,
        //        CancellationToken = cancellation
        //    });
        //    return Content(result, "application/json");
        //}

        [SwaggerOperation(Summary = "Lấy sân đã có lịch", Description = "")]
        [HttpGet("view-booking-schedule")]
        public async Task<IActionResult> ViewBookingScheduleAsync([FromQuery][Required] string start_date, [FromQuery][Required] string end_date, CancellationToken cancellation, [FromQuery][Required] uint branch_id = 1 )
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Queries.ViewBookingScheduleQuery
            {
                start_date = start_date,
                end_date = end_date,
                branch_id = branch_id
            }, cancellation);
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Danh sách đặt lịch", Description = "")]
        [HttpGet("list-booking-schedule")]
        public async Task<IActionResult> ListBookingScheduleAsync([FromQuery] BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Queries.ListDayBookingScheduleQuery
            {
                BaseRequestDto = baseRequestDto,
            }, cancellation);
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Chi tiết đặt lịch", Description = "")]
        [HttpGet("detail-booking-schedule")]
        public async Task<IActionResult> DetailBookingScheduleAsync([FromQuery] string code, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.DayBookingSchedule.Queries.DetailDayBookingScheduleQuery
            {
                code = code,
            }, cancellation);
            return Content(result, "application/json");
        }
        // list bookings currently visible on the app (is_app = 1), reusing the same query
        [SwaggerOperation(Summary = "Lấy danh sách hội viên yêu cầu xác nhận thanh toán", Description = "")]
        [HttpGet("list-request-verify-payment")]
        public async Task<IActionResult> ListRequestVerifyPaymentAsync([FromQuery] BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new Application.Booking_pitchs.BookingScheuleApp.Queries.ListAppBookingScheduleAppQuery
            {
                BaseRequestDto = baseRequestDto,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }

    }
}
