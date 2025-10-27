using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Infrastructure.Helper.Common;

namespace GolfService.Infrastructure.Helper.booking_pitchs
{
    public static class SaveNewMember
    {
        public static async Task<uint> SaveNewMemberAsync(BookingScheduleDto bookingScheduleDto, IDbConnection _dbConnection)
        {
            var fullName = bookingScheduleDto.member_name?.Trim();

            string firstName = "";
            string lastName = "";

            if (!string.IsNullOrEmpty(fullName))
            {
                var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 1)
                {
                    lastName = parts[^1]; // phần cuối cùng
                    firstName = string.Join(" ", parts.Take(parts.Length - 1)); // các phần còn lại
                }
                else
                {
                    // Trường hợp chỉ có 1 từ (ví dụ: "Hào") thì gán vào firstName, để lastName rỗng
                    lastName = parts[0];
                    firstName = "";
                }
            }
            if (string.IsNullOrEmpty(bookingScheduleDto.member_code) || bookingScheduleDto.member_code == "string")
            {
                bookingScheduleDto.member_code = CodeGenerator.GenerateCode();
            }

            var sql = @"INSERT INTO members (code,tenant_id, first_name,last_name,full_name, tel, employee_id, user_id, branch_id) 
                        VALUES (@code,@tenant_id,@first_name , @last_name,@full_name, @tel, @employee_id, @user_id , @branch_id);
                        
                        SELECT LAST_INSERT_ID();";
            var parameters = new
            {
                code = bookingScheduleDto.member_code,
                tenant_id = bookingScheduleDto.tenant_id,
                first_name = firstName,
                last_name = lastName,
                full_name = fullName,
                tel = bookingScheduleDto.tel,
                employee_id = bookingScheduleDto.employee_id,
                user_id = bookingScheduleDto.user_id,
                branch_id = bookingScheduleDto.branch_id
            };
            var memberId = await _dbConnection.ExecuteScalarAsync<uint>(sql, parameters);
            return memberId;
        }
        public static async Task<uint> UpdateMemberAsync(BookingScheduleDto bookingScheduleDto, IDbConnection _dbConnection)
        {

            var sql = @"UPDATE members
                        SET tel = @tel, updated_at = NOW()
                        WHERE id = @id;
                       select @id";
            var parameters = new
            {
                id = bookingScheduleDto.member_id,
                tel = bookingScheduleDto.tel,
            };
            var memberId = await _dbConnection.ExecuteScalarAsync<uint>(sql, parameters);
            return memberId;

        }
    }
}
