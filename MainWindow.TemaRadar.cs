using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MeuDesktop
{
    // Tema RADAR: cursor, estados ligado/desligado e animação de abertura.
    // Faz parte da mesma MainWindow (partial): o compilador junta os arquivos,
    // então nada muda no comportamento - só a organização.
    public partial class MainWindow
    {
        private bool _apertandoRadar = false;
        private bool _fechandoRadar = false;

        private void MainWindow_MouseMove(object sender, MouseEventArgs e)
        {
            if (_temaAtual != "RADAR") return;
            var p = e.GetPosition(this);
            Canvas.SetLeft(RadarCursorTri, p.X - 9);
            Canvas.SetTop(RadarCursorTri, p.Y - 4);
            if (RadarCursorLayer.Visibility != Visibility.Visible) RadarCursorLayer.Visibility = Visibility.Visible;
        }

        private void RadarDesligado()
        {
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF0A2A1A"));
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE8E8E8"));
            MainBorder.BorderThickness = new Thickness(14);
            MainBorder.CornerRadius = new CornerRadius(48);
            MainBorder.Opacity = 1;
            RadarLayer.Visibility = Visibility.Visible;
            RadarGridCanvas.Opacity = 0.35;
            RadarPulse1.Opacity = 0; RadarPulse2.Opacity = 0;
            ConteudoPrincipal.Opacity = 0;
            Sidebar.Opacity = 0;
        }

        private void RadarLigado()
        {
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E60A2A1E"));
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE8E8E8"));
            MainBorder.BorderThickness = new Thickness(14);
            MainBorder.CornerRadius = new CornerRadius(48);
            Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1400AA55"));
            Sidebar.CornerRadius = new CornerRadius(38, 0, 0, 38);
        }

        private async void AbrirJanelinhaRadar()
        {
            if (_temaAtual != "RADAR") { TocarAnimacaoDeAbertura(); return; }
            if (_apertandoRadar || _fechandoRadar) return;
            _apertandoRadar = true;
            this.Show();
            this.ShowInTaskbar = true;
            this.WindowState = WindowState.Normal;
            this.Activate();
            MainBorder.Visibility = Visibility.Visible;
            RadarTopButtonWrap.Visibility = Visibility.Visible;
            RadarCursorLayer.Visibility = Visibility.Collapsed;
            BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
            RadarDesligado();
            await Task.Delay(500);
            try { var botaoRadarAbrir = (Storyboard)this.FindResource("AnimRadarBotao"); botaoRadarAbrir.Begin(this, true); } catch { }
            await Task.Delay(480);
            RadarLigado();
            for (int f = 0; f <= 10; f++)
            {
                ConteudoPrincipal.Opacity = f / 10.0;
                Sidebar.Opacity = f / 10.0;
                await Task.Delay(25);
            }
            ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1;
            try { var pulseRadar1 = (Storyboard)this.FindResource("AnimRadarPulse"); pulseRadar1.Begin(this, true); } catch { }
            try { var pulseRadar2 = (Storyboard)this.FindResource("AnimRadarPulse2"); pulseRadar2.Begin(this, true); } catch { }
            _apertandoRadar = false;
        }

        private void AplicarVisualRadar()
        {
            RadarLayer.Visibility = Visibility.Visible;
            RadarTopButtonWrap.Visibility = Visibility.Visible;
            this.ForceCursor = true;
            this.Cursor = System.Windows.Input.Cursors.None;
            RadarDesligado();
        BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
        TxtTitulo.Foreground = Brushes.White;
        }
    }
}