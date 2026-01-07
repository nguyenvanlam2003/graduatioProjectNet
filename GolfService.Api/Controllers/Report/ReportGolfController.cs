using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Share.Handler;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using static System.Runtime.InteropServices.JavaScript.JSType;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests;
using GolfService.Application.Reports.ReportDebit.Queries;
using GolfService.Application.Common.Dtos.Reports.TotalRevenues;
using GolfService.Application.Reports.ReportTotalRevenue;
namespace GolfService.Api.Properties.Controllers.Report
{
    [Route("api/golf/report/gym/")]
    [ApiController]
    public class ReportGolfController : BaseApiController
    {
        private readonly IMediator _mediator;
        public ReportGolfController(IMediator mediator)
        {
            _mediator = mediator;
        }

        
        #region
        [SwaggerOperation(Summary = "Báo cáo doanh thu tổng hợp", Description = "Trả về dữ liệu thống kê doanh thu có kèm theo điều kiện lọc.")]
        [HttpGet("report-total-revenue")]
        public async Task<IActionResult> ReportTotalRevenue(
           [FromQuery] TotalRevenueFilterDto request,
           CancellationToken cancellation
       )
        {
            var result = await Mediator.Send(new ReportTotalRevenueQuery
            {
                TotalRevenueFilterDto = request,
            });
            return Content(result, "application/json");
        }

        [SwaggerOperation(Summary = "Xuất báo cáo doanh thu tổng hợp", Description = "Trả về dữ liệu thống kê doanh thu tổng hợp dạng excel có kèm theo điều kiện lọc.")]
        [HttpGet("export-report-total-revenue")]
        public async Task<IActionResult> ExportReportTotalRevenue(
          [FromQuery] TotalRevenueFilterDto request, [FromQuery] string topic,
          CancellationToken cancellation
      )
        {
            var result = await Mediator.Send(new ExportReportTotalRevenueQuery
            {
                TotalRevenueFilter = request,
                topic = topic
            });
            return Content(result, "application/json");
        }
        #endregion


        #region Debit sera
        [SwaggerOperation(Summary = "Báo cáo công nợ", Description = "Trả về dữ liệu công nợ có kèm theo điều kiện lọc.")]
        [HttpGet("report-debit")]
        public async Task<IActionResult> ReportDebitAsync(
           [FromQuery] ReportDebitFilterDto request,
           CancellationToken cancellation
       )
        {
            var result = await Mediator.Send(new ReportDebitQuery
            {
                ReportDebitFilterDto = request,
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Truy suất ngược báo cáo công nợ", Description = "Trả về dữ liệu công nợ có kèm theo điều kiện lọc.")]
        [HttpGet("reverse-report-debit")]
        public async Task<IActionResult> ReverseReportDebitAsync(
       [FromQuery] ReverseReportDebitFilterDto request,
       CancellationToken cancellation)
        {
            var result = await Mediator.Send(new ReverseReportDebitQuery
            {
                request = request,
            });
            return Content(result, "application/json");
        }
        [SwaggerOperation(Summary = "Xuất excel báo cáo công nợ", Description = "Trả về dữ liệu công nợ có kèm theo điều kiện lọc.")]
        [HttpGet("export-report-debit")]
        public async Task<IActionResult> ExportReportDebitAsync(
           [FromQuery] ReportDebitFilterDto request, [FromQuery] string topic,
           CancellationToken cancellation
       )
        {
            var result = await Mediator.Send(new ExportReportDebitQuery
            {
                ReportDebitFilterDto = request,
                topic = topic,
            });
            return Content(result, "application/json");
        }
        [HttpGet("export-report-reverse-debit")]
        public async Task<IActionResult> ExportReportReverseDebitAsync(
           [FromQuery] ReverseReportDebitFilterDto request, [FromQuery] string topic,
           CancellationToken cancellation
       )
        {
            var result = await Mediator.Send(new ExportReportReverseDebitQuery
            {
                ReverseReportDebitFilterDto = request,
                topic = topic,
            });
            return Content(result, "application/json");
        }
        #endregion
    }

}
