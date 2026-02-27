using HydraBindOrdersWithInvoices.Data;
using HydraBindOrdersWithInvoices.Data.Enums;
using HydraBindOrdersWithInvoices.Infrastructure;
using HydraBindOrdersWithInvoices.Models;
using HydraBindOrdersWithInvoices.Services;
using HydraBindOrdersWithInvoices.Settings;
using HydraBindOrdersWithInvoices.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace HydraBindOrdersWithInvoices.ViewModels
{
    public class MainViewModel
    {
        private readonly IDocumentRepository _repository;
        public ICommand SelectCommand { get; }
        public ICommand BindCommand { get; }
        private List<DocumentItem> _items;
        public ObservableCollection<DocumentItem> Items { get; set; }
            = new ObservableCollection<DocumentItem>();

        public Func<Window> GetOwnerWindow { get; set; }
        public Action CloseAction { get; set; }
        public XlApiService _xlApiService { get; set; }
        private readonly int InvoiceId;
        private readonly int InvoiceType;
        public MainViewModel(int documentId, int documentType, string database)
        {
            InvoiceId = documentId;
            InvoiceType = documentType;

            _repository = new DocumentRepository(database);
            _xlApiService = new XlApiService(new XlApiSettings
            {
                ApiVersion = 20251,
                ProgramName = "HydraBindOrdersWithInvoices",
            });
            SelectCommand = new RelayCommand<DocumentItem>(OnSelect);
            BindCommand = new RelayCommand(OnBind);

            LoadData();
        }

        private void LoadData()
        {
            var rawItems = _repository.GetOrderItems(InvoiceId, InvoiceType);

            var grouped = rawItems
                .GroupBy(x => new
                {
                    x.ProductId,
                    x.ProductCode,
                    x.ProductName,
                    x.ClientId,
                    x.InvoiceQuantity,
                    x.InvoiceLp
                })
                .Select(g => {
                    var first = g.First(); // Get common invoice data from the first child
                    return new DocumentItem
                    {
                        ProductId = g.Key.ProductId,
                        ProductCode = g.Key.ProductCode,
                        ProductName = g.Key.ProductName,
                        ClientId = g.Key.ClientId,
                        
                        InvoiceQuantity = g.Key.InvoiceQuantity,
                        InvoiceLp = g.Key.InvoiceLp,
                        InvoiceId = first.InvoiceId,
                        InvoiceType = first.InvoiceType,
                        InvoicePrice = first.InvoicePrice,
                        InvoiceInitialPrice = first.InvoiceInitialPrice,
                        InvoiceCurrency = first.InvoiceCurrency,

                        OrderQuantity = g.Sum(x => x.OrderQuantity),
                        OrderName = string.Join(", ", g.Select(x => x.OrderName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()),
                        ChildItems = g.ToList()
                    };
                })
                .ToList();


            Items.Clear();
            foreach (var item in grouped)
                Items.Add(item);

            // --- AUTOMATION LOGIC START ---
            foreach (var parentItem in Items)
            {
                decimal totalAvailableFromOrders = parentItem.ChildItems.Sum(c => GetRemainingOrderQuantity(c.OrderId, c.OrderLp, c.OrderQuantity));

                // Only auto-bind if the invoice fits within what's ACTUALLY left globally
                if (parentItem.InvoiceQuantity > 0 && parentItem.InvoiceQuantity <= totalAvailableFromOrders)
                {
                    decimal remainingInvoiceToFill = parentItem.InvoiceQuantity;

                    foreach (var child in parentItem.ChildItems)
                    {
                        decimal globalAvailable = GetRemainingOrderQuantity(child.OrderId, child.OrderLp, child.OrderQuantity, child);

                        // Bind the smaller of: what the invoice needs OR what the order line has left globally
                        decimal amountToBind = Math.Min(remainingInvoiceToFill, globalAvailable);

                        child.QuantityToBind = amountToBind;
                        remainingInvoiceToFill -= amountToBind;
                    }

                    if (parentItem.ChildItems.Any(x => x.QuantityToBind > 0))
                    {
                        var boundOrders = parentItem.ChildItems.Where(x => x.QuantityToBind > 0).Select(x => x.OrderName).Distinct();
                        parentItem.BoundOrderNames = string.Join(", ", boundOrders);
                        parentItem.IsBound = true;
                        parentItem.OrderQuantity = parentItem.ChildItems.Sum(x => x.QuantityToBind);
                    }
                }
            }
            // --- AUTOMATION LOGIC END ---
        }

        private void OnSelect(DocumentItem selected)
        {
            if (selected == null)
                return;

            // Pass the raw child items to the details window
            var owner = GetOwnerWindow?.Invoke() ?? System.Windows.Application.Current.Windows.OfType<Window>().SingleOrDefault(x => x.IsActive);

            var window = new OrderDetailsWindow(selected.ChildItems, (child) =>
            {
                return GetRemainingOrderQuantity(child.OrderId, child.OrderLp, child.OrderQuantity, child);
            }, owner);

            if (window.ShowDialog() == true)
            {
                // 1. Calculate values first
                var boundOrders = selected.ChildItems
                    .Where(x => x.QuantityToBind > 0)
                    .Select(x => x.OrderName)
                    .Distinct()
                    .ToList();

                // 2. Update the properties (This triggers OnPropertyChanged)
                selected.BoundOrderNames = string.Join(", ", boundOrders);
                selected.IsBound = boundOrders.Any();
                selected.OrderQuantity = selected.ChildItems.Sum(x => x.QuantityToBind);
                selected.RefreshStatuses();
            }
        }

        private void OnBind()
        {
            // Group by Parent Item to handle the logic per Invoice Line
            var parentItemsToProcess = Items.Where(x => x.IsBound).ToList();

            if (!parentItemsToProcess.Any())
            {
                MessageBox.Show("Nie wybrano żadnych pozycji do spięcia.", "Informacja");
                return;
            }

            try
            {
                _xlApiService.Login();
                _xlApiService.ManageTransaction(0);

                int documentId = _xlApiService.OpenDocument(InvoiceId, TradingDocumentType.FZ);

                foreach (var parent in parentItemsToProcess)
                {
                    // 1. Remove the original item from the ERP document
                    _xlApiService.RemoveItemFromDocument(documentId, parent.InvoiceLp);

                    // 2. Add items for each binding to an Order (ZZ)
                    decimal totalBoundQty = 0;
                    var activeBindings = parent.ChildItems.Where(c => c.QuantityToBind > 0);

                    foreach (var binding in activeBindings)
                    {
                        // This adds a line linked to the Order
                        _xlApiService.AddItemToDocument(documentId, binding);
                        totalBoundQty += binding.QuantityToBind;
                    }

                    // 3. Add "Additional Item" if there is remaining quantity not linked to any order
                    decimal remainingQty = parent.InvoiceQuantity - totalBoundQty;
                    if (remainingQty > 0)
                    {
                        // Create a temporary item representing the unbound portion
                        var unboundItem = new DocumentItem
                        {
                            ProductCode = parent.ProductCode,
                            QuantityToBind = remainingQty,
                            InvoicePrice = parent.InvoicePrice,
                            InvoiceInitialPrice = parent.InvoiceInitialPrice,
                            InvoiceCurrency = parent.InvoiceCurrency,
                            // Set Order details to 0/null so it's not linked to any ZZ
                            OrderId = 0,
                            OrderLp = 0,
                            OrderType = 0
                        };

                        _xlApiService.AddItemToDocument(documentId, unboundItem);
                    }
                }

                _xlApiService.CloseDocument(documentId, DocumentStatus.Bufor);
                _xlApiService.ManageTransaction(1);

                MessageBox.Show("Pozycje zostały przetworzone i spięte pomyślnie!", "Sukces");
                LoadData();
            }
            catch (Exception ex)
            {      
                MessageBox.Show(ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                try
                {
                    _xlApiService.ManageTransaction(2);
                }
                catch (Exception rollbackEx)
                {
                }
            }
            finally
            {
                _xlApiService.Logout();
            }
        }

        private decimal GetRemainingOrderQuantity(int orderId, short orderLp, decimal originalOrderQty, DocumentItem currentExclusion = null)
        {
            // Sum up all QuantityToBind across ALL parent items for this specific order line
            var alreadyBoundGlobally = Items
                .SelectMany(x => x.ChildItems)
                .Where(x => x.OrderId == orderId && x.OrderLp == orderLp && x != currentExclusion)
                .Sum(x => x.QuantityToBind);

            return originalOrderQty - alreadyBoundGlobally;
        }
    }
}
