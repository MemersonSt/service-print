using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using WebSocketC_.Class;
using WebSocketSharp.Server;
using System.Configuration;
using ServicioWebSocketImpresion_NET4._8.Util;

namespace ServicioWebSocketImpresion_NET4._8
{
    public partial class Service1 : ServiceBase
    {
        WebSocketServer wssv;

        string port = ConfigurationManager.AppSettings["PUERTO"];
        string route = ConfigurationManager.AppSettings["ROUTE"];

        public Service1()
        {
            InitializeComponent();
        }

        protected override void OnStart(string[] args)
        {
            UtilLog.AddLog("Inicio del Servicio");

            if (string.IsNullOrEmpty(port)) {
                port = "10000";
            }

            if (string.IsNullOrEmpty(route)) {
                route = "print";
            }

            UtilLog.AddLog($"URL: ws://localhost:{port}/{route}");

            wssv = new WebSocketServer($"ws://0.0.0.0:{port}");

            wssv.AddWebSocketService<ClsWebSocket>($"/{route}", () =>
                new ClsWebSocket
                {
                    _port = port,
                    _route = route,
                }
            );

            wssv.Start();
        }

        protected override void OnStop()
        {
            UtilLog.AddLog("Fin del Servicio");
            if (wssv != null)
            {
                wssv.Stop();
                wssv = null;
            }
        }
    }
}
