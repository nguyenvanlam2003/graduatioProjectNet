using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Line;
using MediatR;

namespace GolfService.Application.Booking_pitchs.LineAndPrice.Queries
{
    public class GetLineIdQuery : IRequest<string>
    {
        public uint id { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class GetLineIdQueryHandler : IRequestHandler<GetLineIdQuery, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public GetLineIdQueryHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(GetLineIdQuery request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.GetLineIdAsync(request.id, cancellationToken);
        }
    }
}
