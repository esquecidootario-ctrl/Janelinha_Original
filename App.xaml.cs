using System;
using System.IO;
using System.Windows;

namespace MeuDesktop
{
    public partial class App : Application
    {
        private static string PastaPrograma =>
            Path.GetDirectoryName(Environment.ProcessPath) ?? AppDomain.CurrentDomain.BaseDirectory;

        private static void Registrar(string texto)
        {
            try { File.AppendAllText(Path.Combine(PastaPrograma, "abriu.log"), texto + "\n"); } catch { }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            Registrar("inicio " + DateTime.Now);
            DispatcherUnhandledException += (s, args) =>
            {
                Registrar("erro: " + args.Exception);
                try { File.WriteAllText(Path.Combine(PastaPrograma, "erro.log"), args.Exception.ToString()); } catch { }
                MessageBox.Show("Algo deu errado ao abrir a Janelinha:\n\n" + args.Exception.Message + "\n\nDetalhes salvos em erro.log ao lado do programa.", "Janelinha");
                args.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                Registrar("erro fatal: " + args.ExceptionObject);
                try { File.WriteAllText(Path.Combine(PastaPrograma, "erro.log"), args.ExceptionObject.ToString()); } catch { }
            };
            base.OnStartup(e);
            Registrar("janela criada");
        }
    }
}
