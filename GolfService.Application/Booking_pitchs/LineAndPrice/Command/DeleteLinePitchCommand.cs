using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Line;
using MediatR;

namespace GolfService.Application.Booking_pitchs.LineAndPrice.Command
{
    public class DeleteLinePitchCommand : IRequest<string>
    {
        public uint id { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class DeleteLinePitchCommandHandler : IRequestHandler<DeleteLinePitchCommand, string>
    {
        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public DeleteLinePitchCommandHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(DeleteLinePitchCommand request, CancellationToken cancellationToken)
        {
            return await _lineAndPriceRepositories.DeleteLineAsync(request.id, cancellationToken);
        }
    }
}
