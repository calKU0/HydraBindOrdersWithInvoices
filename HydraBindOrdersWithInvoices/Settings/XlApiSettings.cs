using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HydraBindOrdersWithInvoices.Settings
{
    public class XlApiSettings
    {
        public int ApiVersion { get; set; }
        public string ProgramName { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string Database { get; set; }
    }
}
