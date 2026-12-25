using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MeuDesktop
{
    // Tema MANGA: loading de abertura, textos em japones e traducao da tela.
    // Faz parte da mesma MainWindow (partial): o compilador junta os arquivos,
    // entao nada muda no comportamento - so a organizacao.
    public partial class MainWindow
    {
        private bool _traduzindoManga = false;

        private async Task AbrirJanelinhaManga()
        {
            if (_traduzindoManga) return;
            _traduzindoManga = true;
            MainBorder.Visibility = Visibility.Visible;
            ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1;
            MainBorder.Opacity = 0;
            MangaOverlay.Visibility = Visibility.Visible; MangaOverlay.Opacity = 1; BootOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
            TxtMangaJap.Text = "開く..."; TxtMangaPt.Text = "TRADUZINDO..."; BarraManga.Value = 0;
            for (int i = 0; i <= 100; i += 4)
            {
                BarraManga.Value = i; TxtMangaPct.Text = $"{i}% - ページをめくる...";
                if (i == 25) { TxtMangaJap.Text = "ようこそ"; TxtMangaPt.Text = "BEM-VINDO..."; }
                if (i == 50) { TxtMangaJap.Text = "開く..."; TxtMangaPt.Text = "ABRINDO O CADERNO..."; }
                if (i == 75) { TxtMangaJap.Text = "アプリ"; TxtMangaPt.Text = "CARREGANDO APPS..."; }
                if (i == 96) { TxtMangaJap.Text = "完了"; TxtMangaPt.Text = "PRONTINHO!"; }
                await Task.Delay(28);
            }
            await Task.Delay(200);
            ColocarTelaAtualEmJapones();
            MangaOverlay.Opacity = 0; MangaOverlay.Visibility = Visibility.Collapsed; MainBorder.Opacity = 1;
            var sbMangaAbrir = (Storyboard)this.FindResource("AnimManga"); sbMangaAbrir.Begin(this, true);
            await Task.Delay(350);
            await TraduzirTelaAtual();
            _traduzindoManga = false;
            return;
        }

        private void ColocarTelaAtualEmJapones()
        {
            if (_telaAtual == "HOME") { TxtTitulo.Text = "ホーム"; TxtPerfilAtual.Text = "すべてのアプリ"; }
            else if (_telaAtual == "JOGOS") { TxtTitulo.Text = "ゲーム"; SubJogos.Content = "私のゲーム"; SubLojas.Content = "店"; SubFerramentas.Content = "遊ぶためのツール"; BtnAddJogos.Content = "+ 追加"; }
            else if (_telaAtual == "APPS") { TxtTitulo.Text = "アプリ"; SubDiario.Content = "毎日使う"; SubRaro.Content = "ほとんど使わない"; BtnAddApps.Content = "+ 追加"; }
            else if (_telaAtual == "PERFIS") { TxtTitulo.Text = "カスタマイズ"; TxtEstiloLabel.Text = "内蔵テーマ"; TxtMeusTemasLabel.Text = "マイテーマ"; TxtSemMeusTemas.Text = "まだテーマがありません。"; TxtMeusPerfisLabel.Text = "私のプロフィール"; BtnNovoPerfil.Content = "+ 新しいプロフィール"; TxtNomePerfilLabel.Text = "プロフィール名"; TxtWallpaperLabel.Text = "壁紙"; BtnEscolherWallpaper.Content = "壁紙を選ぶ..."; TxtAppsPerfilLabel.Text = "このプロフィールのアプリ"; BtnSalvarPerfil.Content = "保存"; BtnAplicarPerfil.Content = "適用"; BtnExcluirPerfil.Content = "削除"; foreach (var tema in Temas) if (tema.Botao != null) tema.Botao.Content = tema.NomeJapones; }
        }

        private async Task TraduzirTelaAtual()
        {
            if (_temaAtual != "MANGA") return;
            if (_telaAtual == "HOME")
            {
                TxtTitulo.Text = "ホーム"; await Task.Delay(280); TxtTitulo.Text = "HOME";
                TxtPerfilAtual.Text = "すべてのアプリ"; await Task.Delay(240); TxtPerfilAtual.Text = _perfilAtivo != null ? $"Perfil: {_perfilAtivo.Nome}" : $"Todos os apps • {_todosApps.Count} apps";
            }
            else if (_telaAtual == "JOGOS")
            {
                TxtTitulo.Text = "ゲーム"; await Task.Delay(280); TxtTitulo.Text = "JOGOS";
                SubJogos.Content = "私のゲーム"; await Task.Delay(220); SubJogos.Content = "MEUS JOGOS";
                SubLojas.Content = "店"; await Task.Delay(220); SubLojas.Content = "LOJAS";
                SubFerramentas.Content = "遊ぶためのツール"; await Task.Delay(220); SubFerramentas.Content = "FERRAMENTAS P/ JOGAR";
                BtnAddJogos.Content = "+ 追加"; await Task.Delay(200); BtnAddJogos.Content = "+ ADICIONAR";
            }
            else if (_telaAtual == "APPS")
            {
                TxtTitulo.Text = "アプリ"; await Task.Delay(280); TxtTitulo.Text = "OUTROS APPS";
                SubDiario.Content = "毎日使う"; await Task.Delay(220); SubDiario.Content = "USO DIÁRIO";
                SubRaro.Content = "ほとんど使わない"; await Task.Delay(220); SubRaro.Content = "QUASE NÃO USO";
                BtnAddApps.Content = "+ 追加"; await Task.Delay(200); BtnAddApps.Content = "+ ADICIONAR";
            }
            else if (_telaAtual == "PERFIS")
            {
                TxtTitulo.Text = "カスタマイズ"; await Task.Delay(280); TxtTitulo.Text = "PERSONALIZAÇÃO";
                TxtEstiloLabel.Text = "内蔵テーマ"; await Task.Delay(200); TxtEstiloLabel.Text = "TEMAS EMBUTIDOS";
                TxtMeusTemasLabel.Text = "マイテーマ"; await Task.Delay(200); TxtMeusTemasLabel.Text = "MEUS TEMAS";
                TxtMeusPerfisLabel.Text = "私のプロフィール"; await Task.Delay(200); TxtMeusPerfisLabel.Text = "MEUS PERFIS";
                BtnNovoPerfil.Content = "+ 新しいプロフィール"; await Task.Delay(200); BtnNovoPerfil.Content = "+ NOVO PERFIL";
                TxtNomePerfilLabel.Text = "プロフィール名"; await Task.Delay(180); TxtNomePerfilLabel.Text = "NOME DO PERFIL";
                TxtWallpaperLabel.Text = "壁紙"; await Task.Delay(180); TxtWallpaperLabel.Text = "WALLPAPER";
                BtnEscolherWallpaper.Content = "壁紙を選ぶ..."; await Task.Delay(180); BtnEscolherWallpaper.Content = "ESCOLHER WALLPAPER...";
                TxtAppsPerfilLabel.Text = "このプロフィールのアプリ"; await Task.Delay(180); TxtAppsPerfilLabel.Text = "APPS DESTE PERFIL";
                BtnSalvarPerfil.Content = "保存"; await Task.Delay(160); BtnSalvarPerfil.Content = "SALVAR";
                BtnAplicarPerfil.Content = "適用"; await Task.Delay(160); BtnAplicarPerfil.Content = "APLICAR";
                BtnExcluirPerfil.Content = "削除"; await Task.Delay(160); BtnExcluirPerfil.Content = "EXCLUIR";
                RestaurarPortuguesTemas();
            }
        }

        private void AplicarVisualManga()
        {
            RestaurarPortuguesTemas();
            AplicarCoresTexto(true);
        MainBorder.Visibility = Visibility.Visible;
        MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF5F5F0")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF000000")); MainBorder.BorderThickness = new Thickness(4);
        Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF111111"));
        BootOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
        BtnAddJogos.Background = Brushes.Black; BtnAddJogos.Foreground = Brushes.White; BtnAddApps.Background = Brushes.Black; BtnAddApps.Foreground = Brushes.White;
        BtnNovoPerfil.Background = Brushes.Black; BtnNovoPerfil.Foreground = Brushes.White; BtnSalvarPerfil.Background = Brushes.Black; BtnSalvarPerfil.Foreground = Brushes.White;
        TxtBuscaJogos.Background = Brushes.White; TxtBuscaJogos.Foreground = Brushes.Black; TxtBuscaApps.Background = Brushes.White; TxtBuscaApps.Foreground = Brushes.Black; TxtNomePerfil.Background = Brushes.White; TxtNomePerfil.Foreground = Brushes.Black;
        }
    }
}