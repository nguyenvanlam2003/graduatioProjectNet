using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.EInvoices;
using MediatR;

namespace GolfService.Application.Einvoices
{
    public class EinvoiceViettelCommand : IRequest<string>
    {
        public List<int> InvoiceIds { get; set; }
        public string TypeName { get; set; }
        public int TenantId { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class EinvoiceViettelCommandHandler : IRequestHandler<EinvoiceViettelCommand, string>
    {
        private readonly IEinvoiceViettelRepositories _einvoiceViettelRepositories;
        public EinvoiceViettelCommandHandler(IEinvoiceViettelRepositories einvoiceViettelRepositories)
        {
            _einvoiceViettelRepositories = einvoiceViettelRepositories;
        }
        public async Task<string> Handle(EinvoiceViettelCommand request, CancellationToken cancellationToken)
        {
            var result = await _einvoiceViettelRepositories.ExportEinvoiceViettel(request.InvoiceIds, request.TypeName, request.TenantId, request.CancellationToken);
            return result;
        }
    }
}
