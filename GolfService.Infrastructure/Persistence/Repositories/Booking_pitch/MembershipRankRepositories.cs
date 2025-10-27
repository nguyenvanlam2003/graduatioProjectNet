using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AutoMapper.Execution;
using Dapper;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Dtos.MembershipRanks.RequestDto;
using GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.RequestDto;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Infrastructure.Helper.MembershipRanks;
using GolfService.Share.SeeWork;
using MediatR;
using Microsoft.AspNetCore.Http;
using static MassTransit.ValidationResultExtensions;

namespace GolfService.Infrastructure.Persistence.Repositories.Booking_pitch
{
    public class MembershipRankRepositories : IMembershipRankRepositories
    {
        private readonly IDbConnection _dbConnection;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public MembershipRankRepositories(IDbConnection dbConnection, IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
            _dbConnection = dbConnection;
        }
        public async Task<string> AddMembershipRankAsync(List<MemberShipRankReqDto> memberShipRankReqDto, CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " member_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    memberShipRankReqDto.ForEach(dto =>
                    {
                        dto.tenant_id = !string.IsNullOrEmpty(header.TenantId)
                            ? uint.Parse(header.TenantId)
                            : null;
                    });
                }
                // kiểm tra số tiển tối thiểu và tối đa của hạng hội viên
                foreach (var dto in memberShipRankReqDto)
                {
                    if (dto.min_amount > dto.max_amount)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = $"Hạng '{dto.name}' có số tiền tối thiểu lớn hơn số tiền tối đa.";
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                    var checkConflict = await CheckMembershipRank.CheckAsync(dto, _dbConnection);
                    if (checkConflict != "ok")
                    {
                        return checkConflict;
                    }
                }

