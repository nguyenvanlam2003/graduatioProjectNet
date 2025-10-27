using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Line.RequestDto;
using GolfService.Application.Common.Interfaces.Line;
using MediatR;

namespace GolfService.Application.Booking_pitchs.LineAndPrice.Command
{
    public class UpdateLinePriceCommand : IRequest<string>
    {
        public LinePriceReqDto LinePriceReqDto { get; set; }
        public CancellationToken CancellationToken { get; set; }    
    }
    public class UpdateLinePriceCommandHandler : IRequestHandler<UpdateLinePriceCommand, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public UpdateLinePriceCommandHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(UpdateLinePriceCommand request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.UpdateLinePriceAsync(request.LinePriceReqDto, request.CancellationToken);
        }
    }
}
