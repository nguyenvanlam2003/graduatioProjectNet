using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Line;
using MediatR;

namespace GolfService.Application.Booking_pitchs.LineAndPrice.Command
{
    public class DeleteLineAndPriceCommand  : IRequest<string>
    {
        public uint Id { get; set; }
       public CancellationToken Cancellation { get; set; }
    }
    public class DeleteLineAndPriceCommandHandler : IRequestHandler<DeleteLineAndPriceCommand, string>
    {

        private readonly ILineAndPriceRepositories _lineAndPriceRepositories;
        public DeleteLineAndPriceCommandHandler(ILineAndPriceRepositories lineAndPriceRepositories)
        {
            _lineAndPriceRepositories = lineAndPriceRepositories;
        }
        public async Task<string> Handle(DeleteLineAndPriceCommand request, CancellationToken cancellationToken)
        {
            
            return await _lineAndPriceRepositories.DeleteLinePriceAsync(request.Id, request.Cancellation);
        }
    }
}
