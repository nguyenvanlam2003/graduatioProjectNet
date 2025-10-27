using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Line.RequestDto;

namespace GolfService.Application.Common.Interfaces.Line
{
    public interface ILineAndPriceRepositories 
    {
        Task<string> AddLineAsync(LineReqDto addLineReqDto, CancellationToken cancellationToken);
        Task<string> AddLinePriceAsync(LinePriceReqDto addLinePriceReqDto, CancellationToken cancellationToken);
        Task<string> UpdateLineAsync(LineReqDto updateLineReqDto, CancellationToken cancellationToken);
        Task<string> UpdateLinePriceAsync(LinePriceReqDto addLinePriceReqDto, CancellationToken cancellationToken);
        Task<string> DeleteLineAsync(uint id, CancellationToken cancellationToken);
        Task<string> DeleteLinePriceAsync(uint id, CancellationToken cancellationToken);
        Task<string> ListLineAsync(uint branch_id);
        Task<string> GetLinePriceAsync(uint branch_id);
        Task<string> GetLineIdAsync(uint id, CancellationToken cancellationToken);
        Task<string> GetLinePriceIdAsync(uint id, CancellationToken cancellationToken);
    }
}
