using System.Data;
using System.Text.RegularExpressions;
using Dapper;
using GolfService.Application.Common.Interfaces.ReleaseOfLiability;

namespace GolfService.Infrastructure.Persistence.Repositories.ReleaseOfLiability
{
    public class MemberRepository : IMemberRepository
    {
        private readonly IDbConnection _db;

        public MemberRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<int> CreateMemberAsync(CreateMemberDto dto, CancellationToken cancellationToken)
        {
            // Split full name into first_name and last_name
            var (firstName, lastName) = SplitFullName(dto.FullName);

            // Generate member code
            var code = await GenerateMemberCodeAsync(dto.TenantId);

            var sql = @"INSERT INTO members 
                (code, full_name, first_name, last_name, birthday, email, tel, contact_name, contact_tel, 
                 tenant_id, enable, created_at, updated_at)
                VALUES 
                (@Code, @FullName, @FirstName, @LastName, @Birthday, @Email, @Tel, @ContactName, @ContactTel, 
                 @TenantId, 1, NOW(), NOW());
                SELECT LAST_INSERT_ID();";

            var memberId = await _db.ExecuteScalarAsync<int>(sql, new
            {
                Code = code,
                FullName = dto.FullName,
                FirstName = firstName,
                LastName = lastName,
                Birthday = dto.Birthday,
                Email = dto.Email,
                Tel = dto.PhoneNumber,
                ContactName = dto.ContactName,
                ContactTel = dto.ContactTel,
                TenantId = dto.TenantId
            });

            return memberId;
        }

        private (string firstName, string lastName) SplitFullName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return (string.Empty, string.Empty);

            var parts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                return (string.Empty, string.Empty);

            if (parts.Length == 1)
                return (string.Empty, parts[0]);

            var lastName = parts[^1];
            var firstName = string.Join(" ", parts[..^1]);

            return (firstName, lastName);
        }

        private async Task<string> GenerateMemberCodeAsync(int tenantId)
        {
            const string prefix = "HV";
            const int codeLength = 6;
            
            int lengthCode = codeLength + prefix.Length;
            
            var existingCodes = await _db.QueryAsync<string>(
                @"SELECT code 
                  FROM members 
                  WHERE code LIKE @Prefix 
                  AND tenant_id = @TenantId 
                  AND code IS NOT NULL
                  ORDER BY code DESC 
                  LIMIT 500",
                new { Prefix = $"{prefix}%", TenantId = tenantId });

            var arrCodeNumber = new List<int>();
            foreach (var val in existingCodes)
            {
                if (!string.IsNullOrEmpty(val) && val.StartsWith(prefix))
                {
                    var numberPart = val.Substring(prefix.Length);
                    if (int.TryParse(numberPart, out int number))
                    {
                        arrCodeNumber.Add(number);
                    }
                }
            }

            int maxOldCode = arrCodeNumber.Any() ? arrCodeNumber.Max() : 0;
            maxOldCode += 1;

            bool isOverflow = maxOldCode.ToString().Length > codeLength;
            string newCode;
            
            if (!isOverflow)
            {
                newCode = $"{prefix}{maxOldCode.ToString().PadLeft(codeLength, '0')}";
            }
            else
            {
                newCode = $"{prefix}{maxOldCode}";
            }

            return newCode;
        }
    }
}
