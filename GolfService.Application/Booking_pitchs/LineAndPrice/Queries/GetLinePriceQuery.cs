using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Line;
using MediatR;

namespace GolfService.Application.Booking_pitchs.LineAndPrice.Queries
{
    public class GetLinePriceQuery :IRequest<string>
    {
        public uint branch_id { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class GetLinePriceQueryHandler : IRequestHandler<GetLinePriceQuery, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public GetLinePriceQueryHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(GetLinePriceQuery request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.GetLinePriceAsync(request.branch_id);
        }
    }
}
