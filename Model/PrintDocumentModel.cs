using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WebSocketC_.Models
{
    public class PrintDocumentModel
    {
        public string NamePrinter { get; set; }
        public string DocumentFormat { get; set; }
        public List<byte[]> Documents { get; set; }
        public List<string> DocumentsHex { get; set; }

        public PrintDocumentModel()
        {
            NamePrinter = string.Empty;
            DocumentFormat = "AUTO";
            Documents = new List<byte[]>();
            DocumentsHex = new List<string>();
        }
    }
}
