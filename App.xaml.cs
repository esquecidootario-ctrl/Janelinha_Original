using System;
using System.IO;
using System.Windows;

namespace MeuDesktop
{
    public partial class App : Application
    {
        private static string PastaPrograma =>
            Path.GetDirectoryName(Environment.ProcessPath) ?? AppDomain.CurrentDomain.BaseDirectory;

        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += (s, args) =>
            {
                try { File.WriteAllText(Path.Combine(PastaPrograma, "erro.log"), args.Exception.ToString()); } catch { }
                MessageBox.Show("Algo deu errado, mas o programa continua aberto:\n\n" + args.Exception.Message + "\n\nDetalhes salvos em erro.log ao lado do programa.", "Janelinha");
                args.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                try { File.WriteAllText(Path.Combine(PastaPrograma, "erro.log"), args.ExceptionObject.ToString()); } catch { }
            };
            base.OnStartup(e);
        }
    }
}
