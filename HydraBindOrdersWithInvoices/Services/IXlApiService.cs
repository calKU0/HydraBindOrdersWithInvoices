using HydraBindOrdersWithInvoices.Data.Enums;
using HydraBindOrdersWithInvoices.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HydraBindOrdersWithInvoices.Services
{
    public interface IXlApiService
    {
        bool Login();
        bool Logout();
        bool RemoveItemFromDocument(int documentId, int itemLp);
        int AddItemToDocument(int documentId, DocumentItem item);
        int OpenDocument(int documentId, TradingDocumentType documentType);
        bool CloseDocument(int documentId, DocumentStatus status);
        string ManageTransaction(int type, string token = "");
    }
}
