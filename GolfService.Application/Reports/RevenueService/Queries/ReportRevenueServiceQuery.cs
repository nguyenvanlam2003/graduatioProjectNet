using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.RevenueService.Queries;
public class ReportRevenueServiceQuery : IRequest<CustomReportResponse<List<ReportRevenueServiceResponse>>>
{
    public int? year { get; set; }
    public int? by_month_or_precious { get; set; } // 1 là theo tháng | 2 là theo quý

    public class ReportRevenueServiceHandler : IRequestHandler<ReportRevenueServiceQuery, CustomReportResponse<List<ReportRevenueServiceResponse>>>
    {
        private readonly IRevenueServiceRepositories _revevueServiceRepositories;
        public ReportRevenueServiceHandler(IRevenueServiceRepositories revevueServiceRepositories)
        {
            _revevueServiceRepositories = revevueServiceRepositories;
        }


        public async Task<CustomReportResponse<List<ReportRevenueServiceResponse>>> Handle(ReportRevenueServiceQuery request, CancellationToken cancellationToken)
        {
            return await _revevueServiceRepositories.ReportRevenueServiceRepositoriesAsync(
                request.year.Value,
                request.by_month_or_precious.Value,
                cancellationToken);
        }
    }
}
