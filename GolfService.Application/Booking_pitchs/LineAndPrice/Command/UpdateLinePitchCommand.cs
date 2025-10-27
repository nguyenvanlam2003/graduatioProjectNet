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
    public class UpdateLinePitchCommand : IRequest<string>
    {
        public LineReqDto updateLineReqDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class UpdateLinePriceHandler : IRequestHandler<UpdateLinePitchCommand, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public UpdateLinePriceHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(UpdateLinePitchCommand request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.UpdateLineAsync(request.updateLineReqDto, request.cancellationToken);
        }
    }
}
