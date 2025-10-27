using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.RequestDto;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Share.SeeWork;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.CourseMembershipSummary.Queries
{
    public class ExportCourseMemberQuery : IRequest<ExportExcellMessage>
    {
        public ExportCourseMemberFilterDto CourseMemberFilterDto { get; set; } 
        public CancellationToken CancellationToken { get; set; }

    }
    public class ExportCourseMemberQueryHandler : IRequestHandler<ExportCourseMemberQuery, ExportExcellMessage>
    {
        private readonly ICourseMemberRepositories _courseMemberRepositories;
        private readonly IBus _bus;
        public ExportCourseMemberQueryHandler(ICourseMemberRepositories courseMemberRepositories, IBus bus)
        {
            _courseMemberRepositories = courseMemberRepositories;
            _bus = bus;
        }
        public async Task<ExportExcellMessage> Handle(ExportCourseMemberQuery request, CancellationToken cancellationToken)
        {
            var result =  await _courseMemberRepositories.ExportListAsync(request.CourseMemberFilterDto, cancellationToken);
            if(result != null)
            {
                var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
                await sendEndpoint.Send(result, cancellationToken);
            }
            return result;
        }
    }
}
