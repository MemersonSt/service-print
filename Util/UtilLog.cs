using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServicioWebSocketImpresion_NET4._8.Util
{
    public static class UtilLog
    {
        static readonly string routeLog = ConfigurationManager.AppSettings["RUTALOG"] + "logWsPrinter.txt";

        public static void AddLog(string message)
        {
            try
            {
                if (!File.Exists(routeLog)) {
                    using (StreamWriter sw = File.CreateText(routeLog)) {
                        sw.WriteLine($"Archivo de registro creado el {DateTime.Now}");
                    }
                }

                string logEntry = $"{DateTime.Now} - {message}{Environment.NewLine}";
                File.AppendAllText(routeLog, logEntry);
            }
            catch (Exception ex)
            {
                EventLog.WriteEntry("LogService", $"Error al escribir en el archivo de registro: {ex.Message}", EventLogEntryType.Error);
            }
        }

    }
}
