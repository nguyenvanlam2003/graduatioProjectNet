using System.Data;
using System.Linq;
using System.Text;
using Dapper;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Helper.Common;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.Enums;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Kpi;

public class KpiRepositories : IKpiRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;

    public KpiRepositories(
        IDbConnection dbConnection,
        TenantProvider tenantProvider
    )
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<CreateKpiResponseDto> CreateKpiAsync(
        CreateKpiRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Business validation: Check if employees exist
        var employeeCheckSql = @"
            SELECT id 
            FROM employees 
            WHERE tenant_id = @TenantId AND id IN @EmployeeIds";
            
        var validEmployeeIds = await _dbConnection.QueryAsync<int>(employeeCheckSql, new
        {
            TenantId = tenantId,
            EmployeeIds = request.EmployeeIds
        });

        var invalidEmployeeIds = request.EmployeeIds.Except(validEmployeeIds).ToList();
        if (invalidEmployeeIds.Any())
        {
            throw new BadRequestException($"Các nhân viên sau không tồn tại trong hệ thống: {string.Join(", ", invalidEmployeeIds)}");
        }

        // Check for existing KPIs with same date range (not just with specific employees)
        var dateRangeCheckSql = @"
            SELECT COUNT(*) 
            FROM gym_kpis gk
            WHERE gk.tenant_id = @TenantId 
            AND gk.start_date = @StartDate 
            AND gk.end_date = @EndDate
            AND gk.status = 0"; // Active status

        var existingKpiCount = await _dbConnection.ExecuteScalarAsync<int>(dateRangeCheckSql, new
        {
            TenantId = tenantId,
            StartDate = request.StartDate.Date,
            EndDate = request.EndDate.Date
        });

        var warning = existingKpiCount > 0 ? 
            "Đã tồn tại KPI với cùng thời gian hiệu lực (startdate và enddate)" : null;

        // Insert main KPI record
        var insertKpiSql = @"
            INSERT INTO gym_kpis (
                tenant_id, name, description, start_date, end_date, status, 
                new_members_total, contracts_total, revenue, teaching_sessions_per_month,
                branch_id, created_at, updated_at
            ) VALUES (
                @TenantId, @Name, @Description, @StartDate, @EndDate, @Status,
                @NewMembersTotal, @ContractsTotal, @Revenue, @TeachingSessionsPerMonth,
                @BranchId, @CreatedAt, @UpdatedAt
            );
            SELECT LAST_INSERT_ID();";

        var now = DateTime.UtcNow;
        var kpiId = await _dbConnection.ExecuteScalarAsync<int>(insertKpiSql, new
        {
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description ?? string.Empty,
            StartDate = request.StartDate.Date,
            EndDate = request.EndDate.Date,
            Status = (int)(request.Status ?? KpiStatus.Active), // Convert enum to int (Active=0, Inactive=1)
            NewMembersTotal = request.NewMembersTotal,
            ContractsTotal = request.ContractsTotal,
            Revenue = request.Revenue,
            TeachingSessionsPerMonth = request.TeachingSessionsPerMonth,
            BranchId = request.BranchId,
            CreatedAt = now,
            UpdatedAt = now
        });

        // Insert employee associations in kpis_employee table
        if (request.EmployeeIds.Any())
        {
            var insertEmployeeSql = @"
                INSERT INTO kpis_employee (kpi_id, employee_id) 
                VALUES (@KpiId, @EmployeeId)";

            foreach (var employeeId in request.EmployeeIds)
            {
                await _dbConnection.ExecuteAsync(insertEmployeeSql, new
                {
                    KpiId = kpiId,
                    EmployeeId = employeeId
                });
            }
        }

        return new CreateKpiResponseDto
        {
            Id = kpiId,
            Status = "success",
            Message = "KPI được tạo thành công",
            Warning = warning,
            EmployeeIds = request.EmployeeIds
        };
    }

    public async Task<UpdateKpiResponseDto> UpdateKpiAsync(
        int id,
        UpdateKpiRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Check if KPI exists and belongs to tenant
        var existsCheckSql = @"
            SELECT COUNT(*) 
            FROM gym_kpis 
            WHERE id = @Id AND tenant_id = @TenantId";
            
        var exists = await _dbConnection.ExecuteScalarAsync<int>(existsCheckSql, new
        {
            Id = id,
            TenantId = tenantId
        });

        if (exists == 0)
        {
            throw new NotFoundException($"KPI với ID {id} không tồn tại hoặc không thuộc về tenant này");
        }

        // Business validation: Check if employees exist
        var employeeCheckSql = @"
            SELECT id 
            FROM employees 
            WHERE tenant_id = @TenantId AND id IN @EmployeeIds";
            
        var validEmployeeIds = await _dbConnection.QueryAsync<int>(employeeCheckSql, new
        {
            TenantId = tenantId,
            EmployeeIds = request.EmployeeIds
        });

        var invalidEmployeeIds = request.EmployeeIds.Except(validEmployeeIds).ToList();
        if (invalidEmployeeIds.Any())
        {
            throw new BadRequestException($"Các nhân viên sau không tồn tại trong hệ thống: {string.Join(", ", invalidEmployeeIds)}");
        }

        // Check for existing KPIs with same date range (exclude current KPI)
        var dateRangeCheckSql = @"
            SELECT COUNT(*) 
            FROM gym_kpis gk
            WHERE gk.tenant_id = @TenantId 
            AND gk.id != @Id
            AND gk.start_date = @StartDate 
            AND gk.end_date = @EndDate
            AND gk.status = 0"; // Active status

        var existingKpiCount = await _dbConnection.ExecuteScalarAsync<int>(dateRangeCheckSql, new
        {
            Id = id,
            TenantId = tenantId,
            StartDate = request.StartDate.Date,
            EndDate = request.EndDate.Date
        });

        var warning = existingKpiCount > 0 ? 
            "Đã tồn tại KPI khác với cùng thời gian hiệu lực (startdate và enddate)" : null;

        // Update main KPI record
        var updateKpiSql = @"
            UPDATE gym_kpis SET
                name = @Name,
                description = @Description,
                start_date = @StartDate,
                end_date = @EndDate,
                status = @Status,
                new_members_total = @NewMembersTotal,
                contracts_total = @ContractsTotal,
                revenue = @Revenue,
                teaching_sessions_per_month = @TeachingSessionsPerMonth,
                branch_id = @BranchId,
                updated_at = @UpdatedAt
            WHERE id = @Id AND tenant_id = @TenantId";

        var now = DateTime.UtcNow;
        await _dbConnection.ExecuteAsync(updateKpiSql, new
        {
            Id = id,
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description ?? string.Empty,
            StartDate = request.StartDate.Date,
            EndDate = request.EndDate.Date,
            Status = (int)request.Status,
            NewMembersTotal = request.NewMembersTotal,
            ContractsTotal = request.ContractsTotal,
            Revenue = request.Revenue,
            TeachingSessionsPerMonth = request.TeachingSessionsPerMonth,
            BranchId = request.BranchId,
            UpdatedAt = now
        });

        // Delete existing employee associations
        var deleteEmployeeSql = @"DELETE FROM kpis_employee WHERE kpi_id = @KpiId";
        await _dbConnection.ExecuteAsync(deleteEmployeeSql, new { KpiId = id });

        // Insert new employee associations
        if (request.EmployeeIds.Any())
        {
            var insertEmployeeSql = @"
                INSERT INTO kpis_employee (kpi_id, employee_id) 
                VALUES (@KpiId, @EmployeeId)";

            foreach (var employeeId in request.EmployeeIds)
            {
                await _dbConnection.ExecuteAsync(insertEmployeeSql, new
                {
                    KpiId = id,
                    EmployeeId = employeeId
                });
            }
        }

        return new UpdateKpiResponseDto
        {
            Id = id,
            Status = "success",
            Message = "KPI được cập nhật thành công",
            Warning = warning,
            EmployeeIds = request.EmployeeIds
        };
    }

    public async Task<DeleteKpiResponseDto> DeleteKpiAsync(
        int id,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Check if KPI exists and belongs to tenant
        var existsCheckSql = @"
            SELECT COUNT(*) 
            FROM gym_kpis 
            WHERE id = @Id AND tenant_id = @TenantId";
            
        var exists = await _dbConnection.ExecuteScalarAsync<int>(existsCheckSql, new
        {
            Id = id,
            TenantId = tenantId
        });

        if (exists == 0)
        {
            throw new NotFoundException($"KPI với ID {id} không tồn tại hoặc không thuộc về tenant này");
        }

        // Delete employee associations first (foreign key constraint)
        var deleteEmployeeSql = @"DELETE FROM kpis_employee WHERE kpi_id = @KpiId";
        await _dbConnection.ExecuteAsync(deleteEmployeeSql, new { KpiId = id });

        // Delete the KPI record
        var deleteKpiSql = @"DELETE FROM gym_kpis WHERE id = @Id AND tenant_id = @TenantId";
        var rowsAffected = await _dbConnection.ExecuteAsync(deleteKpiSql, new
        {
            Id = id,
            TenantId = tenantId
        });

        if (rowsAffected == 0)
        {
            throw new InternalServerErrorException($"Không thể xóa KPI với ID {id}");
        }

        return new DeleteKpiResponseDto
        {
            Id = id,
            Status = "success",
            Message = "KPI đã được xóa thành công"
        };
    }

    public async Task<GetKpisResponseDto> GetKpisAsync(
        GetKpisRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Build dynamic SQL based on filters
        var sqlQuery = new StringBuilder(@"
            SELECT 
                gk.*, 
                COUNT(*) OVER() AS TotalCount
            FROM gym_kpis gk
            WHERE gk.tenant_id = @TenantId");

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);

        // Employee type filter - join with employees table if filtering by employee type
        if (!string.IsNullOrEmpty(request.EmployeeType))
        {
            var employeeType = request.EmployeeType.ToLower();
            
            // If "all" is selected, don't apply any employee filter (get all)
            if (employeeType != "all")
            {
                sqlQuery.Clear();
                sqlQuery.Append(@"
                    SELECT DISTINCT
                        gk.*, 
                        COUNT(*) OVER() AS TotalCount
                    FROM gym_kpis gk
                    INNER JOIN kpis_employee ke ON gk.id = ke.kpi_id
                    INNER JOIN employees e ON ke.employee_id = e.id
                    WHERE gk.tenant_id = @TenantId AND e.tenant_id = @TenantId");

                // Handle string-based employee type filter
                switch (employeeType)
                {
                    case "pt":
                        sqlQuery.Append(" AND e.isPt = 1");
                        break;
                    case "sale":
                        sqlQuery.Append(" AND e.isSale = 1");
                        break;
                }
            }
        }

        // Date range filters
        if (request.StartDate.HasValue)
        {
            sqlQuery.Append(" AND gk.start_date >= @StartDate");
            parameters.Add("@StartDate", request.StartDate.Value.Date);
        }

        if (request.EndDate.HasValue)
        {
            sqlQuery.Append(" AND gk.end_date <= @EndDate");
            parameters.Add("@EndDate", request.EndDate.Value.Date);
        }

        // Search filter - search by KPI name
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            sqlQuery.Append(" AND gk.name LIKE @Search");
            parameters.Add("@Search", $"%{request.Search.Trim()}%");
        }

        // Calculate pagination parameters
        var offset = (request.Page - 1) * request.PageSize;
        
        // Add pagination
        sqlQuery.Append(" ORDER BY gk.updated_at DESC LIMIT @Offset, @PageSize");
        parameters.Add("@Offset", offset);
        parameters.Add("@PageSize", request.PageSize);

        // Execute the query
        var kpis = await _dbConnection.QueryAsync<dynamic>(
            sqlQuery.ToString(),
            parameters);

        // Prepare the result
        var result = new GetKpisResponseDto
        {
            Page = request.Page,
            PageSize = request.PageSize,
            Total = kpis.Any() ? (int)kpis.First().TotalCount : 0,
            Items = new List<KpiItemDto>()
        };

        var uniqueEmployeeIds = new HashSet<int>();

        // Transform the query result into KpiItemDto
        foreach (var kpi in kpis)
        {
            var kpiItem = new KpiItemDto
            {
                Id = Convert.ToInt32(kpi.id),
                Name = kpi.name?.ToString() ?? string.Empty,
                Description = kpi.description?.ToString(),
                StartDate = DateTime.Parse(kpi.start_date.ToString()),
                EndDate = DateTime.Parse(kpi.end_date.ToString()),
                Status = (KpiStatus)Convert.ToInt32(kpi.status),
                NewMembersTotal = Convert.ToInt32(kpi.new_members_total),
                ContractsTotal = Convert.ToInt32(kpi.contracts_total),
                Revenue = Convert.ToInt64(kpi.revenue),
                TeachingSessionsPerMonth = Convert.ToInt32(kpi.teaching_sessions_per_month),
                BranchId = kpi.branch_id != null ? Convert.ToInt32(kpi.branch_id) : null,
                EmployeeIds = new List<int>(),
                Employees = new List<KpiEmployeeDto>()
            };

            // Get employee information associated with this KPI
            var employeeQuery = @"
                SELECT 
                    e.id, 
                    COALESCE(CONCAT(e.first_name, ' ', e.last_name), '') AS name, 
                    e.isPt AS is_pt, 
                    e.isSale AS is_sale
                FROM employees e
                INNER JOIN kpis_employee ke ON e.id = ke.employee_id
                WHERE ke.kpi_id = @KpiId AND e.tenant_id = @TenantId";

            var employees = await _dbConnection.QueryAsync<KpiEmployeeDto>(
                employeeQuery, 
                new { KpiId = kpi.id, TenantId = tenantId }
            );

            kpiItem.Employees = employees.ToList();
            kpiItem.EmployeeIds = kpiItem.Employees.Select(employee => employee.Id).ToList();
            kpiItem.TotalEmployees = employees.Count(); // Set total employees for this KPI
            result.Items.Add(kpiItem);
            
            // Add unique employee IDs to set for global total
            foreach (var employee in employees)
            {
                uniqueEmployeeIds.Add(employee.Id);
            }
        }

        return result;
    }

    public async Task<CustomReportResponse<List<KpiReportItemDto>>> GetKpiReportAsync(
        KpiReportRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        var sqlQuery = new StringBuilder(@"
            SELECT 
                e.id as EmployeeId,
                e.code as EmployeeCode,
                COALESCE(CONCAT(e.first_name, ' ', e.last_name), '') as EmployeeName,
                gk.id as KpiId,
                gk.name as KpiName,
                gk.new_members_total as NewMembersTarget,
                gk.contracts_total as ContractsTarget,
                gk.revenue as RevenueTarget,
                gk.teaching_sessions_per_month as TeachingSessionsTarget,
                gk.branch_id as KpiBranchId,
                e.branch_id as EmployeeBranchId
            FROM employees e
            INNER JOIN kpis_employee ke ON e.id = ke.employee_id
            INNER JOIN gym_kpis gk ON ke.kpi_id = gk.id
            WHERE e.tenant_id = @TenantId 
            AND gk.tenant_id = @TenantId
        ");

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);

        if (request.StartDate.HasValue && request.EndDate.HasValue)
        {
            sqlQuery.Append(" AND gk.start_date <= @EndDate AND gk.end_date >= @StartDate");
            parameters.Add("@StartDate", request.StartDate.Value.Date);
            parameters.Add("@EndDate", request.EndDate.Value.Date);
        }
        else if (request.StartDate.HasValue)
        {
            sqlQuery.Append(" AND gk.end_date >= @StartDate");
            parameters.Add("@StartDate", request.StartDate.Value.Date);
        }
        else if (request.EndDate.HasValue)
        {
            sqlQuery.Append(" AND gk.start_date <= @EndDate");
            parameters.Add("@EndDate", request.EndDate.Value.Date);
        }
        // Nếu cả startDate và endDate đều null, lấy tất cả KPI (không filter theo ngày)

        // Branch filter - Debug và sửa logic  
        if (request.BranchIds != null && request.BranchIds.Any())
        {
            // Debug: Log để kiểm tra
            Console.WriteLine($"[DEBUG] Filtering by BranchIds: {string.Join(",", request.BranchIds)}");
            
            // Sửa logic: Ưu tiên KPI branch trước, sau đó mới đến employee branch
            sqlQuery.Append(" AND (gk.branch_id IN @BranchIds OR (gk.branch_id IS NULL AND e.branch_id IN @BranchIds))");
            parameters.Add("@BranchIds", request.BranchIds);
        }

        // Employee filter
        if (request.EmployeeIds != null && request.EmployeeIds.Any())
        {
            sqlQuery.Append(" AND e.id IN @EmployeeIds");
            parameters.Add("@EmployeeIds", request.EmployeeIds);
        }

        // Employee name search
        if (!string.IsNullOrWhiteSpace(request.EmployeeNameSearch))
        {
            sqlQuery.Append(" AND (CONCAT(e.first_name, ' ', e.last_name) LIKE @EmployeeNameSearch OR e.code LIKE @EmployeeNameSearch)");
            parameters.Add("@EmployeeNameSearch", $"%{request.EmployeeNameSearch.Trim()}%");
        }

        sqlQuery.Append(" ORDER BY CONCAT(e.first_name, ' ', e.last_name) ASC");

        // Debug: Log query và parameters
        Console.WriteLine($"[DEBUG] Final SQL Query: {sqlQuery}");
        Console.WriteLine($"[DEBUG] Parameters: TenantId={tenantId}, BranchIds={string.Join(",", request.BranchIds ?? new List<int>())}");

        var queryResult = await _dbConnection.QueryAsync<dynamic>(sqlQuery.ToString(), parameters);
        var dataList = queryResult.ToList();

        var items = new List<KpiReportItemDto>();
        int stt = 1;

        foreach (var item in dataList)
        {
            var employeeId = Convert.ToInt32(item.EmployeeId);
            var employeeBranchId = item.EmployeeBranchId != null ? Convert.ToInt32(item.EmployeeBranchId) : (int?)null;
            
            DateTime startDate, endDate;
            
            if (request.StartDate.HasValue && request.EndDate.HasValue)
            {
                startDate = request.StartDate.Value;
                endDate = request.EndDate.Value;
            }
            else if (request.StartDate.HasValue)
            {
                startDate = request.StartDate.Value;
                endDate = DateTime.UtcNow.Date;
            }
            else if (request.EndDate.HasValue)
            {
                startDate = DateTime.MinValue;
                endDate = request.EndDate.Value;
            }
            else
            {
                startDate = DateTime.MinValue;
                endDate = DateTime.UtcNow.Date;
            }

            var effectiveBranchIds = request.BranchIds;
            
            var newMembersActual = await CalculateNewMembersActual(employeeId, startDate, endDate, tenantId, effectiveBranchIds);
            var contractsActual = await CalculateContractsActual(employeeId, startDate, endDate, tenantId, effectiveBranchIds);
            var revenueActual = await CalculateRevenueActual(employeeId, startDate, endDate, tenantId, effectiveBranchIds);
            var teachingSessionsActual = await CalculateTeachingSessionsActual(employeeId, startDate, endDate, tenantId, effectiveBranchIds);

            var kpiItem = new KpiReportItemDto
            {
                EmployeeId = employeeId,
                STT = stt++,
                EmployeeCode = item.EmployeeCode?.ToString() ?? "",
                EmployeeName = item.EmployeeName?.ToString() ?? "",
                KpiName = item.KpiName?.ToString() ?? "",
                NewMembers = new KpiMetricDto
                {
                    Target = Convert.ToDecimal(item.NewMembersTarget ?? 0),
                    Actual = newMembersActual,
                    Percentage = CalculatePercentage(newMembersActual, Convert.ToDecimal(item.NewMembersTarget ?? 0))
                },
                Contracts = new KpiMetricDto
                {
                    Target = Convert.ToDecimal(item.ContractsTarget ?? 0),
                    Actual = contractsActual,
                    Percentage = CalculatePercentage(contractsActual, Convert.ToDecimal(item.ContractsTarget ?? 0))
                },
                Revenue = new KpiMetricDto
                {
                    Target = Convert.ToDecimal(item.RevenueTarget ?? 0),
                    Actual = revenueActual,
                    Percentage = CalculatePercentage(revenueActual, Convert.ToDecimal(item.RevenueTarget ?? 0))
                },
                TeachingSessions = new KpiMetricDto
                {
                    Target = Convert.ToDecimal(item.TeachingSessionsTarget ?? 0),
                    Actual = teachingSessionsActual,
                    Percentage = CalculatePercentage(teachingSessionsActual, Convert.ToDecimal(item.TeachingSessionsTarget ?? 0))
                }
            };

            items.Add(kpiItem);
        }

        return new CustomReportResponse<List<KpiReportItemDto>>
        {
            status = 200,
            message = "Lấy dữ liệu thành công",
            data = items
        };
    }

    public async Task<CustomReturnDataExcel<List<KpiReportItemDto>>> ExportKpiReportToExcelAsync(
        KpiReportExportExcelRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var reportRequest = new KpiReportRequestDto
        {
            BranchIds = request.BranchIds,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            EmployeeIds = request.EmployeeIds
        };

        var reportData = await GetKpiReportAsync(reportRequest, cancellationToken);
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        
        var startDateStr = request.StartDate?.ToString("dd/MM/yyyy") ?? "";
        var endDateStr = request.EndDate?.ToString("dd/MM/yyyy") ?? "";

        var fileName = $"KPI_Report_{tenantId}_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = $"{tenant_code}/excel/exports/{fileName}";

        return new CustomReturnDataExcel<List<KpiReportItemDto>>
        {
            config = new Configs
            {
                template_file = "BA_Bao_cao_KPI.xlsx",
                file_name = fileName,
                topic = request.Topic,
                tenant_code = tenant_code,
                template_level = 1.0,
                file_path = filePath,
                dir_template = "/var/www/nextcrm-worker/storage/app/public/excel_templates",
                dir_tmp = "/var/www/nextcrm-worker/storage/app/public/excel_tmp"
            },
            global_marker = new GlobalMarkerSample
            {
                report_name = request.Topic,
                start_date = startDateStr,
                end_date = endDateStr
            },
            data = reportData.data
        };
    }

    // Helper methods for calculating actual KPI values
    private async Task<decimal> CalculateNewMembersActual(int employeeId, DateTime startDate, DateTime endDate, int tenantId, List<int>? branchIds = null)
    {
        // Count new members based on member registration date (created_at)
        // Đếm số hội viên MỚI ĐĂNG KÝ trong khoảng thời gian từ bảng members
        // Sử dụng >= và <= để đảm bảo bao gồm cả 2 ngày đầu cuối
        var sql = @"
            SELECT COUNT(DISTINCT m.id) 
            FROM members m
            WHERE m.tenant_id = @TenantId 
            AND m.employee_id = @EmployeeId
            AND DATE(m.created_at) >= @StartDate 
            AND DATE(m.created_at) <= @EndDate";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);
        parameters.Add("@EmployeeId", employeeId);
        parameters.Add("@StartDate", startDate.Date);
        parameters.Add("@EndDate", endDate.Date);

        // Debug logging
        Console.WriteLine($"[DEBUG CalculateNewMembersActual] TenantId={tenantId}, EmployeeId={employeeId}, StartDate={startDate.Date:yyyy-MM-dd}, EndDate={endDate.Date:yyyy-MM-dd}");

        // Add branch filter if specified
        if (branchIds != null && branchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", branchIds);
            Console.WriteLine($"[DEBUG CalculateNewMembersActual] BranchIds={string.Join(",", branchIds)}");
        }

        var result = await _dbConnection.QuerySingleOrDefaultAsync<int>(sql, parameters);
        Console.WriteLine($"[DEBUG CalculateNewMembersActual] Result={result}");
        return Convert.ToDecimal(result);
    }

    private async Task<decimal> CalculateContractsActual(int employeeId, DateTime startDate, DateTime endDate, int tenantId, List<int>? branchIds = null)
    {
        // Count contracts based on orders (all order_type) sold by employee
        // Join với CẢ order_pts (PT) VÀ order_employees (SALE)
        var sql = @"
            SELECT COUNT(*) 
            FROM orders o
            LEFT JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN order_employees oe ON oe.order_id = o.id
            LEFT JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId 
            AND (op.employee_id = @EmployeeId OR oe.employee_id = @EmployeeId)
            AND o.order_date BETWEEN @StartDate AND @EndDate";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);
        parameters.Add("@EmployeeId", employeeId);
        parameters.Add("@StartDate", startDate);
        parameters.Add("@EndDate", endDate);

        // Add branch filter if specified
        if (branchIds != null && branchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", branchIds);
        }

        var result = await _dbConnection.QuerySingleOrDefaultAsync<int>(sql, parameters);
        return Convert.ToDecimal(result);
    }

    private async Task<decimal> CalculateRevenueActual(int employeeId, DateTime startDate, DateTime endDate, int tenantId, List<int>? branchIds = null)
    {
        // Calculate revenue from orders sold by employee
        // Join với CẢ order_pts (PT) VÀ order_employees (SALE)
        var sql = @"
            SELECT COALESCE(SUM(o.total_order), 0)
            FROM orders o
            LEFT JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN order_employees oe ON oe.order_id = o.id
            LEFT JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId 
            AND (op.employee_id = @EmployeeId OR oe.employee_id = @EmployeeId)
            AND o.order_date BETWEEN @StartDate AND @EndDate";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);
        parameters.Add("@EmployeeId", employeeId);
        parameters.Add("@StartDate", startDate);
        parameters.Add("@EndDate", endDate);

        // Add branch filter if specified
        if (branchIds != null && branchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", branchIds);
        }

        var result = await _dbConnection.QuerySingleOrDefaultAsync<decimal>(sql, parameters);
        return result;
    }

    private async Task<decimal> CalculateTeachingSessionsActual(int employeeId, DateTime startDate, DateTime endDate, int tenantId, List<int>? branchIds = null)
    {
        // Count teaching sessions from gym_daily table
        var sql = @"
            SELECT COUNT(*) 
            FROM gym_daily gd
            INNER JOIN orders o ON o.id = gd.order_id
            LEFT JOIN members m ON m.id = o.member_id
            WHERE gd.tenant_id = @TenantId 
            AND gd.employee_id = @EmployeeId
            AND DATE(COALESCE(gd.date_time, gd.time_in)) BETWEEN @StartDate AND @EndDate";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);
        parameters.Add("@EmployeeId", employeeId);
        parameters.Add("@StartDate", startDate);
        parameters.Add("@EndDate", endDate);

        // Add branch filter if specified
        if (branchIds != null && branchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", branchIds);
        }

        var result = await _dbConnection.QuerySingleOrDefaultAsync<int>(sql, parameters);
        return Convert.ToDecimal(result);
    }

    private static decimal CalculatePercentage(decimal actual, decimal target)
    {
        if (target == 0) return 0;
        return Math.Round((actual / target) * 100, 2);
    }

    // KPI Detail Export Methods
    public async Task<CustomReturnDataExcel<List<KpiNewMemberDetailItemDto>>> ExportKpiNewMembersDetailAsync(
        KpiNewMembersDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY m.created_at) as STT,
                m.code as MemberCode,
                CONCAT(m.first_name, ' ', m.last_name) as MemberName,
                DATE(m.created_at) as CreatedDate
            FROM members m
            WHERE m.tenant_id = @TenantId 
            AND m.employee_id = @EmployeeId
            AND DATE(m.created_at) BETWEEN @StartDate AND @EndDate
            ORDER BY m.created_at";

        var items = await _dbConnection.QueryAsync<KpiNewMemberDetailItemDto>(sql, new
        {
            TenantId = tenantId,
            EmployeeId = request.EmployeeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate
        });

        return new CustomReturnDataExcel<List<KpiNewMemberDetailItemDto>>
        {
            config = new Configs
            {
                template_file = "BA_KPI_Chi_tiet_hoi_vien_moi.xlsx",
                file_name = $"KPI_NewMembers_Detail_{tenantId}_{DateTime.UtcNow.Ticks}.xlsx",
                topic = request.Topic,
                template_level = 1.0,
                dir_template = "/var/www/nextcrm-worker/storage/app/public/excel_templates",
                dir_tmp = "/var/www/nextcrm-worker/storage/app/public/excel_tmp"
            },
            global_marker = new GlobalMarkerSample
            {
                report_name = request.Topic,
                start_date = request.StartDate.ToString("dd/MM/yyyy"),
                end_date = request.EndDate.ToString("dd/MM/yyyy")
            },
            data = items.ToList()
        };
    }

    public async Task<CustomReturnDataExcel<List<KpiContractDetailItemDto>>> ExportKpiContractsDetailAsync(
        KpiContractsDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY o.order_date) as STT,
                o.order_code as ContractCode,
                o.order_date as CreatedDate,
                CONCAT(m.first_name, ' ', m.last_name) as CustomerName
            FROM orders o
            LEFT JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN order_employees oe ON oe.order_id = o.id
            INNER JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId 
            AND (op.employee_id = @EmployeeId OR oe.employee_id = @EmployeeId)
            AND o.order_date BETWEEN @StartDate AND @EndDate
            ORDER BY o.order_date";

        var items = await _dbConnection.QueryAsync<KpiContractDetailItemDto>(sql, new
        {
            TenantId = tenantId,
            EmployeeId = request.EmployeeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate
        });

        return new CustomReturnDataExcel<List<KpiContractDetailItemDto>>
        {
            config = new Configs
            {
                template_file = "BA_KPI_Chi_tiet_hop_dong.xlsx",
                file_name = $"KPI_Contracts_Detail_{tenantId}_{DateTime.UtcNow.Ticks}.xlsx",
                topic = request.Topic,
                template_level = 1.0,
                dir_template = "/var/www/nextcrm-worker/storage/app/public/excel_templates",
                dir_tmp = "/var/www/nextcrm-worker/storage/app/public/excel_tmp"
            },
            global_marker = new GlobalMarkerSample
            {
                report_name = request.Topic,
                start_date = request.StartDate.ToString("dd/MM/yyyy"),
                end_date = request.EndDate.ToString("dd/MM/yyyy")
            },
            data = items.ToList()
        };
    }

    public async Task<CustomReturnDataExcel<List<KpiRevenueDetailItemDto>>> ExportKpiRevenueDetailAsync(
        KpiRevenueDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY o.order_date) as STT,
                o.order_code as ContractCode,
                o.order_date as OrderDate,
                CONCAT(m.first_name, ' ', m.last_name) as CustomerName,
                o.total_order as UnitPrice
            FROM orders o
            LEFT JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN order_employees oe ON oe.order_id = o.id
            INNER JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId 
            AND (op.employee_id = @EmployeeId OR oe.employee_id = @EmployeeId)
            AND o.order_date BETWEEN @StartDate AND @EndDate
            ORDER BY o.order_date";

        var items = await _dbConnection.QueryAsync<KpiRevenueDetailItemDto>(sql, new
        {
            TenantId = tenantId,
            EmployeeId = request.EmployeeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate
        });

        return new CustomReturnDataExcel<List<KpiRevenueDetailItemDto>>
        {
            config = new Configs
            {
                template_file = "BA_KPI_Chi_tiet_doanh_so.xlsx",
                file_name = $"KPI_Revenue_Detail_{tenantId}_{DateTime.UtcNow.Ticks}.xlsx",
                topic = request.Topic,
                template_level = 1.0,
                dir_template = "/var/www/nextcrm-worker/storage/app/public/excel_templates",
                dir_tmp = "/var/www/nextcrm-worker/storage/app/public/excel_tmp"
            },
            global_marker = new GlobalMarkerSample
            {
                report_name = request.Topic,
                start_date = request.StartDate.ToString("dd/MM/yyyy"),
                end_date = request.EndDate.ToString("dd/MM/yyyy")
            },
            data = items.ToList()
        };
    }

    public async Task<CustomReturnDataExcel<List<KpiTeachingSessionDetailItemDto>>> ExportKpiTeachingSessionsDetailAsync(
        KpiTeachingSessionsDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY COALESCE(gd.date_time, gd.time_in)) as STT,
                CONCAT(m.first_name, ' ', m.last_name) as StudentName,
                DATE(COALESCE(gd.date_time, gd.time_in)) as SessionDate
            FROM gym_daily gd
            INNER JOIN orders o ON o.id = gd.order_id
            INNER JOIN members m ON m.id = o.member_id
            WHERE gd.tenant_id = @TenantId 
            AND gd.employee_id = @EmployeeId
            AND DATE(COALESCE(gd.date_time, gd.time_in)) BETWEEN @StartDate AND @EndDate
            ORDER BY COALESCE(gd.date_time, gd.time_in)";

        var items = await _dbConnection.QueryAsync<KpiTeachingSessionDetailItemDto>(sql, new
        {
            TenantId = tenantId,
            EmployeeId = request.EmployeeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate
        });

        return new CustomReturnDataExcel<List<KpiTeachingSessionDetailItemDto>>
        {
            config = new Configs
            {
                template_file = "BA_KPI_Chi_tiet_buoi_day.xlsx",
                file_name = $"KPI_TeachingSessions_Detail_{tenantId}_{DateTime.UtcNow.Ticks}.xlsx",
                topic = request.Topic,
                template_level = 1.0,
                dir_template = "/var/www/nextcrm-worker/storage/app/public/excel_templates",
                dir_tmp = "/var/www/nextcrm-worker/storage/app/public/excel_tmp"
            },
            global_marker = new GlobalMarkerSample
            {
                report_name = request.Topic,
                start_date = request.StartDate.ToString("dd/MM/yyyy"),
                end_date = request.EndDate.ToString("dd/MM/yyyy")
            },
            data = items.ToList()
        };
    }

    // KPI Detail JSON Response Methods
    public async Task<CustomReportResponse<List<KpiNewMemberDetailItemDto>>> GetKpiNewMembersDetailAsync(
        KpiNewMembersDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Query hội viên mới thực tế: đồng bộ với CalculateNewMembersActual
        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY m.created_at) as STT,
                m.code as MemberCode,
                CONCAT(m.first_name, ' ', m.last_name) as MemberName,
                DATE(m.created_at) as CreatedDate
            FROM members m
            WHERE m.tenant_id = @TenantId";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);

        // Filter theo employee_id nếu có
        if (request.EmployeeId > 0)
        {
            sql += " AND m.employee_id = @EmployeeId";
            parameters.Add("@EmployeeId", request.EmployeeId);
        }

        // Filter theo ngày không dùng DATE() để giữ index
        if (request.StartDate != DateTime.MinValue && request.EndDate != DateTime.MinValue)
        {
            sql += " AND DATE(m.created_at) >= @StartDate AND DATE(m.created_at) <= @EndDate";
            parameters.Add("@StartDate", request.StartDate.Date);
            parameters.Add("@EndDate", request.EndDate.Date);
        }
        else if (request.StartDate != DateTime.MinValue)
        {
            sql += " AND DATE(m.created_at) >= @StartDate";
            parameters.Add("@StartDate", request.StartDate.Date);
        }
        else if (request.EndDate != DateTime.MinValue)
        {
            sql += " AND DATE(m.created_at) <= @EndDate";
            parameters.Add("@EndDate", request.EndDate.Date);
        }

        // Add branch filter if specified
        if (request.BranchIds != null && request.BranchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", request.BranchIds);
        }

        sql += " ORDER BY m.created_at";

        var items = await _dbConnection.QueryAsync<KpiNewMemberDetailItemDto>(sql, parameters);

        return new CustomReportResponse<List<KpiNewMemberDetailItemDto>>
        {
            status = 200,
            message = "Lấy dữ liệu thành công",
            data = items.ToList()
        };
    }

    public async Task<CustomReportResponse<List<KpiContractDetailItemDto>>> GetKpiContractsDetailAsync(
        KpiContractsDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Query hợp đồng thực tế: orders bán bởi employee (cả PT và Sale)
        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY o.order_date) as STT,
                o.order_code as ContractCode,
                DATE(o.order_date) as CreatedDate,
                CONCAT(m.first_name, ' ', m.last_name) as CustomerName
            FROM orders o
            LEFT JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN order_employees oe ON oe.order_id = o.id
            INNER JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);

        // Filter theo employee_id nếu có (cả PT và Sale)
        if (request.EmployeeId > 0)
        {
            sql += " AND (op.employee_id = @EmployeeId OR oe.employee_id = @EmployeeId)";
            parameters.Add("@EmployeeId", request.EmployeeId);
        }

        // Filter theo ngày không dùng DATE() để giữ index
        if (request.StartDate != DateTime.MinValue && request.EndDate != DateTime.MinValue)
        {
            sql += " AND o.order_date >= @StartDate AND o.order_date < DATE_ADD(@EndDate, INTERVAL 1 DAY)";
            parameters.Add("@StartDate", request.StartDate.Date);
            parameters.Add("@EndDate", request.EndDate.Date);
        }
        else if (request.StartDate != DateTime.MinValue)
        {
            sql += " AND o.order_date >= @StartDate";
            parameters.Add("@StartDate", request.StartDate.Date);
        }
        else if (request.EndDate != DateTime.MinValue)
        {
            sql += " AND o.order_date < DATE_ADD(@EndDate, INTERVAL 1 DAY)";
            parameters.Add("@EndDate", request.EndDate.Date);
        }

        // Add branch filter if specified
        if (request.BranchIds != null && request.BranchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", request.BranchIds);
        }

        sql += " ORDER BY o.order_date";

        var items = await _dbConnection.QueryAsync<KpiContractDetailItemDto>(sql, parameters);

        return new CustomReportResponse<List<KpiContractDetailItemDto>>
        {
            status = 200,
            message = "Lấy dữ liệu thành công",
            data = items.ToList()
        };
    }

    public async Task<CustomReportResponse<List<KpiRevenueDetailItemDto>>> GetKpiRevenueDetailAsync(
        KpiRevenueDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Query doanh số thực tế: orders với revenue bán bởi employee (cả PT và Sale)
        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY o.order_date) as STT,
                o.order_code as ContractCode,
                DATE(o.order_date) as OrderDate,
                CONCAT(m.first_name, ' ', m.last_name) as CustomerName,
                o.total_order as UnitPrice
            FROM orders o
            LEFT JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN order_employees oe ON oe.order_id = o.id
            INNER JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);

        // Filter theo employee_id nếu có (cả PT và Sale)
        if (request.EmployeeId > 0)
        {
            sql += " AND (op.employee_id = @EmployeeId OR oe.employee_id = @EmployeeId)";
            parameters.Add("@EmployeeId", request.EmployeeId);
        }

        // Filter theo ngày không dùng DATE() để giữ index (Revenue)
        if (request.StartDate != DateTime.MinValue && request.EndDate != DateTime.MinValue)
        {
            sql += " AND o.order_date >= @StartDate AND o.order_date < DATE_ADD(@EndDate, INTERVAL 1 DAY)";
            parameters.Add("@StartDate", request.StartDate.Date);
            parameters.Add("@EndDate", request.EndDate.Date);
        }
        else if (request.StartDate != DateTime.MinValue)
        {
            sql += " AND o.order_date >= @StartDate";
            parameters.Add("@StartDate", request.StartDate.Date);
        }
        else if (request.EndDate != DateTime.MinValue)
        {
            sql += " AND o.order_date < DATE_ADD(@EndDate, INTERVAL 1 DAY)";
            parameters.Add("@EndDate", request.EndDate.Date);
        }

        // Add branch filter if specified
        if (request.BranchIds != null && request.BranchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", request.BranchIds);
        }

        sql += " ORDER BY o.order_date";

        var items = await _dbConnection.QueryAsync<KpiRevenueDetailItemDto>(sql, parameters);

        return new CustomReportResponse<List<KpiRevenueDetailItemDto>>
        {
            status = 200,
            message = "Lấy dữ liệu thành công",
            data = items.ToList()
        };
    }

    public async Task<CustomReportResponse<List<KpiTeachingSessionDetailItemDto>>> GetKpiTeachingSessionsDetailAsync(
        KpiTeachingSessionsDetailRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        // Query buổi dạy thực tế: gym_daily sessions của employee
        var sql = @"
            SELECT 
                ROW_NUMBER() OVER (ORDER BY COALESCE(gd.date_time, gd.time_in)) as STT,
                CONCAT(m.first_name, ' ', m.last_name) as StudentName,
                COALESCE(gd.date_time, gd.time_in) as SessionDate
            FROM gym_daily gd
            INNER JOIN orders o ON o.id = gd.order_id
            INNER JOIN members m ON m.id = o.member_id
            WHERE gd.tenant_id = @TenantId";

        var parameters = new DynamicParameters();
        parameters.Add("@TenantId", tenantId);

        // Filter theo employee_id nếu có
        if (request.EmployeeId > 0)
        {
            sql += " AND gd.employee_id = @EmployeeId";
            parameters.Add("@EmployeeId", request.EmployeeId);
        }

        // Filter theo ngày không dùng DATE() để giữ index (TeachingSessions)
        if (request.StartDate != DateTime.MinValue && request.EndDate != DateTime.MinValue)
        {
            sql += " AND COALESCE(gd.date_time, gd.time_in) >= @StartDate AND COALESCE(gd.date_time, gd.time_in) < DATE_ADD(@EndDate, INTERVAL 1 DAY)";
            parameters.Add("@StartDate", request.StartDate.Date);
            parameters.Add("@EndDate", request.EndDate.Date);
        }
        else if (request.StartDate != DateTime.MinValue)
        {
            sql += " AND COALESCE(gd.date_time, gd.time_in) >= @StartDate";
            parameters.Add("@StartDate", request.StartDate.Date);
        }
        else if (request.EndDate != DateTime.MinValue)
        {
            sql += " AND COALESCE(gd.date_time, gd.time_in) < DATE_ADD(@EndDate, INTERVAL 1 DAY)";
            parameters.Add("@EndDate", request.EndDate.Date);
        }

        // Add branch filter if specified
        if (request.BranchIds != null && request.BranchIds.Any())
        {
            sql += " AND (m.branch_id IN @BranchIds OR m.branch_id IS NULL)";
            parameters.Add("@BranchIds", request.BranchIds);
        }

        sql += " ORDER BY COALESCE(gd.date_time, gd.time_in)";

        var items = await _dbConnection.QueryAsync<KpiTeachingSessionDetailItemDto>(sql, parameters);

        return new CustomReportResponse<List<KpiTeachingSessionDetailItemDto>>
        {
            status = 200,
            message = "Lấy dữ liệu thành công",
            data = items.ToList()
        };
    }
}