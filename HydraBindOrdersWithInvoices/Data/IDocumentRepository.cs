using HydraBindOrdersWithInvoices.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HydraBindOrdersWithInvoices.Data
{
    public interface IDocumentRepository
    {
        List<DocumentItem> GetOrderItems(long invoiceId, int invoiceType);
        bool BindItems(List<DocumentItem> items);
    }
}
