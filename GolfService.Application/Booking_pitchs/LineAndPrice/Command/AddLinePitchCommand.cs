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
    public class AddLinePitchCommand : IRequest<string>
    {
       public LineReqDto addLineReqDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class AddLinePitchCommandHandler : IRequestHandler<AddLinePitchCommand, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public AddLinePitchCommandHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(AddLinePitchCommand request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.AddLineAsync(request.addLineReqDto, cancellationToken);
        }
    }
}
