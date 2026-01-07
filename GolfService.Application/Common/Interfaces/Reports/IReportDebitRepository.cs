using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests;

namespace GolfService.Application.Common.Interfaces.Reports
{
    public interface IReportDebitRepository
    {
        Task<string> GetReportDebitAsync(ReportDebitFilterDto debitFilterDto);
        Task<string> GetReverseReportDebitAsnc(ReverseReportDebitFilterDto reqDto);
        Task<UploadExcelMessage> ExportReportDebitAsync(ReportDebitFilterDto debitFilterDto, string topic);
        Task<UploadExcelMessage> ExportReverseReportDebitAsync(ReverseReportDebitFilterDto reqDto, string topic);
    }
}
