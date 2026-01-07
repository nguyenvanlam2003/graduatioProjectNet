using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports;
using GolfService.Application.Common.Dtos.Reports.TotalRevenues;

namespace GolfService.Application.Common.Interfaces.Reports
{
    public interface IReportTotalRevenueRepositories
    {
        Task<string> GetTotalRevenueReportAsync(TotalRevenueFilterDto totalRevenueFilterDto);
        Task<UploadExcelMessage> ExportTotalRevenueReportAsync(TotalRevenueFilterDto totalRevenueFilterDto, string topic);
    }
}
