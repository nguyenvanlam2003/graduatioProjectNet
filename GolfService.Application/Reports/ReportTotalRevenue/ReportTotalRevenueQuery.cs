using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.TotalRevenues;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportTotalRevenue
{
    public class ReportTotalRevenueQuery : IRequest<string>
    {
        public TotalRevenueFilterDto TotalRevenueFilterDto { get; set; }
    }
    public class ReportTotalRevenueQueryHandler : IRequestHandler<ReportTotalRevenueQuery, string>
    {
        private readonly IReportTotalRevenueRepositories _reportTotalRevenueRepositories;
        public ReportTotalRevenueQueryHandler(IReportTotalRevenueRepositories reportTotalRevenueRepositories)
        {
            _reportTotalRevenueRepositories = reportTotalRevenueRepositories;
        }
        public async Task<string> Handle(ReportTotalRevenueQuery request, CancellationToken cancellationToken)
        {
            return await _reportTotalRevenueRepositories.GetTotalRevenueReportAsync(request.TotalRevenueFilterDto);
        }
    }
}
