using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Dtos.Booking_pitch.Response;
using GolfService.Infrastructure.Notifications;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace GolfService.Infrastructure.Helper.booking_pitchs;
public static class CancelBookingScheduleApp
{
    public static async Task Execute(IDbConnection _dbConnection, string? StartDate = "", string? EndDate = "", string whereQuery = "", string? code = "", uint UserId = 21)
    {
        string listIdOverdueQuery = @"select bp.id, bp.member_id , bp.parent_id , bp.code , bp.is_event 
                                    from booking_pitches bp
                                    where bp.is_app =1  AND bp.payment_status_app = 'unpaid' and bp.is_cancel=0 
                                     AND bp.created_at < NOW() - INTERVAL 6 MINUTE  ";

        if (string.IsNullOrEmpty(StartDate) || string.IsNullOrEmpty(EndDate))
        {
            whereQuery = " ";
        }

        if (!string.IsNullOrEmpty(code))
        {
            whereQuery = " AND bp.code = @code";
        }
        var listOverdueRaw = await _dbConnection.QueryAsync<CancelAppResDto>(listIdOverdueQuery + whereQuery,
            new { StartDate = $"{StartDate} 00:00:00", EndDate = $"{EndDate} 23:59:59", code = code });

        var listIdOverdueRaw = listOverdueRaw.Select(x => (uint)x.id).ToList();
        var filteredList = listOverdueRaw.Where(x =>
           (x.is_event == 0 && x.parent_id == null) ||
           (x.is_event == 1 && x.parent_id != null)
        ).ToList();
        // Bắt đầu giao dịch
        if (_dbConnection.State != ConnectionState.Open)
        {
            _dbConnection.Open();
        }
        using (var transaction = _dbConnection.BeginTransaction())
        {
            try
            {
                string updateQuery = @"UPDATE booking_pitches 
                                   SET is_cancel = 1 
                                   WHERE id IN @Ids";

                await _dbConnection.ExecuteAsync(updateQuery, new { Ids = listIdOverdueRaw }, transaction);

                Console.WriteLine($"Đã cập nhật {listIdOverdueRaw.Count()} booking thành công. [" + string.Join(",", listIdOverdueRaw) + "]");
                transaction.Commit();
                _dbConnection.Close();
            }
            catch (Exception ex)
            {
                // Nếu có lỗi thì rollback
                transaction.Rollback();
                _dbConnection.Close();
                Log.Error("Lỗi khi cập nhật trạng thái hủy booking.", ex);
                throw;
            }
        }

       
        // AFTER successful commit and before returning (re-open connection if needed for notification)
        try
        {
            if (_dbConnection.State != System.Data.ConnectionState.Open)
                _dbConnection.Open();

            // Simple heuristic: send booking_created notification to main member if available
            foreach (var item in filteredList)
            {
                if (item.member_id.HasValue)
                {
                    // Build a lightweight message
                    var notificationService = new FirebaseNotificationService(_dbConnection,
                        new ConfigurationBuilder()
                            .AddJsonFile("appsettings.json", optional: true)
                            .AddEnvironmentVariables()
                    .Build());

                    await notificationService.SendBookingCanceledAsync(
                        bookingId: item.id,
                        memberId: item.member_id.Value,
                        causerUserId:  UserId,
                        title: "Lịch của bạn đã bị hủy",
                        body: $"Mã lịch: {item.code}",
                        ct: CancellationToken.None);
                }
            }
        }
        catch { /* swallow notification errors */ }
    }
}
