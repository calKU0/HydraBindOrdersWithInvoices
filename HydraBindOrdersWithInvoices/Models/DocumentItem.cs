using HydraBindOrdersWithInvoices.Data.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace HydraBindOrdersWithInvoices.Models
{
    public class DocumentItem: INotifyPropertyChanged
    {
        public int ProductId { get; set; }

        public string ProductCode { get; set; }

        public string ProductName { get; set; }

        public int ClientId { get; set; }

        // Order details
        public int OrderId { get; set; }
        public short OrderType { get; set; }
        public short OrderLp { get; set; }
        public string OrderName { get; set; }
        public decimal OrderQuantity { get; set; }
        public decimal OrderPrice { get; set; }

        // Invoice details
        public int InvoiceId { get; set; }
        public short InvoiceType { get; set; }
        public short InvoiceLp { get; set; }
        public string InvoiceName { get; set; }
        public decimal InvoiceQuantity { get; set; }
        public decimal InvoicePrice { get; set; }
        public decimal InvoiceInitialPrice { get; set; }
        public decimal InvoiceTotalPrice { get; set; }
        public string InvoiceCurrency { get; set; }
        //public Warehouse Warehouse { get; set; }
        public bool IsFullyBound => IsBound && GetTotalBoundQuantity() >= InvoiceQuantity;
        public bool IsPartiallyBound => IsBound && GetTotalBoundQuantity() > 0 && GetTotalBoundQuantity() < InvoiceQuantity;
        public bool IsNotBound => !IsBound || GetTotalBoundQuantity() == 0;

        private decimal GetTotalBoundQuantity()
        {
            if (ChildItems != null && ChildItems.Count > 0)
                return ChildItems.Sum(x => x.QuantityToBind);

            return IsBound ? InvoiceQuantity : 0;
        }

        private bool _isBound;
        public bool IsBound
        {
            get => _isBound;
            set
            {
                _isBound = value;
                OnPropertyChanged();
                RefreshStatuses();
            }
        }

        private string _boundOrderNames;
        public string BoundOrderNames
        {
            get => _boundOrderNames;
            set
            {
                _boundOrderNames = value;
                OnPropertyChanged();
                RefreshStatuses();
            }
        }


        private decimal _quantityToBind;
        public decimal QuantityToBind
        {
            get => _quantityToBind;
            set
            {
                if (_quantityToBind != value)
                {
                    _quantityToBind = value;
                    OnPropertyChanged();
                    QuantityChanged?.Invoke(this);
                }
            }
        }

        public void RefreshStatuses()
        {
            OnPropertyChanged(nameof(IsFullyBound));
            OnPropertyChanged(nameof(IsPartiallyBound));
            OnPropertyChanged(nameof(IsNotBound));
        }
        public List<DocumentItem> ChildItems { get; set; } = new List<DocumentItem>();

        public event Action<DocumentItem> QuantityChanged;

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
