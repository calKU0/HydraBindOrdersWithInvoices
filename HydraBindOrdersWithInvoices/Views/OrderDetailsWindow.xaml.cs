using HydraBindOrdersWithInvoices.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HydraBindOrdersWithInvoices.Views
{
    public partial class OrderDetailsWindow : Window
    {
        private readonly List<DocumentItem> _originalItems;
        private readonly Dictionary<DocumentItem, decimal> _snapshot = new Dictionary<DocumentItem, decimal>();
        private const int TargetColumnIndex = 5;
        public OrderDetailsWindow()
        {
            InitializeComponent();
        }
        public OrderDetailsWindow(List<DocumentItem> items, Func<DocumentItem, decimal> getGlobalRemainingFunc, Window owner) : this()
        {
            this.Owner = owner;
            _originalItems = items;

            // Take a snapshot for Rollback (Cancel button)
            foreach (var item in _originalItems)
            {
                _snapshot[item] = item.QuantityToBind;
            }

            // PASS the function to the ViewModel
            DataContext = new ViewModels.OrderDetailsViewModel(_originalItems, getGlobalRemainingFunc);

            // Set initial focus to the editable column
            this.Loaded += (s, e) => SetCellFocus(this.ItemsDataGrid, 0, TargetColumnIndex);
        }

        private void BindButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            RollbackChanges();
            DialogResult = false;
            Close();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (DialogResult != true)
            {
                RollbackChanges();
            }
            base.OnClosing(e);
        }

        private void RollbackChanges()
        {
            foreach (var item in _originalItems)
            {
                if (_snapshot.ContainsKey(item))
                    item.QuantityToBind = _snapshot[item];
            }
        }

        private void DataGrid_GotFocus(object sender, RoutedEventArgs e)
        {
            // Check if the focused element is a DataGridCell
            if (e.OriginalSource is DataGridCell cell && !cell.IsReadOnly)
            {
                DataGrid dataGrid = sender as DataGrid;
                if (dataGrid != null)
                {
                    dataGrid.BeginEdit();

                    var textBox = GetVisualChild<TextBox>(cell);
                    textBox?.Focus();
                    textBox?.SelectAll();
                }
            }
        }

        private T GetVisualChild<T>(Visual parent) where T : Visual
        {
            T child = default(T);
            int numVisuals = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < numVisuals; i++)
            {
                Visual v = (Visual)VisualTreeHelper.GetChild(parent, i);
                child = v as T ?? GetVisualChild<T>(v);
                if (child != null) break;
            }
            return child;
        }

        private void DataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var dg = sender as DataGrid;
            if (dg == null) return;

            if (e.Key == Key.Enter || e.Key == Key.Tab || e.Key == Key.Down)
            {
                int currentRowIndex = dg.Items.IndexOf(dg.CurrentCell.Item);
                bool isLastRow = currentRowIndex == dg.Items.Count - 1;

                if (isLastRow && (e.Key == Key.Enter || e.Key == Key.Tab))
                {
                    e.Handled = true;
                    ApplyButton.Focus();
                    return;
                }

                if (e.Key == Key.Down || e.Key == Key.Enter || e.Key == Key.Tab)
                {
                    e.Handled = true;
                    MoveToNextRow(dg, TargetColumnIndex, e.Key);
                }
            }
            else if (e.Key == Key.Up)
            {
                e.Handled = true;
                MoveToPreviousRow(dg, TargetColumnIndex);
            }
        }

        private void MoveToNextRow(DataGrid dg, int columnIndex, Key key)
        {
            int currentRowIndex = dg.Items.IndexOf(dg.CurrentCell.Item);
            int nextRowIndex = currentRowIndex + 1;

            if (nextRowIndex >= dg.Items.Count)
            {
                nextRowIndex = 0;
            }

            SetCellFocus(dg, nextRowIndex, columnIndex);
        }

        private void MoveToPreviousRow(DataGrid dg, int columnIndex)
        {
            int currentRowIndex = dg.Items.IndexOf(dg.CurrentCell.Item);
            int nextRowIndex = currentRowIndex - 1;

            if (nextRowIndex < 0) nextRowIndex = dg.Items.Count - 1;

            SetCellFocus(dg, nextRowIndex, columnIndex);
        }

        private void SetCellFocus(DataGrid dg, int rowIndex, int columnIndex)
        {
            if (rowIndex < 0 || rowIndex >= dg.Items.Count) return;

            var item = dg.Items[rowIndex];
            var column = dg.Columns[columnIndex];

            dg.CurrentCell = new DataGridCellInfo(item, column);

            dg.SelectedCells.Clear();
            dg.SelectedCells.Add(dg.CurrentCell);

            dg.ScrollIntoView(item);

            Dispatcher.BeginInvoke(new Action(() =>
            {
                DataGridRow rowContainer = (DataGridRow)dg.ItemContainerGenerator.ContainerFromIndex(rowIndex);
                if (rowContainer != null)
                {
                    var presenter = GetVisualChild<System.Windows.Controls.Primitives.DataGridCellsPresenter>(rowContainer);
                    if (presenter != null)
                    {
                        var cell = (DataGridCell)presenter.ItemContainerGenerator.ContainerFromIndex(columnIndex);
                        if (cell != null)
                        {
                            cell.Focus();
                            dg.BeginEdit();

                            var textBox = GetVisualChild<TextBox>(cell);
                            textBox?.SelectAll();
                        }
                    }
                }
            }), System.Windows.Threading.DispatcherPriority.Background);
        }
    }
}
