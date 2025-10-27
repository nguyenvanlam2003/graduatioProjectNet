using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Share.Enums;

namespace GolfService.Application.Common.Interfaces.Booking_pitch
{
    public interface IDayBookingScheduleRepositories
    {
        // booking schedule event
        Task<string> BookingScheduleEventAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> AddMemberBookingScheduleEventAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> UpdateBookingScheduleEventAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> PaymentTicketEventAsync(PaymentTicketEventReqDto request, CancellationToken cancellation);
        // booking schedule month
        Task<string> BookingScheduleCycleMonthAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> BookingScheduleFixedMonthAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> UpdateBookingScheduleCycleMonthAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> UpdateBookingScheduleFixedMonthAsync(BookingScheduleDto request, CancellationToken cancellation);

        Task<string> UpdateBookingScheduleMonthChildAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> DeleteBookingScheduleMonthChildAsync(int id, string code,CancellationToken cancellation);
        Task<string> ChangeBookingScheduleMonthChildAsync(int id, string code, BookingScheduleChildAction action , CancellationToken cancellation );
        Task<string> MoveBookingScheduleAsync(MoveScheduleReqDto moveScheduleReqDto, CancellationToken cancellation);


        // booking schedule day
        Task<string> VisualDayBookingScheduleAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> FlexibleBookingScheduleAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> QuickBookingDayScheduleAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> UpdateVisualDayBookingScheduleAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> UpdateFlexibleBookingScheduleAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> UpdateQuickBookingDayScheduleAsync(BookingScheduleDto request, CancellationToken cancellation);

        // other
        Task<string> VerifyPaymentAdminAsync(VerifyPaymentAdminReqDto verifyPaymentAdminReqDto, CancellationToken cancellation);
        Task<string> ViewBookingScheduleAsync(string start_date, string end_date, uint branch_id ,CancellationToken cancellation);
        Task<string> CancelBookingScheduleAsync(CancelReqDto cancelReqDto, CancellationToken cancellation);
        Task<string> PaymentBookingScheduleASync(PaymentBookingScheduleReqDto paymentBookingScheduleReqDto, CancellationToken cancellation);
        
    }
}