                // Bắt đầu giao dịch
                if (_dbConnection.State != ConnectionState.Open)
                {
                    _dbConnection.Open();
                }
                using (var transaction = _dbConnection.BeginTransaction())
                {
                    try
                    {

                        string sql = @" INSERT INTO membership_rank 
                                        (name, description, discount, discount_type ,min_amount, max_amount, tenant_id, branch_id) 
                                        VALUES (@name, @description, @discount,@discount_type, @min_amount, @max_amount, @tenant_id, @branch_id);";

                        // Lặp qua list để insert
                        foreach (var item in memberShipRankReqDto)
                        {
                            _dbConnection.Execute(sql, new
                            {
                                item.name,
                                item.description,
                                item.discount,
                                item.discount_type,
                                item.min_amount,
                                item.max_amount,
                                item.tenant_id,
                                item.branch_id
                            }, transaction);
                        }

                        transaction.Commit();
                        _dbConnection.Close();


                        return JsonSerializer.Serialize(new
                        {
                            meta = new { status_code = 0, message = "Thêm thành công" },
                            data = memberShipRankReqDto
                        });
                    }
                    catch (Exception ex)
                    {
                        // Rollback giao dịch nếu có lỗi
                        transaction.Rollback();
                        _dbConnection.Close();
                        metaResponse.status_code = 1;
                        metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message;
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }

                }
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> DeleteMembershipRankAsync(uint id, CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " member_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                int memberRankExits = await _dbConnection.ExecuteScalarAsync<int>(@"select count(mr.id) from membership_rank mr  where mr.id = @Id", new { Id = id });
                if (memberRankExits == 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy hạng hội viên với ID: " + id;
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                string deleteQuery = @"DELETE FROM membership_rank WHERE id = @Id";
                var deleteMemberRank = await _dbConnection.ExecuteAsync(deleteQuery, new { Id = id });
                if (deleteMemberRank == 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không thể xóa hạng hội viên với ID: " + id;
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }

                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = new List<object>()
                });

            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> GetMembershipRankByIdAsync(uint id, CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                uint? tenant_id = 1;
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " member_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    tenant_id = !string.IsNullOrEmpty(header.TenantId)
                        ? uint.Parse(header.TenantId)
                        : null;
                }
                string memberRankQuery = @"select mr.id , mr.name ,mr.min_amount, mr.max_amount,
                                            mr.discount, mr.discount_type, mr.description, mr.is_active,
                                            mr.tenant_id, mr.branch_id
                                            from membership_rank mr  where mr.id = @Id and mr.tenant_id = @TenantId";
                var parameters = new DynamicParameters();
                parameters.Add("@Id", id);
                parameters.Add("@TenantId", tenant_id); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu
                var memberRank = await _dbConnection.QueryFirstOrDefaultAsync<MemberShipRankReqDto>(memberRankQuery, parameters);
                if (memberRank == null)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy hạng hội viên với ID: " + id;
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                var result = new
                {
                    meta = metaResponse,
                    data = memberRank
                };
                return JsonSerializer.Serialize(result);
            }
            catch (Exception ex)
            {
                metaResponse.status_code = 1;
                metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message;
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = new List<object>()
                });
            }
            throw new NotImplementedException();
        }

        public async Task<string> ListMembershipRankAsync(CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                uint? tenant_id = 1;
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " member_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    tenant_id = !string.IsNullOrEmpty(header.TenantId)
                    ? uint.Parse(header.TenantId)
                        : null;
                }


                string memberRankQuery = @"select mr.id , mr.name ,mr.min_amount, mr.max_amount,
                                            mr.discount, mr.discount_type, mr.description, mr.is_active,
                                            mr.tenant_id, mr.branch_id
                                            from membership_rank mr  where mr.tenant_id = @TenantId
                                            order by mr.created_at ";
                var parameters = new DynamicParameters();
                parameters.Add("@TenantId", tenant_id); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu

                var memberRanks = await _dbConnection.QueryAsync<MemberShipRankReqDto>(memberRankQuery, parameters);
                var result = new
                {
                    meta = metaResponse,
                    data = memberRanks
                };

                return JsonSerializer.Serialize(result);
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> UpdateMembershipRankAsync(MemberShipRankReqDto memberShipRankReqDto, CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " member_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    memberShipRankReqDto.tenant_id = !string.IsNullOrEmpty(header.TenantId)
                            ? uint.Parse(header.TenantId)
                            : null;
                }
                // kiểm tra số tiển tối thiểu và tối đa của hạng hội viên

                if (memberShipRankReqDto.min_amount > memberShipRankReqDto.max_amount)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = $"Hạng '{memberShipRankReqDto.name}' có số tiền tối thiểu lớn hơn số tiền tối đa.";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                var checkConflict = await CheckMembershipRank.CheckAsync(memberShipRankReqDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                // Bắt đầu giao dịch
                if (_dbConnection.State != ConnectionState.Open)
                {
                    _dbConnection.Open();
                }
                using (var transaction = _dbConnection.BeginTransaction())
                {
                    try
                    {
                        string sql = @" UPDATE membership_rank
                                        SET 
                                            name = @name,
                                            description = @description,
                                            discount = @discount,
                                            discount_type = @discount_type,
                                            min_amount = @min_amount,
                                            max_amount = @max_amount,
                                            tenant_id = @tenant_id,
                                            branch_id = @branch_id
                                        WHERE id = @id;";

                        var updateExcute = await _dbConnection.ExecuteAsync(sql, memberShipRankReqDto, transaction);

                        if (updateExcute == 0)
                        {
                            metaResponse.status_code = 1;
                            metaResponse.message = "Không tìm thấy hạng hội viên với ID: " + memberShipRankReqDto.id;
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }
                        transaction.Commit();
                        _dbConnection.Close();


                        return JsonSerializer.Serialize(new
                        {
                            meta = new { status_code = 0, message = "update thành công" },
                            data = memberShipRankReqDto
                        });
                    }
                    catch (Exception ex)
                    {
                        // Rollback giao dịch nếu có lỗi
                        transaction.Rollback();
                        _dbConnection.Close();
                        metaResponse.status_code = 1;
                        metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message;
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }

                }
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> LevelUpMembershipAsync(uint id, CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                uint? tenant_id = 1;
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " member_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    tenant_id = !string.IsNullOrEmpty(header.TenantId)
                        ? uint.Parse(header.TenantId)
                        : null;
                }

                // xử lý dữ liệu 

                string selectTotalAmountMember = @"with all_data as (
                                                SELECT m.id as member_id,m.tel,
                                                gi.id  as record_id ,
                                                COALESCE(gi.total_money,0) as amount,
                                                'gym' as source  from members m  
                                                left join gym_incomes gi on gi.member_id =m.id 
                                                where m.tenant_id = @tenant_id
                                                union all
                                                select m.id as member_id, m.tel,tp.id as record_id,
                                                COALESCE(case 
	                                                when tp.payment_type = 'in_come' then tp.amount else 0 - tp.amount
                                                end,0) as amount , 'transaction' as source  from members m
                                                join customers c on c.subject_id = m.id and c.subject_type ='App\\Models\\Member\\Member'
                                                left join transactions t on t.customer_id = c.id 
                                                left join transaction_payments tp on tp.transaction_id = t.id
                                                where m.tenant_id =@tenant_id   )
                                                select  member_id, tel, sum(amount) as amount  from all_data  where member_id = @MemberId
                                                group by member_id ";

                string selectMembershipRank = @"select mr.id , mr.name ,mr.min_amount, mr.max_amount
                                            from membership_rank mr 
                                            where mr.tenant_id = @tenant_id and mr.is_active = 1 ";

                var parameters = new DynamicParameters();
                parameters.Add("@MemberId", id);
                parameters.Add("@tenant_id", tenant_id); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu

                dynamic rawTotalAmountMember;
                List<MemberShipRankReqDto> rawMembershipRanks;
                string sql = selectTotalAmountMember + ";" + selectMembershipRank;
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    rawTotalAmountMember = await multi.ReadFirstOrDefaultAsync();
                    rawMembershipRanks = (await multi.ReadAsync<MemberShipRankReqDto>()).ToList();

                }
                if (rawTotalAmountMember == null)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy thành viên với ID: " + id;
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                // bỏ chỗ này 
                if (string.IsNullOrEmpty(rawTotalAmountMember.tel))
                {
                    metaResponse.status_code = 0;
                    metaResponse.message = "Đây là khách lẻ vui lòng cập nhật số điện thoại để trở thành hội viên";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }

                // Tổng tiền hội viên
                decimal totalAmount = rawTotalAmountMember?.amount ?? 0;
                // Tìm rank phù hợp
                var matchedRank = rawMembershipRanks.FirstOrDefault(r =>
                    totalAmount >= r.min_amount && totalAmount < r.max_amount
                );
                if (matchedRank == null)
                {
                    if (matchedRank == null)
                    {
                        // Lấy rank có max_amount nhỏ hơn hoặc bằng totalAmount và gần nhất
                        matchedRank = rawMembershipRanks
                            .Where(r => r.max_amount <= totalAmount)
                            .OrderByDescending(r => r.max_amount)
                            .FirstOrDefault();

                        // Nếu vẫn null (tức totalAmount nhỏ hơn tất cả min_amount) thì lấy rank nhỏ nhất
                        if (matchedRank == null)
                            matchedRank = rawMembershipRanks.OrderBy(r => r.min_amount).FirstOrDefault();
                    }
                }

                // Bắt đầu giao dịch
                if (_dbConnection.State != ConnectionState.Open)
                {
                    _dbConnection.Open();
                }
                using (var transaction = _dbConnection.BeginTransaction())
                {
                    try
                    {

                        var updateMembershipRank = await _dbConnection.ExecuteAsync(
                                                @"UPDATE members 
                                                SET level = @level_id 
                                                WHERE id = @MemberId  ",
                                                new { level_id = matchedRank.id, MemberId = rawTotalAmountMember.member_id }, transaction);

                        transaction.Commit();
                        _dbConnection.Close();

                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                        });
                    }
                    catch (Exception ex)
                    {
                        // Rollback giao dịch nếu có lỗi
                        transaction.Rollback();
                        _dbConnection.Close();
                        metaResponse.status_code = 1;
                        metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message;
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }

                }


            }
            catch (Exception ex)
            {
                metaResponse.status_code = 1;
                metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message;
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = new List<object>()
                });
            }
            throw new NotImplementedException();
        }
    }
}
