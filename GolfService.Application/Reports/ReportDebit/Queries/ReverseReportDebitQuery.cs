using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportDebit.Queries;
public class ReverseReportDebitQuery :IRequest<string>
{
    public ReverseReportDebitFilterDto request {  get; set; } 
}
public class ReverseReportDebitQueryHandler :IRequestHandler<ReverseReportDebitQuery, string>
{
    private readonly IReportDebitRepository _repository;
    public ReverseReportDebitQueryHandler (IReportDebitRepository repository)
    {
        _repository = repository;
    }
     public async Task<string> Handle (ReverseReportDebitQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetReverseReportDebitAsnc(request.request);
    }
} 
