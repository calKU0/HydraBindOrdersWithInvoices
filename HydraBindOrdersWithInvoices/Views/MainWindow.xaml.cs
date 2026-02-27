using HydraBindOrdersWithInvoices.Infrastructure;
using HydraBindOrdersWithInvoices.Models;
using HydraBindOrdersWithInvoices.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HydraBindOrdersWithInvoices.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(int documentId, int documentType, string database)
        {
            InitializeComponent();
            var vm = new MainViewModel(documentId, documentType, database);
            vm.GetOwnerWindow = () => this;
            this.DataContext = vm;

            if (vm.CloseAction == null)
                vm.CloseAction = new Action(this.Close);

            this.Loaded += (s, e) =>
            {
                if (MainDataGrid.Items.Count > 0)
                {
                    MainDataGrid.SelectedIndex = 0;
                    MainDataGrid.SelectedItem = MainDataGrid.Items[0];

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        MainDataGrid.Focus();

                        DataGridRow row = (DataGridRow)MainDataGrid.ItemContainerGenerator.ContainerFromIndex(0);
                        if (row != null)
                        {
                            row.Focus();
                            MainDataGrid.CurrentCell = new DataGridCellInfo(MainDataGrid.Items[0], MainDataGrid.Columns[0]);
                        }
                    }), System.Windows.Threading.DispatcherPriority.Background);
                }
            };
        }

        private void MainDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var selectedItem = MainDataGrid.SelectedItem as DocumentItem;
                var vm = this.DataContext as MainViewModel;

                if (selectedItem != null && vm?.SelectCommand != null)
                {
                    e.Handled = true;

                    if (vm.SelectCommand.CanExecute(selectedItem))
                    {
                        vm.SelectCommand.Execute(selectedItem);
                    }
                }
            }
            else if (e.Key == Key.Tab)
            {
                int currentIndex = MainDataGrid.SelectedIndex;
                int nextIndex;

                if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
                {
                    nextIndex = currentIndex - 1;
                    if (nextIndex < 0) return; 
                }
                else
                {
                    nextIndex = currentIndex + 1;
                    if (nextIndex >= MainDataGrid.Items.Count) return;
                }

                e.Handled = true;
                MainDataGrid.SelectedIndex = nextIndex;
                MainDataGrid.ScrollIntoView(MainDataGrid.SelectedItem);

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    DataGridRow row = (DataGridRow)MainDataGrid.ItemContainerGenerator.ContainerFromIndex(nextIndex);
                    row?.Focus();
                }), System.Windows.Threading.DispatcherPriority.Background);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}
