using GolfService.Application.Common.Dtos.Reports.RatioNewRenew;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Report;
using MediatR;

namespace GolfService.Application.Reports.RatioNewRenew.Queries
{
    public class ExportRatioNewRenewQuery : IRequest<CustomReportResponse<List<ReportProportionNewRenewReverseDto>>>
    {
        public int id_hlv { get; set; }
        public string by_month_or_quarter { get; set; } // "month" or "quarter"
        public string type_package { get; set; } // "new" or "renew"
    }
    public class ExportRatioNewRenewQueryHandler : IRequestHandler<ExportRatioNewRenewQuery, CustomReportResponse<List<ReportProportionNewRenewReverseDto>>>
    {
        private readonly IRatioNewRenewRepositories _ratioNewRenewRepositories;
        public ExportRatioNewRenewQueryHandler(IRatioNewRenewRepositories ratioNewRenewRepositories)
        {
            _ratioNewRenewRepositories = ratioNewRenewRepositories;
        }
        public async Task<CustomReportResponse<List<ReportProportionNewRenewReverseDto>>> Handle(ExportRatioNewRenewQuery request, CancellationToken cancellationToken)
        {
            return await _ratioNewRenewRepositories.ReportProportionReverseAsync(request.id_hlv, request.by_month_or_quarter, request.type_package, cancellationToken);
        }
    }
}
