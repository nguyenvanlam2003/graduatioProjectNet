using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.RequestDto;
using GolfService.Share.SeeWork;

namespace GolfService.Application.Common.Interfaces.Reports
{
    public interface ICourseMemberRepositories
    {
        Task<string> GetListAsync(CourseMemberFilterDto courseMemberFilterDto, string fullUrl, CancellationToken cancellationToken);
        Task<ExportExcellMessage> ExportListAsync(ExportCourseMemberFilterDto courseMemberFilterDto, CancellationToken cancellationToken);
    }
}
