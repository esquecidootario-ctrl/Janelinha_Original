using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace MeuDesktop
{
    public class Jogo
    {
        public string Nome { get; set; } = "";
        public string Caminho { get; set; } = "";
        public string Categoria { get; set; } = "";
        [JsonIgnore] public ImageSource Icone { get; set; }
    }
    public class AppSelecao { public string Nome { get; set; } = ""; public bool Selecionado { get; set; } }
    public class Perfil { public string Nome { get; set; } = "Novo Perfil"; public string Wallpaper { get; set; } = ""; public List<string> Apps { get; set; } = new(); }

    public partial class MainWindow : Window
    {
        private static Mutex _mutex;
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("shell32.dll", CharSet = CharSet.Auto)] private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbSizeFileInfo, uint uFlags);
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct SHFILEINFO { public IntPtr hIcon; public int iIcon; public uint dwAttributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName; }
        private const uint SHGFI_ICON = 0x100; private const uint SHGFI_LARGEICON = 0x0;
        private const int HOTKEY_ABRIR = 1; private const int HOTKEY_FECHAR = 2; private const int HOTKEY_MINIMIZAR = 3; private const uint MOD_ALT = 0x0001; private const uint VK_A = 0x41; private const uint VK_F = 0x46; private const uint VK_M = 0x4D; private const int WM_HOTKEY = 0x0312;
        private const int SPI_SETDESKWALLPAPER = 20; private const int SPIF_UPDATEINIFILE = 0x01; private const int SPIF_SENDCHANGE = 0x02;
        private HwndSource _source;
        private Forms.NotifyIcon _tray;
        private bool _saindoDeVerdade = false;
        private List<Jogo> _todosApps = new();
        private List<Perfil> _perfis = new();
        private Perfil _perfilEditando = null;
        private string _wallpaperTemp = "";
        private Perfil _perfilAtivo = null;
        private string _subJogosAtual = "Jogo";
        private string _subAppsAtual = "Diario";
        private string _temaAtual = "CYBERPUNK";
        private bool _traduzindoManga = false;
        private string _telaAtual = "HOME";
        private bool _carregandoMiranha = false;
        private bool _apertandoRadar = false;
        private bool _fechandoRadar = false;
        private List<Border> _miranhaTicks = new();
        private uint _vkAbrir = VK_A; private uint _vkFechar = VK_F; private uint _vkMinimizar = VK_M;
        private uint _pendAbrir = VK_A; private uint _pendFechar = VK_F; private uint _pendMinimizar = VK_M;
        private Forms.ToolStripMenuItem _menuAbrir; private Forms.ToolStripMenuItem _menuMinimizar;

        public MainWindow()
        {
            bool criadoNovo; _mutex = new Mutex(true, "MeuDesktopUnico", out criadoNovo);
            if (!criadoNovo) { Application.Current.Shutdown(); return; }
            InitializeComponent();
            CarregarAtalhos();
            CriarBandeja();
            CarregarApps(); CarregarPerfis();
            this.Visibility = Visibility.Visible;
            this.ShowInTaskbar = true;
            this.WindowState = WindowState.Normal;
            this.MouseLeftButtonDown += (s, e) => { try { this.DragMove(); } catch { } };
            this.MouseMove += MainWindow_MouseMove;
            this.MouseLeave += (s, e) => { RadarCursorLayer.Visibility = Visibility.Collapsed; };
            this.PreviewMouseMove += (s, e) => { if (_temaAtual == "RADAR") { var pp = e.GetPosition(this); Canvas.SetLeft(RadarCursorTri, pp.X - 9); Canvas.SetTop(RadarCursorTri, pp.Y - 4); RadarCursorLayer.Visibility = Visibility.Visible; } };
            _telaAtual = "HOME"; MostrarTela("HOME");
            AtualizarJogos(); AtualizarApps();
            string temaSalvo = "CYBERPUNK";
            try
            {
                string caminhoTema = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tema.txt");
                if (File.Exists(caminhoTema))
                {
                    string lido = File.ReadAllText(caminhoTema).Trim().ToUpper();
                    if (lido == "ORIGINAL" || lido == "CYBERPUNK" || lido == "MANGA" || lido == "PIXEL" || lido == "MIRANHA" || lido == "RADAR") temaSalvo = lido;
                }
            } catch { }
            AplicarTema(temaSalvo);
            GarantirInicializacao();
        }

        private string ResolverWallpaper(string caminho)
        {
            if (string.IsNullOrWhiteSpace(caminho)) return "";
            try
            {
                if (File.Exists(caminho)) return Path.GetFullPath(caminho);
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string tentativa1 = Path.Combine(baseDir, caminho);
                if (File.Exists(tentativa1)) return tentativa1;
                string tentativa2 = Path.Combine(baseDir, "assets", "wallpapers", Path.GetFileName(caminho));
                if (File.Exists(tentativa2)) return tentativa2;
                string tentativa3 = Path.Combine(baseDir, "assets", "wallpapers", caminho);
                if (File.Exists(tentativa3)) return tentativa3;
            } catch { }
            return caminho;
        }

        private void MainWindow_MouseMove(object sender, MouseEventArgs e)
        {
            if (_temaAtual != "RADAR") return;
            var p = e.GetPosition(this);
            Canvas.SetLeft(RadarCursorTri, p.X - 9);
            Canvas.SetTop(RadarCursorTri, p.Y - 4);
            if (RadarCursorLayer.Visibility != Visibility.Visible) RadarCursorLayer.Visibility = Visibility.Visible;
        }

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

        private async void FecharJanelinha()
        {
            if (_temaAtual == "RADAR")
            {
                if (_fechandoRadar || _apertandoRadar) return;
                _fechandoRadar = true;
                try { var botaoRadarFechar = (Storyboard)this.FindResource("AnimRadarBotao"); botaoRadarFechar.Begin(this, true); } catch { }
                await Task.Delay(480);
                for (int f = 10; f >= 0; f--)
                {
                    ConteudoPrincipal.Opacity = f / 10.0;
                    await Task.Delay(15);
                }
                RadarDesligado();
                await Task.Delay(400);
                RadarCursorLayer.Visibility = Visibility.Collapsed;
                _fechandoRadar = false;
                EsconderParaBandeja();
                return;
            }
            EsconderParaBandeja();
        }

        private void AbrirJanelinha()
        {
            if (this.Visibility == Visibility.Visible && this.WindowState == WindowState.Normal && this.IsActive) return;
            this.Show();
            this.ShowInTaskbar = true;
            this.WindowState = WindowState.Normal;
            this.Activate();
            this.Focus();
            if (_temaAtual == "RADAR") AbrirJanelinhaRadar();
            else TocarAnimacaoCyberpunk();
        }

        private void EsconderParaBandeja()
        {
            this.Hide();
            this.ShowInTaskbar = false;
        }

        private void MinimizarJanelinha()
        {
            this.ShowInTaskbar = true;
            this.WindowState = WindowState.Minimized;
        }

        private async void AbrirJanelinhaRadar()
        {
            if (_temaAtual != "RADAR") { TocarAnimacaoCyberpunk(); return; }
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

        private async void TocarAnimacaoCyberpunk()
        {
            try
            {
                if (_temaAtual == "RADAR") { AbrirJanelinhaRadar(); return; }
                if (_temaAtual == "MIRANHA")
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
                if (_temaAtual != "CYBERPUNK" && _temaAtual != "MANGA")
                {
                    MainBorder.Visibility = Visibility.Visible;
                    ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1;
                    BootOverlay.Visibility = Visibility.Collapsed;
                    MangaOverlay.Visibility = Visibility.Collapsed;
                    MiranhaOverlay.Visibility = Visibility.Collapsed;
                    MainBorder.Opacity = 1;
                    try { var sbSimplesAbrir = (Storyboard)this.FindResource("AnimAbrir"); sbSimplesAbrir.Begin(this, true); } catch { }
                    return;
                }
                if (_temaAtual == "MANGA")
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
            } catch { _traduzindoManga = false; _carregandoMiranha = false; _apertandoRadar = false; _fechandoRadar = false; BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed; MainBorder.Visibility = Visibility.Visible; MainBorder.Opacity = 1; ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1; }
        }

        private void ColocarTelaAtualEmJapones()
        {
            if (_telaAtual == "HOME") { TxtTitulo.Text = "ホーム"; TxtPerfilAtual.Text = "すべてのアプリ"; }
            else if (_telaAtual == "JOGOS") { TxtTitulo.Text = "ゲーム"; SubJogos.Content = "私のゲーム"; SubLojas.Content = "店"; SubFerramentas.Content = "遊ぶためのツール"; BtnAddJogos.Content = "+ 追加"; }
            else if (_telaAtual == "APPS") { TxtTitulo.Text = "アプリ"; SubDiario.Content = "毎日使う"; SubRaro.Content = "ほとんど使わない"; BtnAddApps.Content = "+ 追加"; }
            else if (_telaAtual == "PERFIS") { TxtTitulo.Text = "プロフィール"; TxtEstiloLabel.Text = "ウィンドウのスタイル"; TxtMeusPerfisLabel.Text = "私のプロフィール"; BtnNovoPerfil.Content = "+ 新しいプロフィール"; TxtNomePerfilLabel.Text = "プロフィール名"; TxtWallpaperLabel.Text = "壁紙"; BtnEscolherWallpaper.Content = "壁紙を選ぶ..."; TxtAppsPerfilLabel.Text = "このプロフィールのアプリ"; BtnSalvarPerfil.Content = "保存"; BtnAplicarPerfil.Content = "適用"; BtnExcluirPerfil.Content = "削除"; BtnTemaOriginal.Content = "1. オリジナル 🔒"; BtnTemaCyberpunk.Content = "2. サイバーパンク 🔒"; BtnTemaManga.Content = "3. マンガ 🔒"; BtnTemaPixel.Content = "4. ピクセル 🔒"; BtnTemaMiranha.Content = "5. スパイダーマン 🔒"; BtnTemaRadar.Content = "6. レーダー 🔒"; }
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
                TxtTitulo.Text = "プロフィール"; await Task.Delay(280); TxtTitulo.Text = "PERFIS DE WALLPAPER";
                TxtEstiloLabel.Text = "ウィンドウのスタイル"; await Task.Delay(200); TxtEstiloLabel.Text = "ESTILO DA JANELINHA";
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

        private void RestaurarPortuguesTotal()
        {
            TxtTitulo.Text = _telaAtual == "JOGOS" ? "JOGOS" : _telaAtual == "APPS" ? "OUTROS APPS" : _telaAtual == "PERFIS" ? "PERFIS DE WALLPAPER" : _telaAtual == "CONFIG" ? "CONFIGURAÇÕES" : "HOME";
            TxtPerfilAtual.Text = _perfilAtivo != null ? $"Perfil: {_perfilAtivo.Nome} • {_perfilAtivo.Apps.Count} apps" : $"Todos os apps • {_todosApps.Count} apps";
            SubJogos.Content = "MEUS JOGOS"; SubLojas.Content = "LOJAS"; SubFerramentas.Content = "FERRAMENTAS P/ JOGAR"; BtnAddJogos.Content = "+ ADICIONAR";
            SubDiario.Content = "USO DIÁRIO"; SubRaro.Content = "QUASE NÃO USO"; BtnAddApps.Content = "+ ADICIONAR";
            TxtEstiloLabel.Text = "ESTILO DA JANELINHA"; TxtMeusPerfisLabel.Text = "MEUS PERFIS"; BtnNovoPerfil.Content = "+ NOVO PERFIL";
            TxtNomePerfilLabel.Text = "NOME DO PERFIL"; TxtWallpaperLabel.Text = "WALLPAPER"; BtnEscolherWallpaper.Content = "ESCOLHER WALLPAPER...";
            TxtAppsPerfilLabel.Text = "APPS DESTE PERFIL"; BtnSalvarPerfil.Content = "SALVAR"; BtnAplicarPerfil.Content = "APLICAR"; BtnExcluirPerfil.Content = "EXCLUIR";
            RestaurarPortuguesTemas();
        }

        private void RestaurarPortuguesTemas()
        {
            BtnTemaOriginal.Content = "1. ORIGINAL 🔒"; BtnTemaCyberpunk.Content = "2. CYBERPUNK 🔒"; BtnTemaManga.Content = "3. MANGÁ 🔒"; BtnTemaPixel.Content = "4. PIXELADO 🔒"; BtnTemaMiranha.Content = "5. MIRANHA 🔒"; BtnTemaRadar.Content = "6. RADAR 🔒";
        }

        private void AplicarCoresTexto(bool manga)
        {
            var corTitulo = manga ? Brushes.Black : Brushes.White;
            var corSub = manga ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF333333")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF888888"));
            var corLabel = manga ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF888888"));
            TxtTitulo.Foreground = corTitulo; TxtPerfilAtual.Foreground = corSub;
            TxtEstiloLabel.Foreground = corLabel; TxtMeusPerfisLabel.Foreground = corLabel; TxtNomePerfilLabel.Foreground = corLabel; TxtWallpaperLabel.Foreground = corLabel; TxtAppsPerfilLabel.Foreground = corLabel;
            BtnFechar.Background = manga ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); BtnFechar.Foreground = Brushes.White;
        }

        protected override void OnContentRendered(EventArgs e) { base.OnContentRendered(e); TocarAnimacaoCyberpunk(); }

        private void AplicarTema(string tema)
        {
            _temaAtual = tema;
            if (tema != "MANGA") RestaurarPortuguesTotal();
            else RestaurarPortuguesTemas();
            AplicarCoresTexto(tema == "MANGA");
            MiniMiranhaBall.Visibility = tema == "MIRANHA" ? Visibility.Visible : Visibility.Collapsed;
            RadarLayer.Visibility = tema == "RADAR" ? Visibility.Visible : Visibility.Collapsed;
            RadarTopButtonWrap.Visibility = tema == "RADAR" ? Visibility.Visible : Visibility.Collapsed;
            RadarCursorLayer.Visibility = Visibility.Collapsed;
            this.ForceCursor = tema == "RADAR";
            this.Cursor = tema == "RADAR" ? Cursors.None : Cursors.Arrow;
            if (tema != "RADAR") { ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1; }
            if (tema == "MIRANHA") { try { var miniTema = (Storyboard)this.FindResource("AnimMiniMiranha"); miniTema.Begin(this, true); } catch { } }
            if (tema == "RADAR") { RadarDesligado(); RadarTopButtonWrap.Visibility = Visibility.Visible; }
            if (tema == "ORIGINAL")
            {
                MainBorder.Visibility = Visibility.Visible;
                MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E6121212")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")); MainBorder.BorderThickness = new Thickness(1);
                Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1A1A1A"));
                BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
            }
            else if (tema == "CYBERPUNK")
            {
                MainBorder.Visibility = Visibility.Visible;
                MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E6121212")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFCEE0A")); MainBorder.BorderThickness = new Thickness(2);
                Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1A1A1A"));
                BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
            }
            else if (tema == "MANGA")
            {
                MainBorder.Visibility = Visibility.Visible;
                MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF5F5F0")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF000000")); MainBorder.BorderThickness = new Thickness(4);
                Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF111111"));
                BootOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
                BtnAddJogos.Background = Brushes.Black; BtnAddJogos.Foreground = Brushes.White; BtnAddApps.Background = Brushes.Black; BtnAddApps.Foreground = Brushes.White;
                BtnNovoPerfil.Background = Brushes.Black; BtnNovoPerfil.Foreground = Brushes.White; BtnSalvarPerfil.Background = Brushes.Black; BtnSalvarPerfil.Foreground = Brushes.White;
                TxtBuscaJogos.Background = Brushes.White; TxtBuscaJogos.Foreground = Brushes.Black; TxtBuscaApps.Background = Brushes.White; TxtBuscaApps.Foreground = Brushes.Black; TxtNomePerfil.Background = Brushes.White; TxtNomePerfil.Foreground = Brushes.Black;
            }
            else if (tema == "PIXEL")
            {
                MainBorder.Visibility = Visibility.Visible;
                MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E6002E2E")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00FF00")); MainBorder.BorderThickness = new Thickness(2);
                Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF001A00"));
                BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
            }
            else if (tema == "MIRANHA")
            {
                MainBorder.Visibility = Visibility.Visible;
                MainBorder.CornerRadius = new CornerRadius(12); MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E60A0A1E")); MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00D4FF")); MainBorder.BorderThickness = new Thickness(1);
                Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12); Sidebar.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF0A0A1E"));
                BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
                TxtTitulo.Foreground = Brushes.White;
            }
            else if (tema == "RADAR")
            {
                BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
                TxtTitulo.Foreground = Brushes.White;
            }
            AtualizarJogos(); AtualizarApps();
            try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tema.txt"), tema); } catch { }
        }

        private void BtnTemaOriginal_Click(object sender, RoutedEventArgs e) => AplicarTema("ORIGINAL");
        private void BtnTemaCyberpunk_Click(object sender, RoutedEventArgs e) => AplicarTema("CYBERPUNK");
        private void BtnTemaManga_Click(object sender, RoutedEventArgs e) => AplicarTema("MANGA");
        private void BtnTemaPixel_Click(object sender, RoutedEventArgs e) => AplicarTema("PIXEL");
        private void BtnTemaMiranha_Click(object sender, RoutedEventArgs e) => AplicarTema("MIRANHA");
        private void BtnTemaRadar_Click(object sender, RoutedEventArgs e) => AplicarTema("RADAR");

        private async void MostrarTela(string tela)
        {
            _telaAtual = tela;
            TelaHome.Visibility = tela == "HOME" ? Visibility.Visible : Visibility.Collapsed;
            TelaJogos.Visibility = tela == "JOGOS" ? Visibility.Visible : Visibility.Collapsed;
            TelaApps.Visibility = tela == "APPS" ? Visibility.Visible : Visibility.Collapsed;
            TelaPerfis.Visibility = tela == "PERFIS" ? Visibility.Visible : Visibility.Collapsed;
            TelaConfig.Visibility = tela == "CONFIG" ? Visibility.Visible : Visibility.Collapsed;
            BtnHome.Background = tela == "HOME" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")) : Brushes.Transparent;
            BtnJogos.Background = tela == "JOGOS" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")) : Brushes.Transparent;
            BtnApps.Background = tela == "APPS" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")) : Brushes.Transparent;
            BtnPerfis.Background = tela == "PERFIS" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")) : Brushes.Transparent;
            BtnConfig.Background = tela == "CONFIG" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")) : Brushes.Transparent;
            if (_temaAtual == "MANGA")
            {
                ColocarTelaAtualEmJapones();
                if (!_traduzindoManga) { _traduzindoManga = true; await Task.Delay(150); await TraduzirTelaAtual(); _traduzindoManga = false; }
            }
            else RestaurarPortuguesTotal();
        }
        private void BtnHome_Click(object sender, RoutedEventArgs e) => MostrarTela("HOME");
        private void BtnJogos_Click(object sender, RoutedEventArgs e) => MostrarTela("JOGOS");
        private void BtnApps_Click(object sender, RoutedEventArgs e) => MostrarTela("APPS");
        private void BtnPerfis_Click(object sender, RoutedEventArgs e) => MostrarTela("PERFIS");
        private void BtnConfig_Click(object sender, RoutedEventArgs e)
        {
            _pendAbrir = _vkAbrir; _pendFechar = _vkFechar; _pendMinimizar = _vkMinimizar;
            TxtAtalhoAbrir.Text = "Alt + " + NomeTecla(_pendAbrir);
            TxtAtalhoFechar.Text = "Alt + " + NomeTecla(_pendFechar);
            TxtAtalhoMinimizar.Text = "Alt + " + NomeTecla(_pendMinimizar);
            TxtConfigStatus.Text = "";
            MostrarTela("CONFIG");
        }
        private string NomeTecla(uint vk)
        {
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x70 && vk <= 0x7B) return "F" + (vk - 0x6F);
            return "tecla " + vk;
        }
        private void CaixaAtalho_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            Key tecla = e.Key == Key.System ? e.SystemKey : e.Key;
            if (tecla == Key.LeftAlt || tecla == Key.RightAlt || tecla == Key.LeftCtrl || tecla == Key.RightCtrl ||
                tecla == Key.LeftShift || tecla == Key.RightShift || tecla == Key.LWin || tecla == Key.RWin) return;
            uint vk = (uint)KeyInterop.VirtualKeyFromKey(tecla);
            bool valida = (vk >= 0x41 && vk <= 0x5A) || (vk >= 0x30 && vk <= 0x39) || (vk >= 0x70 && vk <= 0x7B);
            if (!valida) { TxtConfigStatus.Text = "Use uma letra, um número ou uma tecla F1-F12."; return; }
            var caixa = (TextBox)sender;
            string categoria = (string)caixa.Tag;
            if (categoria == "ABRIR") _pendAbrir = vk;
            else if (categoria == "FECHAR") _pendFechar = vk;
            else _pendMinimizar = vk;
            caixa.Text = "Alt + " + NomeTecla(vk);
            TxtConfigStatus.Text = "Clique em OK para salvar a alteração.";
        }
        private string CaminhoAtalhos() => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "atalhos.json");
        private void CarregarAtalhos()
        {
            try
            {
                if (!File.Exists(CaminhoAtalhos())) return;
                using (var doc = JsonDocument.Parse(File.ReadAllText(CaminhoAtalhos())))
                {
                    var r = doc.RootElement;
                    if (r.TryGetProperty("Abrir", out var a)) _vkAbrir = a.GetUInt32();
                    if (r.TryGetProperty("Fechar", out var f)) _vkFechar = f.GetUInt32();
                    if (r.TryGetProperty("Minimizar", out var m)) _vkMinimizar = m.GetUInt32();
                }
            }
            catch { _vkAbrir = VK_A; _vkFechar = VK_F; _vkMinimizar = VK_M; }
        }
        private void SalvarAtalhosArquivo()
        {
            try { File.WriteAllText(CaminhoAtalhos(), JsonSerializer.Serialize(new { Abrir = _vkAbrir, Fechar = _vkFechar, Minimizar = _vkMinimizar })); }
            catch (Exception ex) { MessageBox.Show("Não consegui salvar os atalhos:\n" + ex.Message, "Janelinha", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
        private List<string> RegistrarAtalhos()
        {
            var handle = new WindowInteropHelper(this).Handle;
            var falhas = new List<string>();
            if (!RegisterHotKey(handle, HOTKEY_ABRIR, MOD_ALT, _vkAbrir)) falhas.Add("Alt+" + NomeTecla(_vkAbrir) + " (abrir)");
            if (!RegisterHotKey(handle, HOTKEY_FECHAR, MOD_ALT, _vkFechar)) falhas.Add("Alt+" + NomeTecla(_vkFechar) + " (fechar)");
            if (!RegisterHotKey(handle, HOTKEY_MINIMIZAR, MOD_ALT, _vkMinimizar)) falhas.Add("Alt+" + NomeTecla(_vkMinimizar) + " (minimizar)");
            return falhas;
        }
        private void DesregistrarAtalhos()
        {
            var handle = new WindowInteropHelper(this).Handle;
            try { UnregisterHotKey(handle, HOTKEY_ABRIR); } catch { }
            try { UnregisterHotKey(handle, HOTKEY_FECHAR); } catch { }
            try { UnregisterHotKey(handle, HOTKEY_MINIMIZAR); } catch { }
        }
        private void AtualizarTextosAtalhos()
        {
            if (_tray != null) _tray.Text = "Janelinha - Alt+" + NomeTecla(_vkAbrir) + " abre, Alt+" + NomeTecla(_vkMinimizar) + " minimiza, Alt+" + NomeTecla(_vkFechar) + " fecha";
            if (_menuAbrir != null) _menuAbrir.Text = "Abrir Janelinha (Alt+" + NomeTecla(_vkAbrir) + ")";
            if (_menuMinimizar != null) _menuMinimizar.Text = "Minimizar (Alt+" + NomeTecla(_vkMinimizar) + ")";
        }
        private void AplicarNovosAtalhos(uint abrir, uint fechar, uint minimizar)
        {
            if (abrir == fechar || abrir == minimizar || fechar == minimizar)
            {
                TxtConfigStatus.Text = "Cada categoria precisa de uma tecla diferente.";
                return;
            }
            uint antigoAbrir = _vkAbrir, antigoFechar = _vkFechar, antigoMinimizar = _vkMinimizar;
            DesregistrarAtalhos();
            _vkAbrir = abrir; _vkFechar = fechar; _vkMinimizar = minimizar;
            var falhas = RegistrarAtalhos();
            if (falhas.Count > 0)
            {
                DesregistrarAtalhos();
                _vkAbrir = antigoAbrir; _vkFechar = antigoFechar; _vkMinimizar = antigoMinimizar;
                RegistrarAtalhos();
                _pendAbrir = _vkAbrir; _pendFechar = _vkFechar; _pendMinimizar = _vkMinimizar;
                TxtAtalhoAbrir.Text = "Alt + " + NomeTecla(_vkAbrir);
                TxtAtalhoFechar.Text = "Alt + " + NomeTecla(_vkFechar);
                TxtAtalhoMinimizar.Text = "Alt + " + NomeTecla(_vkMinimizar);
                TxtConfigStatus.Text = "Não deu para usar " + string.Join(", ", falhas) + " - provavelmente outro programa já usa. Voltei aos atalhos anteriores.";
                return;
            }
            SalvarAtalhosArquivo();
            AtualizarTextosAtalhos();
            TxtConfigStatus.Text = "Atalhos salvos: Alt+" + NomeTecla(_vkAbrir) + " abre, Alt+" + NomeTecla(_vkMinimizar) + " minimiza, Alt+" + NomeTecla(_vkFechar) + " fecha.";
        }
        private void BtnSalvarAtalhos_Click(object sender, RoutedEventArgs e) => AplicarNovosAtalhos(_pendAbrir, _pendFechar, _pendMinimizar);
        private void BtnPadraoAtalhos_Click(object sender, RoutedEventArgs e)
        {
            _pendAbrir = VK_A; _pendFechar = VK_F; _pendMinimizar = VK_M;
            TxtAtalhoAbrir.Text = "Alt + A"; TxtAtalhoFechar.Text = "Alt + F"; TxtAtalhoMinimizar.Text = "Alt + M";
            AplicarNovosAtalhos(VK_A, VK_F, VK_M);
        }
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var helper = new WindowInteropHelper(this); _source = HwndSource.FromHwnd(helper.Handle); _source.AddHook(HwndHook);
            var falhas = RegistrarAtalhos();
            if (falhas.Count > 0)
                MessageBox.Show("Não consegui registrar este(s) atalho(s):\n\n" + string.Join("\n", falhas) +
                    "\n\nProvavelmente outro programa já está usando. O Janelinha continua funcionando pelo ícone na bandeja e pelos botões da janela.",
                    "Janelinha - atalho ocupado", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                if (wParam.ToInt32() == HOTKEY_ABRIR) { AbrirJanelinha(); }
                else if (wParam.ToInt32() == HOTKEY_FECHAR) { FecharJanelinha(); }
                else if (wParam.ToInt32() == HOTKEY_MINIMIZAR) { MinimizarJanelinha(); }
                handled = true;
            }
            return IntPtr.Zero;
        }
        private void CriarBandeja()
        {
            if (_tray != null) return;
            _tray = new Forms.NotifyIcon();
            _tray.Icon = CarregarIconeBandeja();
            _tray.DoubleClick += (s, e) => AbrirJanelinha();
            var menu = new Forms.ContextMenuStrip();
            _menuAbrir = new Forms.ToolStripMenuItem("Abrir Janelinha", null, (s, e) => AbrirJanelinha());
            _menuMinimizar = new Forms.ToolStripMenuItem("Minimizar", null, (s, e) => MinimizarJanelinha());
            menu.Items.Add(_menuAbrir);
            menu.Items.Add(_menuMinimizar);
            AtualizarTextosAtalhos();
            menu.Items.Add("Sair", null, (s, e) => SairDeVerdade());
            _tray.ContextMenuStrip = menu;
            _tray.Visible = true;
        }
        private Drawing.Icon CarregarIconeBandeja()
        {
            try
            {
                string caminho = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "janelinha.ico");
                if (File.Exists(caminho)) return new Drawing.Icon(caminho);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não consegui carregar o ícone da bandeja:\n" + ex.Message,
                    "Janelinha", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            try { return Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName); }
            catch { return Drawing.SystemIcons.Application; }
        }
        private void GarantirInicializacao()
        {
            try
            {
                using (var chave = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    string caminho = "\"" + Process.GetCurrentProcess().MainModule.FileName + "\"";
                    if ((chave.GetValue("Janelinha") as string) != caminho)
                        chave.SetValue("Janelinha", caminho);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não consegui anotar o Janelinha na inicialização do Windows:\n" + ex.Message,
                    "Janelinha", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void SairDeVerdade()
        {
            _saindoDeVerdade = true;
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            System.Windows.Application.Current.Shutdown();
        }
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_saindoDeVerdade) { base.OnClosing(e); return; }
            e.Cancel = true;
            EsconderParaBandeja();
        }
        protected override void OnClosed(EventArgs e)
        {
            if (_source != null) _source.RemoveHook(HwndHook);
            try { UnregisterHotKey(new WindowInteropHelper(this).Handle, HOTKEY_ABRIR); } catch {}
            try { UnregisterHotKey(new WindowInteropHelper(this).Handle, HOTKEY_FECHAR); } catch {}
            try { UnregisterHotKey(new WindowInteropHelper(this).Handle, HOTKEY_MINIMIZAR); } catch {}
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            base.OnClosed(e);
        }
        private string Classificar(string nome)
        {
            string n = nome.ToLower();
            if (n.Contains("hydra") || n.Contains("steam") || n.Contains("epic")) return "Loja";
            if (n.Contains("ds4") || n.Contains("rpcs3") || n.Contains("afterburner") || n.Contains("mem reduct") || n.Contains("nvidia")) return "Ferramenta";
            if (n.Contains("cyberpunk") || n.Contains("gta") || n.Contains("my projects")) return "Jogo";
            if (n.Contains("chrome") || n.Contains("bloco") || n.Contains("notepad") || n.Contains("captura") || n.Contains("snipping") || n.Contains("visual studio") || n.Contains("vscode") || n.Contains("utorrent")) return "Diario";
            if (n.Contains("discord") || n.Contains("parsec") || n.Contains("diskgenius") || n.Contains("disk genius") || n.Contains("capcut") || n.Contains("cap cut")) return "Raro";
            return "Diario";
        }
        private void CarregarApps()
        {
            try
            {
                string caminhoJson = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jogos.json");
                if (File.Exists(caminhoJson)) _todosApps = JsonSerializer.Deserialize<List<Jogo>>(File.ReadAllText(caminhoJson)) ?? new();
                foreach (var j in _todosApps) { if (string.IsNullOrEmpty(j.Categoria)) j.Categoria = Classificar(j.Nome); j.Icone = PegarIcone(j); }
                SalvarApps();
            } catch { }
        }
        private void AtualizarHome()
        {
            if (_perfilAtivo != null && _perfilAtivo.Apps.Count > 0) { var f = _todosApps.Where(a => _perfilAtivo.Apps.Contains(a.Nome)).ToList(); ListaHome.ItemsSource = f; if (!_traduzindoManga) TxtPerfilAtual.Text = $"Perfil: {_perfilAtivo.Nome} • {f.Count} apps"; }
            else { ListaHome.ItemsSource = _todosApps; if (!_traduzindoManga) TxtPerfilAtual.Text = $"Todos os apps • {_todosApps.Count} apps"; }
        }
        private void AtualizarJogos()
        {
            string busca = TxtBuscaJogos?.Text?.ToLower() ?? "";
            var lista = _todosApps.Where(a => a.Categoria == _subJogosAtual).ToList();
            if (!string.IsNullOrWhiteSpace(busca)) lista = lista.Where(a => a.Nome.ToLower().Contains(busca)).ToList();
            ListaJogos.ItemsSource = lista;
            if (_temaAtual == "MANGA")
            {
                SubJogos.Background = _subJogosAtual == "Jogo" ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubJogos.Foreground = Brushes.White;
                SubLojas.Background = _subJogosAtual == "Loja" ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubLojas.Foreground = Brushes.White;
                SubFerramentas.Background = _subJogosAtual == "Ferramenta" ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubFerramentas.Foreground = Brushes.White; return;
            }
            string corAtivo = _temaAtual == "CYBERPUNK" ? "#FFFCEE0A" : _temaAtual == "MIRANHA" ? "#FF00D4FF" : _temaAtual == "RADAR" ? "#FF00FF88" : _temaAtual == "PIXEL" ? "#FF00FF00" : "#FF4DB8FF";
            SubJogos.Background = _subJogosAtual == "Jogo" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(corAtivo)) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubJogos.Foreground = _subJogosAtual == "Jogo" ? Brushes.Black : Brushes.White;
            SubLojas.Background = _subJogosAtual == "Loja" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(corAtivo)) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubLojas.Foreground = _subJogosAtual == "Loja" ? Brushes.Black : Brushes.White;
            SubFerramentas.Background = _subJogosAtual == "Ferramenta" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(corAtivo)) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubFerramentas.Foreground = _subJogosAtual == "Ferramenta" ? Brushes.Black : Brushes.White;
        }
        private void SubJogos_Click(object sender, RoutedEventArgs e) { _subJogosAtual = "Jogo"; AtualizarJogos(); }
        private void SubLojas_Click(object sender, RoutedEventArgs e) { _subJogosAtual = "Loja"; AtualizarJogos(); }
        private void SubFerramentas_Click(object sender, RoutedEventArgs e) { _subJogosAtual = "Ferramenta"; AtualizarJogos(); }
        private void TxtBuscaJogos_TextChanged(object sender, TextChangedEventArgs e) => AtualizarJogos();
        private void AtualizarApps()
        {
            string busca = TxtBuscaApps?.Text?.ToLower() ?? "";
            var lista = _todosApps.Where(a => a.Categoria == _subAppsAtual).ToList();
            if (!string.IsNullOrWhiteSpace(busca)) lista = lista.Where(a => a.Nome.ToLower().Contains(busca)).ToList();
            ListaApps.ItemsSource = lista;
            if (_temaAtual == "MANGA")
            {
                SubDiario.Background = _subAppsAtual == "Diario" ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubDiario.Foreground = Brushes.White;
                SubRaro.Background = _subAppsAtual == "Raro" ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubRaro.Foreground = Brushes.White; return;
            }
            string corAtivo = _temaAtual == "CYBERPUNK" ? "#FFFCEE0A" : _temaAtual == "MIRANHA" ? "#FF00D4FF" : _temaAtual == "RADAR" ? "#FF00FF88" : _temaAtual == "PIXEL" ? "#FF00FF00" : "#FF4DB8FF";
            SubDiario.Background = _subAppsAtual == "Diario" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(corAtivo)) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubDiario.Foreground = _subAppsAtual == "Diario" ? Brushes.Black : Brushes.White;
            SubRaro.Background = _subAppsAtual == "Raro" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(corAtivo)) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); SubRaro.Foreground = _subAppsAtual == "Raro" ? Brushes.Black : Brushes.White;
        }
        private void SubDiario_Click(object sender, RoutedEventArgs e) { _subAppsAtual = "Diario"; AtualizarApps(); }
        private void SubRaro_Click(object sender, RoutedEventArgs e) { _subAppsAtual = "Raro"; AtualizarApps(); }
        private void TxtBuscaApps_TextChanged(object sender, TextChangedEventArgs e) => AtualizarApps();
        private ImageSource PegarIcone(Jogo jogo)
        {
            try
            {
                string logoCustom = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logos", jogo.Nome.ToLower() + ".png");
                if (File.Exists(logoCustom)) return new BitmapImage(new Uri(logoCustom));
                SHFILEINFO shinfo = new SHFILEINFO();
                IntPtr res = SHGetFileInfo(jogo.Caminho, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_ICON | SHGFI_LARGEICON);
                if (res != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
                {
                    try { var img = Imaging.CreateBitmapSourceFromHIcon(shinfo.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); img.Freeze(); return img; }
                    finally { DestroyIcon(shinfo.hIcon); }
                }
            } catch { }
            return null;
        }
        private void SalvarApps() { try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jogos.json"), JsonSerializer.Serialize(_todosApps, new JsonSerializerOptions { WriteIndented = true })); } catch { } }
        private void BotaoApp_Click(object sender, RoutedEventArgs e)
        {
            var b = sender as Button; if (b?.Tag == null) return;
            try { Process.Start(new ProcessStartInfo { FileName = b.Tag.ToString(), UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(b.Tag.ToString()) }); }
            catch (Exception ex) { MessageBox.Show("Não abriu: " + ex.Message); }
        }
        private void BotaoRemover_Click(object sender, RoutedEventArgs e)
        {
            var b = sender as Button; if (b?.Tag == null) return;
            string caminho = b.Tag.ToString();
            var app = _todosApps.FirstOrDefault(a => a.Caminho == caminho); if (app == null) return;
            if (MessageBox.Show($"Remover '{app.Nome}' da janelinha?\n\nIsso NÃO desinstala o programa do seu PC, só tira ele daqui.", "Remover", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            _todosApps.Remove(app); SalvarApps(); AtualizarHome(); AtualizarJogos(); AtualizarApps();
        }
        private void BotaoFechar_Click(object sender, RoutedEventArgs e) => FecharJanelinha();
        private void BotaoMinimizar_Click(object sender, RoutedEventArgs e) => MinimizarJanelinha();
        private void BotaoAdicionar_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Apps (*.exe;*.lnk)|*.exe;*.lnk|Todos|*.*" };
            if (dlg.ShowDialog() != true) return;
            var novo = new Jogo { Nome = Path.GetFileNameWithoutExtension(dlg.FileName), Caminho = dlg.FileName };
            if (TelaJogos.Visibility == Visibility.Visible) novo.Categoria = _subJogosAtual;
            else if (TelaApps.Visibility == Visibility.Visible) novo.Categoria = _subAppsAtual;
            else novo.Categoria = Classificar(novo.Nome);
            _todosApps.Add(novo); novo.Icone = PegarIcone(novo); SalvarApps(); AtualizarHome(); AtualizarJogos(); AtualizarApps();
        }
        private void CarregarPerfis()
        {
            try { string caminho = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perfis.json"); if (File.Exists(caminho)) _perfis = JsonSerializer.Deserialize<List<Perfil>>(File.ReadAllText(caminho)) ?? new(); ListaPerfis.ItemsSource = null; ListaPerfis.ItemsSource = _perfis; } catch { }
        }
        private void SalvarPerfis() { try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "perfis.json"), JsonSerializer.Serialize(_perfis, new JsonSerializerOptions { WriteIndented = true })); } catch { } }
        private void BtnNovoPerfil_Click(object sender, RoutedEventArgs e) { var novo = new Perfil { Nome = "Novo Perfil " + (_perfis.Count + 1) }; _perfis.Add(novo); SalvarPerfis(); CarregarPerfis(); ListaPerfis.SelectedItem = novo; }
        private void ListaPerfis_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _perfilEditando = ListaPerfis.SelectedItem as Perfil; if (_perfilEditando == null) return;
            TxtNomePerfil.Text = _perfilEditando.Nome; _wallpaperTemp = _perfilEditando.Wallpaper;
            string resolvido = ResolverWallpaper(_wallpaperTemp);
            ImgPreviewWallpaper.Source = !string.IsNullOrEmpty(resolvido) && File.Exists(resolvido) ? new BitmapImage(new Uri(resolvido)) : null;
            ListaAppsPerfil.ItemsSource = _todosApps.Select(a => new AppSelecao { Nome = a.Nome, Selecionado = _perfilEditando.Apps.Contains(a.Nome) }).ToList();
        }
        private void BtnEscolherWallpaper_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Imagens|*.jpg;*.jpeg;*.png;*.bmp" };
            if (dlg.ShowDialog() != true) return;
            try
            {
                string pastaAssets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "wallpapers");
                Directory.CreateDirectory(pastaAssets);
                string destino = Path.Combine(pastaAssets, Path.GetFileName(dlg.FileName));
                if (!string.Equals(Path.GetFullPath(dlg.FileName), Path.GetFullPath(destino), StringComparison.OrdinalIgnoreCase))
                    File.Copy(dlg.FileName, destino, true);
                _wallpaperTemp = "assets/wallpapers/" + Path.GetFileName(dlg.FileName);
                ImgPreviewWallpaper.Source = new BitmapImage(new Uri(destino));
            }
            catch { _wallpaperTemp = dlg.FileName; ImgPreviewWallpaper.Source = new BitmapImage(new Uri(_wallpaperTemp)); }
        }
        private void BtnSalvarPerfil_Click(object sender, RoutedEventArgs e)
        {
            if (_perfilEditando == null) { MessageBox.Show("Seleciona um perfil ou cria um novo primeiro."); return; }
            _perfilEditando.Nome = string.IsNullOrWhiteSpace(TxtNomePerfil.Text) ? _perfilEditando.Nome : TxtNomePerfil.Text;
            _perfilEditando.Wallpaper = _wallpaperTemp;
            var sel = (ListaAppsPerfil.ItemsSource as List<AppSelecao>) ?? new List<AppSelecao>();
            _perfilEditando.Apps = sel.Where(a => a.Selecionado).Select(a => a.Nome).ToList();
            SalvarPerfis(); CarregarPerfis(); MessageBox.Show($"Perfil '{_perfilEditando.Nome}' salvo!");
        }
        private void BtnAplicarPerfil_Click(object sender, RoutedEventArgs e)
        {
            if (_perfilEditando == null) return;
            BtnSalvarPerfil_Click(sender, e); _perfilAtivo = _perfilEditando;
            string wp = ResolverWallpaper(_perfilEditando.Wallpaper);
            if (!string.IsNullOrEmpty(wp) && File.Exists(wp))
                SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, wp, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            AtualizarHome(); MostrarTela("HOME");
        }
        private void BtnExcluirPerfil_Click(object sender, RoutedEventArgs e)
        {
            if (_perfilEditando == null) return;
            if (MessageBox.Show($"Excluir '{_perfilEditando.Nome}'?", "Excluir", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                _perfis.Remove(_perfilEditando); if (_perfilAtivo == _perfilEditando) _perfilAtivo = null;
                SalvarPerfis(); CarregarPerfis(); AtualizarHome(); TxtNomePerfil.Text = ""; ImgPreviewWallpaper.Source = null; ListaAppsPerfil.ItemsSource = null;
            }
        }
    }
}