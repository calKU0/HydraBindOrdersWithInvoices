using HydraBindOrdersWithInvoices.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HydraBindOrdersWithInvoices.ViewModels
{
    public class OrderDetailsViewModel : INotifyPropertyChanged
    {
        private readonly Func<DocumentItem, decimal> _getGlobalRemainingFunc;
        public ObservableCollection<DocumentItem> Items { get; }

        private decimal _remainingQuantity;
        public decimal RemainingQuantity
        {
            get => _remainingQuantity;
            set
            {
                _remainingQuantity = value;
                OnPropertyChanged();
            }
        }

        private decimal InvoiceQuantityTotal;

        public OrderDetailsViewModel(List<DocumentItem> items, Func<DocumentItem, decimal> getGlobalRemainingFunc)
        {
            Items = new ObservableCollection<DocumentItem>(items);

            InvoiceQuantityTotal = items.FirstOrDefault()?.InvoiceQuantity ?? 0;

            foreach (var item in Items)
                item.QuantityChanged += OnRowQuantityChanged;

            Recalculate();
            _getGlobalRemainingFunc = getGlobalRemainingFunc;
        }

        private void OnRowQuantityChanged(DocumentItem changedRow)
        {
            // 1. Invoice Limit (Current View)
            var sumOtherRowsInThisView = Items.Where(x => x != changedRow).Sum(x => x.QuantityToBind);
            var remainingFromInvoice = InvoiceQuantityTotal - sumOtherRowsInThisView;

            // 2. Global Order Limit (Across all Invoice lines)
            var remainingOnOrderLineGlobally = _getGlobalRemainingFunc(changedRow);

            var maxAllowed = Math.Max(0, Math.Min(remainingFromInvoice, remainingOnOrderLineGlobally));

            if (changedRow.QuantityToBind > maxAllowed)
            {
                changedRow.QuantityToBind = maxAllowed;
            }

            Recalculate();
        }

        private void Recalculate()
        {
            var used = Items.Sum(x => x.QuantityToBind);
            RemainingQuantity = InvoiceQuantityTotal - used;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
