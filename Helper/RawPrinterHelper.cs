using ServicioWebSocketImpresion_NET4._8.Util;
using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;

namespace WebSocketC_.Helper
{
    public class RawPrinterHelper
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public class DOCINFOA
        {
            [MarshalAs(UnmanagedType.LPStr)] public string pDocName;
            [MarshalAs(UnmanagedType.LPStr)] public string pOutputFile;
            [MarshalAs(UnmanagedType.LPStr)] public string pDataType;
        }

        [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA",
            SetLastError = true, CharSet = CharSet.Ansi,
            ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

        [DllImport("winspool.Drv", EntryPoint = "ClosePrinter",
            SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA",
            SetLastError = true, CharSet = CharSet.Ansi,
            ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In] DOCINFOA di);

        [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter",
            SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter",
            SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter",
            SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "WritePrinter",
            SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        public static bool SendBytesToPrinter(string printerName, byte[] bytes, string documentName = "ESC/POS")
        {
            if (bytes == null || bytes.Length == 0)
            {
                return false;
            }

            IntPtr hPrinter = IntPtr.Zero;
            IntPtr pUnmanagedBytes = IntPtr.Zero;
            bool docStarted = false;
            bool pageStarted = false;

            try
            {
                var di = new DOCINFOA
                {
                    pDocName = documentName,
                    pOutputFile = null,
                    pDataType = "RAW"
                };

                if (!OpenPrinter(printerName, out hPrinter, IntPtr.Zero))
                {
                    return false;
                }

                if (!StartDocPrinter(hPrinter, 1, di))
                {
                    return false;
                }

                docStarted = true;

                if (!StartPagePrinter(hPrinter))
                {
                    return false;
                }

                pageStarted = true;
                pUnmanagedBytes = Marshal.AllocCoTaskMem(bytes.Length);
                Marshal.Copy(bytes, 0, pUnmanagedBytes, bytes.Length);

                int bytesWritten;
                return WritePrinter(hPrinter, pUnmanagedBytes, bytes.Length, out bytesWritten) && bytesWritten == bytes.Length;
            }
            catch (Exception ex)
            {
                UtilLog.AddLog($"Error(SendBytesToPrinter): {ex.Message}");
                return false;
            }
            finally
            {
                if (pUnmanagedBytes != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(pUnmanagedBytes);
                }

                if (pageStarted)
                {
                    EndPagePrinter(hPrinter);
                }

                if (docStarted)
                {
                    EndDocPrinter(hPrinter);
                }

                if (hPrinter != IntPtr.Zero)
                {
                    ClosePrinter(hPrinter);
                }
            }
        }

        public static bool PrintPdfFromBytes(string printerName, byte[] pdfBytes)
        {
            try
            {
                using (var stream = new MemoryStream(pdfBytes))
                using (var pdfDocument = PdfiumViewer.PdfDocument.Load(stream))
                {
                    using (var printDoc = pdfDocument.CreatePrintDocument())
                    {
                        printDoc.PrinterSettings.PrinterName = printerName;

                        if (!printDoc.PrinterSettings.IsValid)
                            return false;

                        printDoc.Print();
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error al imprimir PDF: " + ex.Message);
                return false;
            }
        }

        public static bool PrinterOnline(string printerName)
        {
            string safePrinterName = EscapePrinterName(printerName);
            string query = $"SELECT * FROM Win32_Printer WHERE Name = '{safePrinterName}'";
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(query))
            {
                foreach (ManagementObject printer in searcher.Get())
                {
                    bool workOffline = (bool)printer["WorkOffline"];
                    return !workOffline;
                }
            }
            return false;
        }

        public static Tuple<bool, string> StatePrinter(string printerName)
        {
            try
            {
                string safePrinterName = EscapePrinterName(printerName);
                string query = $"SELECT * FROM Win32_Printer WHERE Name = '{safePrinterName}'";
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(query))
                {
                    foreach (ManagementObject printer in searcher.Get())
                    {
                        bool offline = printer["WorkOffline"] != null && (bool)printer["WorkOffline"];
                        int printerStatus = printer["PrinterStatus"] != null ? Convert.ToInt32(printer["PrinterStatus"]) : 0;
                        int extStatus = printer["ExtendedPrinterStatus"] != null ? Convert.ToInt32(printer["ExtendedPrinterStatus"]) : 0;
                        string statusText = printer["Status"]?.ToString() ?? "Desconocido";

                        if (offline)
                            return Tuple.Create(false, $"La impresora '{printerName}' está desconectada.");

                        // Falta de papel -> PrinterStatus = 11 o ExtendedPrinterStatus = 11
                        if (printerStatus == 11 || extStatus == 11)
                            return Tuple.Create(false, $"La impresora '{printerName}' no tiene papel.");

                        // Error detectado
                        if (printerStatus == 4 || printerStatus == 7 || extStatus == 9) // Ej: Printing=4, Offline=7, PaperJam=9
                            return Tuple.Create(false, $"La impresora '{printerName}' tiene un error o no está lista. Estado: {printerStatus}/{extStatus}");

                        // Si no está en Idle
                        if (printerStatus != 3)
                            return Tuple.Create(false, $"La impresora '{printerName}' no está lista. Estado: {printerStatus} ({statusText})");
                    }
                }

                return Tuple.Create(true, $"La impresora '{printerName}' está lista.");
            }
            catch (Exception ex)
            {
                return Tuple.Create(false, $"No se pudo obtener el estado de la impresora: {ex.Message}");
            }
        }

        private static string EscapePrinterName(string printerName)
        {
            return (printerName ?? string.Empty).Replace("\\", "\\\\").Replace("'", "''");
        }
    }
}
