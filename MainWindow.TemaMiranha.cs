using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MeuDesktop
{
    // Tema MIRANHA: palitinhos da barra e animacao de loading de abertura.
    // Faz parte da mesma MainWindow (partial): o compilador junta os arquivos,
    // entao nada muda no comportamento - so a organizacao.
    public partial class MainWindow
    {
        private bool _carregandoMiranha = false;
        private List<Border> _miranhaTicks = new();

        private void CriarPalitinhosMiranha()
        {
            if (_miranhaTicks.Count > 0) return;
            MiranhaTicksPanel.Children.Clear();
            for (int i = 0; i < 95; i++)
            {
                var palito = new Border { Width = 2, Height = 38, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00D4FF")), Opacity = 0.15, Margin = new Thickness(0, 0, 1, 0) };
                _miranhaTicks.Add(palito);
                MiranhaTicksPanel.Children.Add(palito);
            }
        }

        private async Task AbrirJanelinhaMiranha()
        {
            if (_carregandoMiranha) return;
            _carregandoMiranha = true;
            MainBorder.Visibility = Visibility.Visible;
            MainBorder.Opacity = 0;
            MiranhaOverlay.Visibility = Visibility.Visible; MiranhaOverlay.Opacity = 1;
            BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed;
            CriarPalitinhosMiranha();
            foreach (var t in _miranhaTicks) t.Opacity = 0.15;
            TxtMiranhaPct.Text = "0 %";
            BarraMiranhaBorder.Width = 0; BarraMiranhaBorder.Opacity = 0;
            TxtMiranhaLoading.Opacity = 0;
            MiranhaBarraWrap.Opacity = 1;
            var giroMiranha = (Storyboard)this.FindResource("AnimMiranhaGiro");
            var giroMiranha2 = (Storyboard)this.FindResource("AnimMiranhaGiro2");
            giroMiranha.Begin(this, true); giroMiranha2.Begin(this, true);
            await Task.Delay(180);
            for (int f = 0; f <= 20; f++)
            {
                double p = f / 20.0;
                double ease = 1 - Math.Pow(1 - p, 3);
                BarraMiranhaBorder.Width = 320 * ease;
                BarraMiranhaBorder.Opacity = ease;
                TxtMiranhaLoading.Opacity = ease;
                await Task.Delay(13);
            }
            BarraMiranhaBorder.Width = 320; BarraMiranhaBorder.Opacity = 1; TxtMiranhaLoading.Opacity = 1;
            for (int i = 0; i <= 100; i++)
            {
                TxtMiranhaPct.Text = $"{i} %";
                int acesos = (int)(i / 100.0 * _miranhaTicks.Count);
                for (int k = 0; k < _miranhaTicks.Count; k++)
                    _miranhaTicks[k].Opacity = k < acesos ? 1 : 0.15;
                await Task.Delay(11);
            }
            await Task.Delay(120);
            for (int f = 20; f >= 0; f--)
            {
                double p = f / 20.0;
                double ease = p * p * (3 - 2 * p);
                BarraMiranhaBorder.Width = 320 * ease;
                BarraMiranhaBorder.Opacity = ease;
                TxtMiranhaLoading.Opacity = ease;
                await Task.Delay(12);
            }
            BarraMiranhaBorder.Width = 0; BarraMiranhaBorder.Opacity = 0; TxtMiranhaLoading.Opacity = 0;
            await Task.Delay(140);
            giroMiranha.Stop(this); giroMiranha2.Stop(this);
            MiranhaOverlay.Opacity = 0; MiranhaOverlay.Visibility = Visibility.Collapsed; MainBorder.Opacity = 1;
            var sbMiranhaAbrir = (Storyboard)this.FindResource("AnimAbrir"); sbMiranhaAbrir.Begin(this, true);
            MiniMiranhaBall.Visibility = Visibility.Visible;
            try { var miniMiranha = (Storyboard)this.FindResource("AnimMiniMiranha"); miniMiranha.Begin(this, true); } catch { }
            _carregandoMiranha = false;
            return;
        }

        private void AplicarVisualMiranha()
        {
            MiniMiranhaBall.Visibility = Visibility.Visible;
            try { var miniTema = (Storyboard)this.FindResource("AnimMiniMiranha"); miniTema.Begin(this, true); } catch { }
        MainBorder.Visibility = Visibility.Visible;
        MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E60A0A1E")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00D4FF")); MainBorder.BorderThickness = new Thickness(1);
        Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF0A0A1E"));
        BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
        TxtTitulo.Foreground = Brushes.White;
        }
    }
}