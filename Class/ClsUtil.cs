using ServicioWebSocketImpresion_NET4._8.Util;
using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Linq;
using WebSocketC_.Helper;
using WebSocketC_.Models;

namespace WebSocketC_.Class
{
    public class ClsUtil
    {
        public List<string> GetPrinters()
        {
            var list = new List<string>();
            foreach (string printer in PrinterSettings.InstalledPrinters)
            {
                list.Add(printer);
            }

            return list;
        }

        public (bool, string) PrintDocument(PrintDocumentModel printDocument)
        {
            try
            {
                string printerName = printDocument?.NamePrinter?.Trim();
                string documentFormat = NormalizeFormat(printDocument?.DocumentFormat);
                var files = BuildDocuments(printDocument);

                if (string.IsNullOrWhiteSpace(printerName))
                {
                    return (false, "Debe especificar el nombre de la impresora.");
                }

                if (files.Count == 0)
                {
                    return (false, "No se recibieron documentos para imprimir.");
                }

                if (!RawPrinterHelper.PrinterOnline(printerName))
                {
                    return (false, $"La impresora '{printerName}' está instalada pero sin conexión.");
                }

                var estado = RawPrinterHelper.StatePrinter(printerName);

                if (!estado.Item1)
                {
                    return (false, estado.Item2);
                }

                foreach (var fileBytes in files)
                {
                    bool useRaw = ShouldPrintRaw(documentFormat, fileBytes);
                    bool success = useRaw
                        ? RawPrinterHelper.SendBytesToPrinter(printerName, fileBytes)
                        : RawPrinterHelper.PrintPdfFromBytes(printerName, fileBytes);

                    if (!success)
                    {
                        string formatDescription = useRaw ? "ESC/POS" : "PDF";
                        return (false, $"Error al imprimir un documento {formatDescription} en la impresora {printerName}");
                    }
                }

                return (true, "Documento(s) impreso(s) correctamente");
            }
            catch (Exception ex)
            {
                UtilLog.AddLog($"Error(PrintDocument): {ex.Message}");
                return (false, $"Ocurrió un error al imprimir: {ex.Message}");
            }
        }

        private List<byte[]> BuildDocuments(PrintDocumentModel printDocument)
        {
            var documents = new List<byte[]>();

            if (printDocument?.Documents != null)
            {
                documents.AddRange(printDocument.Documents.Where(x => x != null && x.Length > 0));
            }

            if (printDocument?.DocumentsHex != null)
            {
                foreach (var hexDocument in printDocument.DocumentsHex)
                {
                    var bytes = HexToBytes(hexDocument);
                    if (bytes.Length > 0)
                    {
                        documents.Add(bytes);
                    }
                }
            }

            return documents;
        }

        private bool ShouldPrintRaw(string documentFormat, byte[] fileBytes)
        {
            if (documentFormat == "ESC_POS")
            {
                return true;
            }

            if (documentFormat == "PDF")
            {
                return false;
            }

            return !LooksLikePdf(fileBytes);
        }

        private bool LooksLikePdf(byte[] fileBytes)
        {
            if (fileBytes == null || fileBytes.Length < 4)
            {
                return false;
            }

            return fileBytes[0] == 0x25 &&
                   fileBytes[1] == 0x50 &&
                   fileBytes[2] == 0x44 &&
                   fileBytes[3] == 0x46;
        }

        private string NormalizeFormat(string documentFormat)
        {
            if (string.IsNullOrWhiteSpace(documentFormat))
            {
                return "AUTO";
            }

            string normalized = documentFormat.Trim().ToUpperInvariant();

            if (normalized == "RAW" || normalized == "ESCPOS" || normalized == "ESC_POS" || normalized == "ESC-POS")
            {
                return "ESC_POS";
            }

            if (normalized == "PDF")
            {
                return "PDF";
            }

            return "AUTO";
        }

        private byte[] HexToBytes(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return new byte[0];
            }

            string cleanedHex = hex.Replace(" ", string.Empty)
                                   .Replace("-", string.Empty)
                                   .Replace("\r", string.Empty)
                                   .Replace("\n", string.Empty)
                                   .Replace("0x", string.Empty)
                                   .Replace("0X", string.Empty);

            if (cleanedHex.Length % 2 != 0)
            {
                throw new ArgumentException("El documento HEX recibido no tiene una longitud válida.");
            }

            var bytes = new byte[cleanedHex.Length / 2];

            for (int i = 0; i < cleanedHex.Length; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(cleanedHex.Substring(i, 2), 16);
            }

            return bytes;
        }
    }
}
