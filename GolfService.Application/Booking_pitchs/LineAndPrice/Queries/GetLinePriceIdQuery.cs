using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Line;
using MediatR;

namespace GolfService.Application.Booking_pitchs.LineAndPrice.Queries
{
    public class GetLinePriceIdQuery : IRequest<string>
    {
        public uint id { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class GetLinePriceIdQueryHandler : IRequestHandler<GetLinePriceIdQuery, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public GetLinePriceIdQueryHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(GetLinePriceIdQuery request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.GetLinePriceIdAsync(request.id, cancellationToken);
        }
    }

}
