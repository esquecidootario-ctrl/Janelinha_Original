using System.Windows;
using System.Windows.Media;

namespace MeuDesktop
{
    // Tema ORIGINAL_DEFAULT: visual padrao, sem animacao de loading propria.
    // Faz parte da mesma MainWindow (partial): o compilador junta os arquivos,
    // entao nada muda no comportamento - so a organizacao.
    public partial class MainWindow
    {
        private void AplicarVisualOriginal()
        {
        MainBorder.Visibility = Visibility.Visible;
        MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E6121212")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")); MainBorder.BorderThickness = new Thickness(1);
        Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1A1A1A"));
        BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
        }
    }
}
