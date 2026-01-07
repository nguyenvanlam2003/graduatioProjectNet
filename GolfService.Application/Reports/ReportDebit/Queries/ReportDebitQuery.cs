using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportDebit.Queries;
public class ReportDebitQuery : IRequest<string>
{
    public ReportDebitFilterDto ReportDebitFilterDto { get; set; }
}
public class ReportDebitQueryHandler : IRequestHandler<ReportDebitQuery, string>
{
    private readonly IReportDebitRepository _repository;
    public ReportDebitQueryHandler(IReportDebitRepository repository)
    {
        _repository = repository;
    }
    public async Task<string> Handle(ReportDebitQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetReportDebitAsync(request.ReportDebitFilterDto);
    } 
}
