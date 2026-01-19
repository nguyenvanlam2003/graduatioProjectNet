using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.EInvoices;
using GolfService.Infrastructure.Dtos.Bkav;
using MediatR;

namespace GolfService.Application.Einvoices;
public class EinvoiceBkavCommand : IRequest<string>
{
    public EinvoiceBkavDto EinvoiceBkav { get; set; }
    public CancellationToken cancellationToken { get; set; }
}

public class EinvoiceBkavCommandHandler : IRequestHandler<EinvoiceBkavCommand, string>
{
    private readonly IEinvoiceBkav _einvoiceBkavRepository;
    public EinvoiceBkavCommandHandler(IEinvoiceBkav einvoiceBkavRepository)
    {
        _einvoiceBkavRepository = einvoiceBkavRepository;
    }
    public async Task<string> Handle(EinvoiceBkavCommand request, CancellationToken cancellationToken)
    {
        // Xử lý logic của bạn ở đây
        // Ví dụ: gọi đến dịch vụ hoặc thực hiện các thao tác khác
        var result = await _einvoiceBkavRepository.ExportEinvoiceBkav(request.EinvoiceBkav, request.cancellationToken);
        return result;
    }
}
