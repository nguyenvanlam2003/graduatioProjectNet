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
    public class AddLinePriceCommand : IRequest<string>
    {
        public LinePriceReqDto addLinePriceReqDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class AddLinePriceCommandHandler : IRequestHandler<AddLinePriceCommand, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public AddLinePriceCommandHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(AddLinePriceCommand request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.AddLinePriceAsync(request.addLinePriceReqDto, cancellationToken);
        }
    }
}
