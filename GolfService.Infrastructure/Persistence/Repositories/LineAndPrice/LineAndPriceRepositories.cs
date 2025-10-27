using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Line.RequestDto;
using GolfService.Application.Common.Interfaces.Line;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Infrastructure.Persistence.Repositories.Booking_pitch;
using GolfService.Share.SeeWork;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using static MassTransit.ValidationResultExtensions;

namespace GolfService.Infrastructure.Persistence.Repositories.LineAndPrice
{
    public class LineAndPriceRepositories : ILineAndPriceRepositories
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IDbConnection _dbConnection; // Assuming you have a way to get the database connection
        private readonly ILogger<LineAndPriceRepositories> _logger;
        public LineAndPriceRepositories(IHttpContextAccessor httpContextAccessor, IDbConnection dbConnection, ILogger<LineAndPriceRepositories> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _dbConnection = dbConnection;
            _logger = logger;
        }
        public async Task<string> AddLineAsync(LineReqDto addLineReqDto, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }


                }
                else
                {
                    addLineReqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                }
                if (string.IsNullOrEmpty(addLineReqDto.code) || addLineReqDto.code == "string")
                {
                    addLineReqDto.code = CodeGenerator.GenerateCode();
                }
                string insertLineQuery = @"INSERT INTO line_list (code, name, tenant_id, branch_id, category_id, description) 
                                        VALUES (@code, @name, @tenant_id, @branch_id, @category_id, @description)";

                // Giả sử bạn có một phương thức để thực hiện truy vấn SQL
                var result = await _dbConnection.ExecuteAsync(insertLineQuery, addLineReqDto);
                if (result <= 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Thêm sân thất bại.";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = addLineReqDto
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> AddLinePriceAsync(LinePriceReqDto addLinePriceReqDto, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }


                }
                else
                {
                    addLinePriceReqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                }

                string checkOverlapQuery = @"SELECT * FROM booking_pitch_prices
                                            WHERE tenant_id = @tenant_id and branch_id = @branch_id
                                              AND category_id = @category_id
                                              AND (
                                                    (is_mon = 1 AND @is_mon = 1) OR
                                                    (is_tus = 1 AND @is_tus = 1) OR
                                                    (is_wed = 1 AND @is_wed = 1) OR
                                                    (is_thurs = 1 AND @is_thurs = 1) OR
                                                    (is_fri = 1 AND @is_fri = 1) OR
                                                    (is_sat = 1 AND @is_sat = 1) OR
                                                    (is_sun = 1 AND @is_sun = 1)
                                                  )
                                               AND(
                                                        time_from < time_to AND 
                                                        @time_from < time_to AND 
                                                        @time_to > time_from
                                                   )";

                var existed = await _dbConnection.QueryAsync(checkOverlapQuery, addLinePriceReqDto);
                if (existed.Any())
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Khung giờ đã tồn tại hoặc bị chồng lắp với lịch khác";
                    // ❌ Trùng giờ và trùng ngày
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        request = addLinePriceReqDto,
                        data = existed
                    });
                }
                string insertLinePriceQuery = @"INSERT INTO booking_pitch_prices (name, price, tenant_id, category_id, time_from, time_to, is_mon, is_tus, is_wed, is_thurs, is_fri, is_sat, is_sun,created_at, updated_at,branch_id) 
                                        VALUES (@name, @price, @tenant_id, @category_id, @time_from, @time_to, @is_mon, @is_tus, @is_wed, @is_thurs, @is_fri, @is_sat, @is_sun,NOW(),NOW(),@branch_id)";

                var timeFrom = TimeSpan.Parse(addLinePriceReqDto.time_from);
                var timeTo = TimeSpan.Parse(addLinePriceReqDto.time_to);
                await _dbConnection.ExecuteAsync(insertLinePriceQuery, addLinePriceReqDto);

                //var result = await _dbConnection.ExecuteAsync(insertLinePriceQuery, addLinePriceReqDto);
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = addLinePriceReqDto
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> DeleteLineAsync(uint id, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                string deleteLineQuery = @"DELETE FROM line_list WHERE id = @id";
                var result = await _dbConnection.ExecuteAsync(deleteLineQuery, new { id });
                
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                if (ex.Message.Contains("Cannot delete or update a parent row")
                && ex.Message.Contains("FOREIGN KEY (`line_id`)"))
                {
                    metaResponse.message = "Sân đang được sử dụng, không thể xóa.";
                }
                else
                {
                    metaResponse.message = ex.Message; // hoặc log kỹ thuật ở đây
                }
                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> DeleteLinePriceAsync(uint id, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                string deleteLinePriceQuery = @"DELETE FROM booking_pitch_prices WHERE id = @id";
                var result = await _dbConnection.ExecuteAsync(deleteLinePriceQuery, new { id });
                if (result <= 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Xóa bảng giá thất bại.";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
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
        }

        public async  Task<string> GetLineIdAsync(uint id, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }

                }
                // 
                string lineListQuery = @"select ll.id, ll.code, ll.name, ll.category_id, ll.tenant_id,ll.branch_id, ll.description
                       from line_list ll 
                       where ll.id = @id";
                var rawLine = await _dbConnection.QueryFirstOrDefaultAsync(lineListQuery, new { id = id });
                

                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = rawLine
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
        }

        public async Task<string> GetLinePriceAsync(uint branch_id)
        {
            MetaRespones metaResponse = new MetaRespones();
            uint tenant_id =1 ;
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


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
                string linePriceQuery = @"select  bpp.id, bpp.name,bpp.price, bpp.time_from,bpp.time_to,
                                    bpp.is_mon,bpp.is_tus,bpp.is_wed,bpp.is_thurs, bpp.is_fri ,bpp.is_sat, bpp.is_sun,
                                    c.id as category_id,c.name as category_name 
                                    from booking_pitch_prices bpp
                                    right join categories c on c.id = bpp.category_id
                                    where c.category_type ='group_pitch' and bpp.tenant_id =@tenant_id and bpp.branch_id = @branch_id";
                var rawLinePrice = await _dbConnection.QueryAsync(linePriceQuery, new { tenant_id = tenant_id, branch_id = branch_id});
                var grouped = rawLinePrice.GroupBy(x => new { x.category_id, x.category_name })
                        .Select(g => new
                        {
                            category_id = g.Key.category_id,
                            category_name = g.Key.category_name,
                            detail = g.Select(x => new
                            {
                                x.id,
                                x.name,
                                x.price,
                                x.time_from,
                                x.time_to,
                                x.is_mon,
                                x.is_tus,
                                x.is_wed,
                                x.is_thurs,
                                x.is_fri,
                                x.is_sat,
                                x.is_sun
                            }).ToList()
                        })
                        .ToList();

                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = grouped
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> GetLinePriceIdAsync(uint id, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                string linePriceQuery = @"select  bpp.id, bpp.name,bpp.price, bpp.time_from,bpp.time_to,
                                    bpp.is_mon,bpp.is_tus,bpp.is_wed,bpp.is_thurs, bpp.is_fri ,bpp.is_sat, bpp.is_sun, bpp.category_id,bpp.tenant_id
                                    from booking_pitch_prices bpp
                                    where bpp.id=@id";
                var rawLinePrice = await _dbConnection.QueryFirstOrDefaultAsync(linePriceQuery, new { id =id });
              

                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = rawLinePrice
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
        }

        public async Task<string> ListLineAsync(uint branch_id)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                uint tenant_id = 1;
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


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
                // 
                string lineListQuery = @"select ll.id, ll.code, ll.name, c.id as category_id, c.name as category_name from line_list ll 
                                    right join categories c on c.id = ll.category_id 
                                    where c.category_type ='group_pitch' and ll.tenant_id = @tenant_id and ll.branch_id=@branch_id ";
                var rawLineList = await _dbConnection.QueryAsync(lineListQuery, new {tenant_id = tenant_id, branch_id = branch_id });
                var grouped = rawLineList.GroupBy(x => new { x.category_id, x.category_name })
                                        .Select(g => new
                                        {
                                            category_id = g.Key.category_id,
                                            category_name = g.Key.category_name,
                                            detail = g.Select(x => new
                                            {
                                                x.id,
                                                x.code,
                                                x.name
                                            }).ToList()
                                        })
                                        .ToList();

                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = grouped
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
        }

        public async Task<string> UpdateLineAsync(LineReqDto updateLineReqDto, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                string updateLineQuery = @"UPDATE line_list
                                                SET 
                                                    code = @code,
                                                    name = @name,
                                                    tenant_id = @tenant_id,
                                                    branch_id = @branch_id,
                                                    category_id = @category_id,
                                                    description = @description,
                                                    updated_at = NOW()
                                                WHERE id = @id";
                var result = await _dbConnection.ExecuteAsync(updateLineQuery, updateLineReqDto);
                if (result <= 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Update sân thất bại.";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }


                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = updateLineReqDto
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
        }

        public async Task<string> UpdateLinePriceAsync(LinePriceReqDto linePriceReqDto, CancellationToken cancellationToken)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);


                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                string linePriceIdQuery = @"select * from booking_pitch_prices where  id=@id ";
                var rawLinePriceId= await _dbConnection.QueryFirstOrDefaultAsync(linePriceIdQuery, new { id = linePriceReqDto.id });
                if (rawLinePriceId == null)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy dòng giá với id đã cho.";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                if(rawLinePriceId?.time_from !=TimeSpan.Parse(linePriceReqDto.time_from) || rawLinePriceId?.time_to != TimeSpan.Parse(linePriceReqDto.time_to)
                    || rawLinePriceId?.is_mon != linePriceReqDto.is_mon || rawLinePriceId?.is_tus != linePriceReqDto.is_tus 
                    || rawLinePriceId?.is_wed != linePriceReqDto.is_wed || rawLinePriceId?.is_thurs != linePriceReqDto.is_thurs
                    || rawLinePriceId?.is_fri != linePriceReqDto.is_fri || rawLinePriceId?.is_sat != linePriceReqDto.is_sat 
                    || rawLinePriceId?.is_sun != linePriceReqDto.is_sun)
                {
                    string checkOverlapQuery = @"SELECT * FROM booking_pitch_prices
                                            WHERE tenant_id = @tenant_id and  branch_id = @branch_id
                                              AND category_id = @category_id
                                              AND (
                                                    (is_mon = 1 AND @is_mon = 1) OR
                                                    (is_tus = 1 AND @is_tus = 1) OR
                                                    (is_wed = 1 AND @is_wed = 1) OR
                                                    (is_thurs = 1 AND @is_thurs = 1) OR
                                                    (is_fri = 1 AND @is_fri = 1) OR
                                                    (is_sat = 1 AND @is_sat = 1) OR
                                                    (is_sun = 1 AND @is_sun = 1)
                                                  )
                                               AND(
                                                        time_from < time_to AND 
                                                        @time_from < time_to AND 
                                                        @time_to > time_from
                                                   )  AND id != @id ";

                    var existed = await _dbConnection.QueryAsync(checkOverlapQuery, linePriceReqDto);
                    if (existed.Any())
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Khung giờ đã tồn tại hoặc bị chồng lắp với lịch khác";
                        // ❌ Trùng giờ và trùng ngày
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            request = linePriceReqDto,
                            data = existed
                        });
                    }
                }

                string updateLinePriceQuery = @"UPDATE booking_pitch_prices
                                                SET 
                                                    name = @name,
                                                    price = @price,
                                                    tenant_id = @tenant_id,
                                                    category_id = @category_id,
                                                    time_from = @time_from,
                                                    time_to = @time_to,
                                                    is_mon = @is_mon,
                                                    is_tus = @is_tus,
                                                    is_wed = @is_wed,
                                                    is_thurs = @is_thurs,
                                                    is_fri = @is_fri,
                                                    is_sat = @is_sat,
                                                    is_sun = @is_sun,
                                                    updated_at = NOW()
                                                WHERE id = @id";

                var result = await _dbConnection.ExecuteAsync(updateLinePriceQuery, linePriceReqDto);
                if (result <= 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Update bảng giá sân thất bại.";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = linePriceReqDto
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
        }
    }
}
