using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.RequestDto;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.CourseMembershipSummary.Queries
{
    public class CourseMemberQuery : IRequest<string>
    {
        public CourseMemberFilterDto CourseMemberFilterDto { get; set; }
        public string FullUrl { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class CourseMemberQueryHandler : IRequestHandler<CourseMemberQuery, string>
    {
        private readonly ICourseMemberRepositories _courseMemberRepositories;
        public CourseMemberQueryHandler(ICourseMemberRepositories courseMemberRepositories)
        {
            _courseMemberRepositories = courseMemberRepositories;
        }
        public async Task<string> Handle(CourseMemberQuery request, CancellationToken cancellationToken)
        {
            return await _courseMemberRepositories.GetListAsync(request.CourseMemberFilterDto, request.FullUrl, request.CancellationToken);
        }
    }
}
