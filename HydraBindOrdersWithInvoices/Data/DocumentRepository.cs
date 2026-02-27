using HydraBindOrdersWithInvoices.Models;
using System.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HydraBindOrdersWithInvoices.Data
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly string _connectionString;

        public DocumentRepository(string database)
        {
            _connectionString = $"Server=xxxx;Database={database};User Id=xxxx;Password=xxxx;Connection Timeout=5;TrustServerCertificate=True";
        }

        public bool BindItems(List<DocumentItem> items)
        {
            const string SqlText = @"
            UPDATE cdn.TraSElem
                SET TrS_ZlcNumer = @SourceOrderId,
                    TrS_ZlcTyp = @SourceOrderType,
                    TrS_ZlcLp = @SourceOrderLp,
                    TrS_ZlcFirma = 449892
                WHERE TrS_GIDNumer = @InvoiceId 
                    AND TrS_GIDTyp = @InvoiceType 
                    AND TrS_GIDLp = @InvoiceLp";

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        foreach (var parentItem in items)
                        {
                            // We only process children where a quantity was actually bound
                            foreach (var child in parentItem.ChildItems.Where(c => c.QuantityToBind > 0))
                            {
                                using (var command = new SqlCommand(SqlText, connection, transaction))
                                {
                                    // Order (Source) Information
                                    command.Parameters.AddWithValue("@SourceOrderId", child.OrderId);
                                    command.Parameters.AddWithValue("@SourceOrderType", child.OrderType);
                                    command.Parameters.AddWithValue("@SourceOrderLp", child.OrderLp);

                                    // Invoice (Target) Information
                                    command.Parameters.AddWithValue("@InvoiceId", child.InvoiceId);
                                    command.Parameters.AddWithValue("@InvoiceType", child.InvoiceType);
                                    command.Parameters.AddWithValue("@InvoiceLp", child.InvoiceLp);

                                    command.ExecuteNonQuery();
                                }
                            }
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return false;
                    }
                }
            }
        }

        public List<DocumentItem> GetOrderItems(long invoiceId, int invoiceType)
        {
            const string SqlText = @"
            ;WITH OrderAgg AS (
                SELECT 
                    ZaE_GIDNumer,
                    ZaE_GIDLp,
                    ZaE_TwrNumer,
                    ZaE_CenaUzgodniona,
                    SUM(ZaE_Ilosc) AS OrderQuantity
                FROM cdn.ZamElem WITH (NOLOCK)
                GROUP BY 
                    ZaE_GIDNumer,
                    ZaE_GIDLp,
                    ZaE_TwrNumer,
                    ZaE_CenaUzgodniona
            ),
            InvoiceAgg AS (
                SELECT 
                    TrS_ZlcNumer,
                    TrS_ZlcLp,
                    SUM(TrS_Ilosc) AS InvoiceQuantity
                FROM cdn.TraSElem WITH (NOLOCK)
                WHERE TrS_ZlcNumer <> 0
                GROUP BY 
                    TrS_ZlcNumer,
                    TrS_ZlcLp
            ),
            OrderFiltered AS (
                SELECT
                    ZaN.ZaN_GIDNumer AS OrderId,
                    ZaN.ZaN_GIDTyp AS OrderType,
                    OA.ZaE_GIDLp AS OrderLp,
                    ZaN.ZaN_KntNumer AS ClientId,
                    OA.ZaE_TwrNumer AS ProductId,
                    OA.OrderQuantity AS OrderQuantity,
                    convert(decimal(15,2),OA.ZaE_CenaUzgodniona * (ZaN_KursL / ZaN_KursM)) AS OrderPrice,
                    CDN.NumerDokumentuTRN(CDN.DokMapTypDokumentu(ZaN_GIDTyp, ZaN_ZamTyp, ZaN_Rodzaj),0, 0, ZaN_ZamNumer, ZaN_ZamRok, ZaN_ZamSeria) AS OrderName
                FROM cdn.ZamNag ZaN WITH (NOLOCK)
                JOIN OrderAgg OA ON OA.ZaE_GIDNumer = ZaN.ZaN_GIDNumer
                LEFT JOIN InvoiceAgg IA ON IA.TrS_ZlcNumer = OA.ZaE_GIDNumer AND IA.TrS_ZlcLp = OA.ZaE_GIDLp
                WHERE 
                    ZaN.ZaN_ZamTyp = 1152
                    AND ZaN.ZaN_Stan IN (2,3,4,5)
                    AND ISNULL(IA.InvoiceQuantity,0) < OA.OrderQuantity
            ),
            InvoiceSum AS (
                SELECT 
                    TrS_GIDNumer as [InvoiceId],
                    TrS_GIDTyp as [InvoiceType],
                    TrS_GIDLp as [InvoiceLp],
                    SUM(TrS_Ilosc) AS InvoiceQuantity
                FROM cdn.TraSElem WITH (NOLOCK)
                GROUP BY TrS_GIDNumer, TrS_GIDLp, TrS_GIDTyp
            )

            SELECT
                TrE.TrE_TwrNumer AS ProductId,
                TrE.TrE_TwrKod   AS ProductCode,
                TrE.TrE_TwrNazwa AS ProductName,
                TrE.TrE_KntNumer AS ClientId,
                
                -- Order details
                ZF.OrderId AS OrderId,
                ZF.OrderType AS OrderType,
                ZF.OrderLp AS OrderLp,
                ZF.OrderName as OrderName,
                ISNULL(ZF.OrderQuantity,0) AS OrderQuantity,
                ZF.OrderPrice as [OrderPrice],

                -- Invoice details
                TrN.TrN_GIDNumer as InvoiceId,
                TrN.TrN_GIDTyp as InvoiceType,
                RS.InvoiceLp as InvoiceLp,
                CDN.NumerDokumentuTRN(TrN_GIDTyp, TrN_SpiTyp, TrN_TrNTyp, TrN_TrNNumer, TrN_TrNRok, TrN_TrNSeria) as InvoiceName,
                ISNULL(RS.InvoiceQuantity,0) AS InvoiceQuantity,
                TrE.TrE_Cena as [InvoicePrice],
                TrE.TrE_Poczatkowa as [InvoiceInitialPrice],
                TrE.TrE_WartoscPoRabacie as [InvoiceTotalPrice],
                TrE.TrE_Waluta as [InvoiceCurrency]

            FROM cdn.Tranag TrN
            JOIN cdn.TraElem TrE ON TrN.TrN_GIDNumer = TrE.TrE_GIDNumer AND TrN.TrN_GIDTyp = TrE.TrE_GIDTyp
            JOIN InvoiceSum RS ON RS.InvoiceId = TrE.TrE_GIDNumer AND RS.InvoiceType = TrE.TrE_GIDTyp AND RS.InvoiceLp = TrE.TrE_GIDLp
            JOIN cdn.TraSElem TrS ON TrE.TrE_GIDNumer = TrS.TrS_GIDNumer and TrE.TrE_GIDTyp = trs.TrS_GIDTyp and TrE.TrE_GIDLp = trs.TrS_GIDLp
            JOIN OrderFiltered ZF ON ZF.ClientId = TrE.TrE_KntNumer AND ZF.ProductId = TrE.TrE_TwrNumer

            WHERE 
                TrN.TrN_GIDTyp = @InvoiceType
                AND TrN.TrN_GIDNumer = @InvoiceId
                AND TrS.TrS_ZlcNumer = 0";

        var result = new List<DocumentItem>();

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(SqlText, connection))
            {
                command.Parameters.AddWithValue("@InvoiceId", invoiceId);
                command.Parameters.AddWithValue("@InvoiceType", invoiceType);

                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(new DocumentItem
                        {
                            ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
                            ProductCode = reader.GetString(reader.GetOrdinal("ProductCode")),
                            ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
                            ClientId = reader.GetInt32(reader.GetOrdinal("ClientId")),
                            OrderName = reader["OrderName"]?.ToString(),
                            OrderId = reader.GetInt32(reader.GetOrdinal("OrderId")),
                            OrderType = reader.GetInt16(reader.GetOrdinal("OrderType")),
                            OrderLp = reader.GetInt16(reader.GetOrdinal("OrderLp")),
                            OrderQuantity = reader.GetDecimal(reader.GetOrdinal("OrderQuantity")),
                            OrderPrice = reader.GetDecimal(reader.GetOrdinal("OrderPrice")),
                            InvoiceId = reader.GetInt32(reader.GetOrdinal("InvoiceId")),
                            InvoiceType = reader.GetInt16(reader.GetOrdinal("InvoiceType")),
                            InvoiceLp = reader.GetInt16(reader.GetOrdinal("InvoiceLp")),
                            InvoiceName = reader["InvoiceName"].ToString(),
                            InvoiceQuantity = reader.GetDecimal(reader.GetOrdinal("InvoiceQuantity")),
                            InvoicePrice = reader.GetDecimal(reader.GetOrdinal("InvoicePrice")),
                            InvoiceInitialPrice = reader.GetDecimal(reader.GetOrdinal("InvoiceInitialPrice")),
                            InvoiceTotalPrice = reader.GetDecimal(reader.GetOrdinal("InvoiceTotalPrice")),
                            InvoiceCurrency = reader.GetString(reader.GetOrdinal("InvoiceCurrency"))
                        });
                    }
                }
            }

            return result;
        }
    }
}
