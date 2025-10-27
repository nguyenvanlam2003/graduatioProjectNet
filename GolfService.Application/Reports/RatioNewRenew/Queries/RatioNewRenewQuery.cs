using GolfService.Application.Common.Dtos.Reports.RatioNewRenew;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Report;
using MediatR;
namespace GolfService.Application.Reports.RatioNewRenew.Queries
{
    public class RatioNewRenewQuery : IRequest<CustomReportResponse<List<ReportProportionNewRenewDto>>>
    {
        public int year { get; set; }
        public int by_month_or_precious { get; set; } // 1: tháng, 2: quý
        public List<int>? employeeIds { get; set; }
        public int? type_package { get; set; } // 1: new, 2: renew

    }
    public class RatioNewRenewQueryHandler : IRequestHandler<RatioNewRenewQuery, CustomReportResponse<List<ReportProportionNewRenewDto>>>
    {
        private readonly IRatioNewRenewRepositories _ratioNewRenewRepositories;
        public RatioNewRenewQueryHandler(IRatioNewRenewRepositories ratioNewRenewRepositories)
        {
            _ratioNewRenewRepositories = ratioNewRenewRepositories;
        }
        public async Task<CustomReportResponse<List<ReportProportionNewRenewDto>>> Handle(RatioNewRenewQuery request, CancellationToken cancellationToken)
        {
            return await _ratioNewRenewRepositories.GetListNewRenewAsync(request.year, request.by_month_or_precious, request.employeeIds, request.type_package, cancellationToken);
        }
    }
}
