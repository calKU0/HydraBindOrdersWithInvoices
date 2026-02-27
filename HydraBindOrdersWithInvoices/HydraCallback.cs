using Hydra;
using HydraBindOrdersWithInvoices.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

[assembly: CallbackAssemblyDescription("BindOrdersWithInvoice",
"Spinacz zamówień z fakturą",
"Krzysztof Kurowski",
"1.0",
"8.0",
"27-02-2026")]

namespace HydraBindOrdersWithInvoices
{
    [SubscribeProcedure((Procedures)Procedures.ListaDokumentow, "callback na liście dokumentów handlowych")]
    public class DocumentListCallback : Callback
    {
        private ClaWindow Parent;
        private ClaWindow Button;
        private ClaWindow ButtonParent;
        private ClaWindow selection;

        private int selectedDocumentType;
        private int selectedDocumentId;

        public override void Init()
        {
            AddSubscription(true, 0, Events.OpenWindow, new TakeEventDelegate(OnOpenWindow));
            AddSubscription(false, 0, Events.ResizeWindow, new TakeEventDelegate(ChangeWindow));
        }

        public bool OnOpenWindow(Procedures ProcId, int ControlId, Events Event)
        {
            Parent = GetWindow();

            ButtonParent = Parent.AllChildren["?PopupButtonOCR"];
            Button = Parent.Children["?TabHan"].Children.Add(ControlTypes.button);
            Button.Visible = true;
            Button.Enabled = false;

            Button.TextRaw = "Spinaj z zamówieniem";

            Button.Bounds = new System.Drawing.Rectangle(Convert.ToInt32(ButtonParent.XposRaw) - 100, Convert.ToInt32(ButtonParent.YposRaw), 50, 20);

            selection = Parent.AllChildren["?Handlowe"];
            selection.OnAfterNewSelection += new TakeEventDelegate(List_OnAfterSelected);

            AddSubscription(false, Button.Id, Events.Accepted, new TakeEventDelegate(NewButton_OnAfterMouseDown));

            return true;
        }

        public bool ChangeWindow(Procedures ProcId, int ControlId, Events Event)
        {
            Button.Bounds = new System.Drawing.Rectangle(Convert.ToInt32(ButtonParent.XposRaw) - 100, Convert.ToInt32(ButtonParent.YposRaw), 50, 20);
            return true;
        }

        public bool List_OnAfterSelected(Procedures ProcedureId, int ControlId, Events Event)
        {
            try
            {
                selectedDocumentType = TraNag.TrN_GIDTyp;
                selectedDocumentId = (int)TraNag.TrN_GIDNumer;

                if (selectedDocumentType == 0 || selectedDocumentId == 0 || TraNag.TrN_Stan > 2)
                    Button.Enabled = false;
                else
                    Button.Enabled = true;
            }
            catch (Exception ex)
            {
            }
            finally
            {
            }
            return true;
        }

        public bool NewButton_OnAfterMouseDown(Procedures ProcedureId, int ControlId, Events Event)
        {
            try
            {
                Runtime.WindowController.LockThread();
                var form = new MainWindow(selectedDocumentId, selectedDocumentType, Runtime.ActiveRuntime.Repository.Connection.Database);
                form.Topmost = true;
                bool? result = form.ShowDialog();
            }
            catch (Exception ex)
            {
                Runtime.WindowController.UnlockThread();
                MessageBox.Show($"Błąd, poinformuj administratora{Environment.NewLine}{ex}", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                Runtime.WindowController.LockThread();
            }
            finally
            {
                Runtime.WindowController.UnlockThread();
            }
            return true;
        }

        public override void Cleanup()
        {
        }
    }
}
