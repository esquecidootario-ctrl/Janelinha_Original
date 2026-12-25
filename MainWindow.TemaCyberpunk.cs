using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MeuDesktop
{
    // Tema CYBERPUNK: tela de boot SYSTEM ONLINE da abertura.
    // Faz parte da mesma MainWindow (partial): o compilador junta os arquivos,
    // entao nada muda no comportamento - so a organizacao.
    public partial class MainWindow
    {
        private async Task AbrirJanelinhaCyberpunk()
        {
        MainBorder.Visibility = Visibility.Visible;
        ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1;
        BootOverlay.Visibility = Visibility.Visible; BootOverlay.Opacity = 1; MainBorder.Opacity = 0;
        MiranhaOverlay.Visibility = Visibility.Collapsed;
        TxtSystemOnline.Text = "// SYSTEM ONLINE //";
        TxtSystemOnline.Opacity = 1;
        BarraCyber.Value = 0; TxtCyberPct.Text = "0%";
        for (int i = 0; i <= 100; i += 2)
        {
            BarraCyber.Value = i; TxtCyberPct.Text = $"{i}%";
            if (i < 30) TxtSystemOnline.Opacity = 1;
            else if (i < 65) TxtSystemOnline.Opacity = 0.15;
            else TxtSystemOnline.Opacity = 1;
            await Task.Delay(22);
        }
        for (int b = 0; b < 2; b++)
        {
            TxtSystemOnline.Opacity = 0;
            await Task.Delay(170);
            TxtSystemOnline.Opacity = 1;
            await Task.Delay(170);
        }
        TxtSystemOnline.Opacity = 1;
        BootOverlay.Opacity = 0; BootOverlay.Visibility = Visibility.Collapsed; MainBorder.Opacity = 1;
        var sbCyberAbrir = (Storyboard)this.FindResource("AnimAbrir"); sbCyberAbrir.Begin(this, true);
        }

        private void AplicarVisualCyberpunk()
        {
        MainBorder.Visibility = Visibility.Visible;
        MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E6121212")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFCEE0A")); MainBorder.BorderThickness = new Thickness(2);
        Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1A1A1A"));
        BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
        }
    }
}