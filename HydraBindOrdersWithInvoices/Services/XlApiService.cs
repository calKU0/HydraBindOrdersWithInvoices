using cdn_api;
using HydraBindOrdersWithInvoices.Data.Enums;
using HydraBindOrdersWithInvoices.Models;
using HydraBindOrdersWithInvoices.Settings;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace HydraBindOrdersWithInvoices.Services
{
    public class XlApiService : IXlApiService
    {
        [DllImport("ClaRUN.dll")]
        public static extern void AttachThreadToClarion(int _flag);
        private readonly XlApiSettings _config;
        private int _sessionId;
        public XlApiService(XlApiSettings config)
        {
            _config = config;
        }

        public int AddItemToDocument(int documentId, DocumentItem item)
        {
            XLDokumentElemInfo_20251 xLDokumentElem = new XLDokumentElemInfo_20251
            {
                Wersja = _config.ApiVersion,
                TowarKod = item.ProductCode,
                Ilosc = item.QuantityToBind.ToString(),
                Cena = item.InvoicePrice.ToString(),
                CenaP = item.InvoiceInitialPrice.ToString(),
                Waluta = item.InvoiceCurrency,
            };

            if (item.OrderId > 0)
            {
                xLDokumentElem.ZamFirma = 449892;
                xLDokumentElem.ZamLp = item.OrderLp;
                xLDokumentElem.ZamNumer = item.OrderId;
                xLDokumentElem.ZamTyp = item.OrderType;
            }

            int result = cdn_api.cdn_api.XLDodajPozycje(documentId, xLDokumentElem);

            if (result != 0)
            {
                string errorDescription = CheckError(result, XlApiFunctionCode.DodajPozycje);
                throw new Exception($"Błąd przy dodawaniu pozycji {item.ProductCode}. Kod: {result}. Opis: {errorDescription}");
            }

            return result;
        }

        private string CheckError(int errorCode, XlApiFunctionCode functionCode)
        {
            AttachThreadToClarion(1);
            XLKomunikatInfo_20251 xLKomunikat = new XLKomunikatInfo_20251
            {
                Wersja = _config.ApiVersion,
                Funkcja = (int)functionCode,
                Blad = errorCode,
                Tryb = 0
            };
            int result = cdn_api.cdn_api.XLOpisBledu(xLKomunikat);

            if (result == 0)
                return xLKomunikat.OpisBledu;
            else
                return $"Błąd przy próie sprawdzania błędu. Kod: {result}";
        }

        public bool CloseDocument(int documentId, DocumentStatus status)
        {
            AttachThreadToClarion(1);
            int result = -1;

            XLZamkniecieDokumentuInfo_20251 xLZamkniecieDokumentu = new XLZamkniecieDokumentuInfo_20251
            {
                Wersja = _config.ApiVersion,
                Tryb = (int)status
            };
            result = cdn_api.cdn_api.XLZamknijDokument(documentId, xLZamkniecieDokumentu);

            if (result != 0)
            {
                string errorDescription = CheckError(result, XlApiFunctionCode.ZamknijDokument);
                throw new Exception($"Błąd przy zamykaniu dokumentu. Kod: {result}. Opis: {errorDescription}");
            }

            return true;
        }

        public bool Login()
        {
            AttachThreadToClarion(1);
            XLLoginInfo_20251 xLLoginInfo = new XLLoginInfo_20251
            {
                Wersja = _config.ApiVersion,
                ProgramID = _config.ProgramName,
                Baza = _config.Database,
                OpeIdent = _config.Username,
                OpeHaslo = _config.Password,
                TrybWsadowy = 1
            };

            int result = cdn_api.cdn_api.XLLogin(xLLoginInfo, ref _sessionId);

            if (result != 0)
            {
                throw new Exception($"Błąd logowania. Kod: {result}");
            }

            return true;
        }

        public bool Logout()
        {
            XLLogoutInfo_20251 xLLogoutInfo = new XLLogoutInfo_20251
            {
                Wersja = _config.ApiVersion,
            };

            int result = cdn_api.cdn_api.XLLogout(_sessionId);

            if (result != 0) 
            {
                throw new Exception($"Błąd wylogowania. Kod: {result}");
            }

            return true;
        }

        public string ManageTransaction(int type, string token = "")
        {
            XLTransakcjaInfo_20251 xLTransakcja = new XLTransakcjaInfo_20251
            {
                Wersja = _config.ApiVersion,
                Tryb = type
            };
            if (string.IsNullOrEmpty(token) && type != 0)
            {
                xLTransakcja.Token = token;
            }
            int result = cdn_api.cdn_api.XLTransakcja(_sessionId, xLTransakcja);

            if (result != 1) 
            {
                throw new Exception($"Błąd transkacji. Kod: {result}");
            }

            return xLTransakcja.Token;
        }

        public int OpenDocument(int documentId, TradingDocumentType documentType)
        {
            int result = -1;
            int refDocumentId = 0;

            XLOtwarcieNagInfo_20251 xLOtwarcieNag = new XLOtwarcieNagInfo_20251
            {
                Wersja = _config.ApiVersion,
                Tryb = 2,
                GIDTyp = (int)documentType,
                GIDNumer = documentId,
                GIDFirma = 449892,
                GIDLp = 0,
                TrNTyp = 1,
            };

            result = cdn_api.cdn_api.XLOtworzDokument(_sessionId, ref refDocumentId, xLOtwarcieNag);

            if (result != 0)
            {
                string errorDescription = CheckError(result, XlApiFunctionCode.OtworzDokumentHan);
                throw new Exception($"Błąd otwierania dokumentu. Kod: {result}. Opis {errorDescription}");
            }

            return refDocumentId;
        }

        public bool RemoveItemFromDocument(int documentId, int itemLp)
        {
            int result = -1;

            XLUsunElemInfo_20251 xLUsunElemInfo = new XLUsunElemInfo_20251
            {
                Wersja = _config.ApiVersion,
                Pozycja = itemLp
            };

            result = cdn_api.cdn_api.XLUsunPozycje(documentId, xLUsunElemInfo);

            if (result != 0)
            {
                string errorDescription = CheckError(result, XlApiFunctionCode.UsunPozycje);
                throw new Exception($"Błąd przy usuwaniu pozycji LP {itemLp}. Kod: {result}. Opis: {errorDescription}");
            }

            return true;
        }
    }
}
