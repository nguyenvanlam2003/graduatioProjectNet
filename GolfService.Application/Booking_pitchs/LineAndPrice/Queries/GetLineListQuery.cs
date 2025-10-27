using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Line;
using MediatR;

namespace GolfService.Application.Booking_pitchs.LineAndPrice.Queries
{
    public class GetLineListQuery : IRequest<string>
    {
        public uint branch_id
        {
            get; set;
        }
        CancellationToken cancellationToken
        {
            get; set;
        }
    }
    public class GetLineListQueryHandler : IRequestHandler<GetLineListQuery, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public GetLineListQueryHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(GetLineListQuery request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.ListLineAsync(request.branch_id);
        }
    }
}
