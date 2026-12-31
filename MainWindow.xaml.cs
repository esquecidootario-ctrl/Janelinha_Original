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

    public partial class MainWindow : Window
    {
        private static Mutex _mutex;
        // Pasta onde o Janelinha.exe esta de verdade. No executavel unico,
        // o caminho antigo podia apontar para a pasta temporaria de extracao.
        internal static string PastaPrograma =>
            Path.GetDirectoryName(Environment.ProcessPath) ?? AppDomain.CurrentDomain.BaseDirectory;
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("shell32.dll", CharSet = CharSet.Auto)] private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbSizeFileInfo, uint uFlags);
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct SHFILEINFO { public IntPtr hIcon; public int iIcon; public uint dwAttributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName; }
        private const uint SHGFI_ICON = 0x100; private const uint SHGFI_LARGEICON = 0x0;
        private const int HOTKEY_ABRIR = 1; private const int HOTKEY_FECHAR = 2; private const int HOTKEY_MINIMIZAR = 3; private const int HOTKEY_EXPANDIR = 4; private const uint MOD_ALT = 0x0001; private const uint VK_A = 0x41; private const uint VK_F = 0x46; private const uint VK_M = 0x4D; private const uint VK_ESPACO = 0x20; private const int WM_HOTKEY = 0x0312;
        private const int SPI_SETDESKWALLPAPER = 20; private const int SPIF_UPDATEINIFILE = 0x01; private const int SPIF_SENDCHANGE = 0x02;
        private HwndSource _source;
        private Forms.NotifyIcon _tray;
        private bool _saindoDeVerdade = false;
        private List<Jogo> _todosApps = new();
        private string _temaAtual = "CYBERPUNK";
        private string _telaAtual = "HOME";
        private uint _vkAbrir = VK_A; private uint _vkFechar = VK_F; private uint _vkMinimizar = VK_M; private uint _vkExpandir = VK_ESPACO;
        private uint _pendAbrir = VK_A; private uint _pendFechar = VK_F; private uint _pendMinimizar = VK_M; private uint _pendExpandir = VK_ESPACO;
        private Forms.ToolStripMenuItem _menuAbrir; private Forms.ToolStripMenuItem _menuMinimizar;

        public MainWindow()
        {
            bool criadoNovo; _mutex = new Mutex(true, "MeuDesktopUnico", out criadoNovo);
            if (!criadoNovo)
            {
                MessageBox.Show("A Janelinha ja esta aberta. Procure o icone dela perto do relogio ou aperte Alt+A.", "Janelinha");
                Application.Current.Shutdown(); return;
            }
            InitializeComponent();
            Application.Current.DispatcherUnhandledException += (s2, e2) =>
            {
                try { File.WriteAllText(Path.Combine(PastaPrograma, "erro.log"), e2.Exception.ToString()); } catch { }
                MessageBox.Show("Algo deu errado, mas o programa continua aberto:\n\n" + e2.Exception.Message + "\n\nDetalhes salvos em erro.log ao lado do programa.", "Janelinha");
                e2.Handled = true;
            };
            CarregarAtalhos();
            CriarBandeja();
            CarregarApps(); AtualizarHome(); MontarFixados(); CarregarPosicaoBarra();
            this.Visibility = Visibility.Visible;
            this.ShowInTaskbar = true;
            this.WindowState = WindowState.Normal;
            this.MouseLeftButtonDown += (s, e) => { try { this.DragMove(); } catch { } };
            this.MouseMove += MainWindow_MouseMove;
            this.MouseLeave += (s, e) => { RadarCursorLayer.Visibility = Visibility.Collapsed; };
            this.PreviewMouseMove += (s, e) => { if (_temaAtual == "RADAR") { var pp = e.GetPosition(this); Canvas.SetLeft(RadarCursorTri, pp.X - 9); Canvas.SetTop(RadarCursorTri, pp.Y - 4); RadarCursorLayer.Visibility = Visibility.Visible; } };
            _telaAtual = "HOME"; MostrarTela("HOME");
            
            string temaSalvo = "CYBERPUNK";
            try
            {
                string caminhoTema = Path.Combine(PastaPrograma, "tema.txt");
                if (File.Exists(caminhoTema))
                {
                    string lido = File.ReadAllText(caminhoTema).Trim().ToUpper();
                    if (lido == "ORIGINAL") temaSalvo = "ORIGINAL_DEFAULT";
                    else if (Temas.Any(t => t.Id == lido)) temaSalvo = lido;
                }
            } catch { }
            CarregarTemasCriados();
            CriarBotoesTemas();
            RecriarBotoesMeusTemas();
            PrepararSugestoesCores();
            AplicarTema(temaSalvo);
            GarantirInicializacao();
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
            else TocarAnimacaoDeAbertura();
        }

        private void EsconderParaBandeja()
        {
            this.Hide();
            this.ShowInTaskbar = false;
        }

        private bool _telaCheia = false;
        private void AlternarTelaCheia()
        {
            _telaCheia = !_telaCheia;
            if (_telaCheia)
            {
                this.WindowState = WindowState.Maximized;
                BtnExpandir.Content = "❐";
            }
            else
            {
                this.WindowState = WindowState.Normal;
                BtnExpandir.Content = "▢";
            }
            if (_temaComImagem != null && _temaAtual == _temaComImagem.Id) MostrarImagemTema(_temaComImagem);
        }
        private void BotaoExpandir_Click(object sender, RoutedEventArgs e) => AlternarTelaCheia();

        private void MinimizarJanelinha()
        {
            this.ShowInTaskbar = true;
            this.WindowState = WindowState.Minimized;
        }

        private async void TocarAnimacaoDeAbertura()
        {
            try
            {
                if (TemaAtualDef?.Abrir != null) { await TemaAtualDef.Abrir(); return; }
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
            } catch { _traduzindoManga = false; _carregandoMiranha = false; _apertandoRadar = false; _fechandoRadar = false; BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed; MainBorder.Visibility = Visibility.Visible; MainBorder.Opacity = 1; ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1; }
        }

        private void RestaurarPortuguesTotal()
        {
            TxtTitulo.Text = _telaAtual == "JOGOS" ? "JOGOS" : _telaAtual == "APPS" ? "OUTROS APPS" : _telaAtual == "PERFIS" ? "PERSONALIZAÇÃO" : _telaAtual == "CONFIG" ? "CONFIGURAÇÕES" : "HOME";
            TxtPerfilAtual.Text = $"Todos os apps • {_todosApps.Count} apps";
            RestaurarPortuguesTemas();
        }

        private void RestaurarPortuguesTemas()
        {
            foreach (var tema in Temas) if (tema.Botao != null) tema.Botao.Content = tema.Nome;
        }

        private void AplicarCoresTexto(bool manga)
        {
            var corTitulo = manga ? Brushes.Black : Brushes.White;
            var corSub = manga ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF333333")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF888888"));
            var corLabel = manga ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF888888"));
            TxtTitulo.Foreground = corTitulo; TxtPerfilAtual.Foreground = corSub;
            BtnFechar.Background = manga ? Brushes.Black : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")); BtnFechar.Foreground = Brushes.White;
        }

        protected override void OnContentRendered(EventArgs e) { base.OnContentRendered(e); TocarAnimacaoDeAbertura(); }

        private void AplicarTema(string tema)
        {
            _temaAtual = tema;
            // Estado neutro: cada tema liga so o que e dele no AplicarVisual.
            RestaurarPortuguesTotal();
            AplicarCoresTexto(false);
            MiniMiranhaBall.Visibility = Visibility.Collapsed;
            ImgPixelArtTema.Visibility = Visibility.Collapsed;
            ImgTema.Visibility = Visibility.Collapsed;
            RadarLayer.Visibility = Visibility.Collapsed;
            RadarTopButtonWrap.Visibility = Visibility.Collapsed;
            RadarCursorLayer.Visibility = Visibility.Collapsed;
            this.ForceCursor = false;
            this.Cursor = Cursors.Arrow;
            ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1;
            TemaAtualDef?.AplicarVisual?.Invoke();
            
            try { File.WriteAllText(Path.Combine(PastaPrograma, "tema.txt"), tema); } catch { }
        }


        private async void MostrarTela(string tela)
        {
            _telaAtual = tela;
            TelaHome.Visibility = tela == "HOME" ? Visibility.Visible : Visibility.Collapsed;
            TelaPerfis.Visibility = tela == "PERFIS" ? Visibility.Visible : Visibility.Collapsed;
            TelaConfig.Visibility = tela == "CONFIG" ? Visibility.Visible : Visibility.Collapsed;
            BtnHome.Background = tela == "HOME" ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A2A2A")) : Brushes.Transparent;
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
        private void BtnPerfis_Click(object sender, RoutedEventArgs e) => MostrarTela("PERFIS");
        private void BtnConfig_Click(object sender, RoutedEventArgs e)
        {
            _pendAbrir = _vkAbrir; _pendFechar = _vkFechar; _pendMinimizar = _vkMinimizar; _pendExpandir = _vkExpandir;
            TxtAtalhoAbrir.Text = "Alt + " + NomeTecla(_pendAbrir);
            TxtAtalhoFechar.Text = "Alt + " + NomeTecla(_pendFechar);
            TxtAtalhoMinimizar.Text = "Alt + " + NomeTecla(_pendMinimizar);
            TxtAtalhoExpandir.Text = "Alt + " + NomeTecla(_pendExpandir);
            TxtConfigStatus.Text = "";
            MostrarTela("CONFIG");
        }
        private string NomeTecla(uint vk)
        {
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x70 && vk <= 0x7B) return "F" + (vk - 0x6F);
            if (vk == VK_ESPACO) return "Espaço";
            return "tecla " + vk;
        }
        private void CaixaAtalho_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            Key tecla = e.Key == Key.System ? e.SystemKey : e.Key;
            if (tecla == Key.LeftAlt || tecla == Key.RightAlt || tecla == Key.LeftCtrl || tecla == Key.RightCtrl ||
                tecla == Key.LeftShift || tecla == Key.RightShift || tecla == Key.LWin || tecla == Key.RWin) return;
            uint vk = (uint)KeyInterop.VirtualKeyFromKey(tecla);
            bool valida = (vk >= 0x41 && vk <= 0x5A) || (vk >= 0x30 && vk <= 0x39) || (vk >= 0x70 && vk <= 0x7B) || vk == VK_ESPACO;
            if (!valida) { TxtConfigStatus.Text = "Use uma letra, um número, espaço ou uma tecla F1-F12."; return; }
            var caixa = (TextBox)sender;
            string categoria = (string)caixa.Tag;
            if (categoria == "ABRIR") _pendAbrir = vk;
            else if (categoria == "FECHAR") _pendFechar = vk;
            else if (categoria == "EXPANDIR") _pendExpandir = vk;
            else _pendMinimizar = vk;
            caixa.Text = "Alt + " + NomeTecla(vk);
            TxtConfigStatus.Text = "Clique em OK para salvar a alteração.";
        }
        private string CaminhoAtalhos() => Path.Combine(PastaPrograma, "atalhos.json");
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
                    if (r.TryGetProperty("Expandir", out var ex)) _vkExpandir = ex.GetUInt32();
                }
            }
            catch { _vkAbrir = VK_A; _vkFechar = VK_F; _vkMinimizar = VK_M; _vkExpandir = VK_ESPACO; }
        }
        private void SalvarAtalhosArquivo()
        {
            try { File.WriteAllText(CaminhoAtalhos(), JsonSerializer.Serialize(new { Abrir = _vkAbrir, Fechar = _vkFechar, Minimizar = _vkMinimizar, Expandir = _vkExpandir })); }
            catch (Exception ex) { MessageBox.Show("Não consegui salvar os atalhos:\n" + ex.Message, "Janelinha", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
        private List<string> RegistrarAtalhos()
        {
            var handle = new WindowInteropHelper(this).Handle;
            var falhas = new List<string>();
            if (!RegisterHotKey(handle, HOTKEY_ABRIR, MOD_ALT, _vkAbrir)) falhas.Add("Alt+" + NomeTecla(_vkAbrir) + " (abrir)");
            if (!RegisterHotKey(handle, HOTKEY_FECHAR, MOD_ALT, _vkFechar)) falhas.Add("Alt+" + NomeTecla(_vkFechar) + " (fechar)");
            if (!RegisterHotKey(handle, HOTKEY_MINIMIZAR, MOD_ALT, _vkMinimizar)) falhas.Add("Alt+" + NomeTecla(_vkMinimizar) + " (minimizar)");
            if (!RegisterHotKey(handle, HOTKEY_EXPANDIR, MOD_ALT, _vkExpandir)) falhas.Add("Alt+" + NomeTecla(_vkExpandir) + " (expandir)");
            return falhas;
        }
        private void DesregistrarAtalhos()
        {
            var handle = new WindowInteropHelper(this).Handle;
            try { UnregisterHotKey(handle, HOTKEY_ABRIR); } catch { }
            try { UnregisterHotKey(handle, HOTKEY_FECHAR); } catch { }
            try { UnregisterHotKey(handle, HOTKEY_MINIMIZAR); } catch { }
            try { UnregisterHotKey(handle, HOTKEY_EXPANDIR); } catch { }
        }
        private void AtualizarTextosAtalhos()
        {
            if (_tray != null) _tray.Text = "Janelinha - Alt+" + NomeTecla(_vkAbrir) + " abre, Alt+" + NomeTecla(_vkMinimizar) + " minimiza, Alt+" + NomeTecla(_vkFechar) + " fecha";
            if (_menuAbrir != null) _menuAbrir.Text = "Abrir Janelinha (Alt+" + NomeTecla(_vkAbrir) + ")";
            if (_menuMinimizar != null) _menuMinimizar.Text = "Minimizar (Alt+" + NomeTecla(_vkMinimizar) + ")";
        }
        private void AplicarNovosAtalhos(uint abrir, uint fechar, uint minimizar, uint expandir)
        {
            if (abrir == fechar || abrir == minimizar || fechar == minimizar || expandir == abrir || expandir == fechar || expandir == minimizar)
            {
                TxtConfigStatus.Text = "Cada categoria precisa de uma tecla diferente.";
                return;
            }
            uint antigoAbrir = _vkAbrir, antigoFechar = _vkFechar, antigoMinimizar = _vkMinimizar, antigoExpandir = _vkExpandir;
            DesregistrarAtalhos();
            _vkAbrir = abrir; _vkFechar = fechar; _vkMinimizar = minimizar; _vkExpandir = expandir;
            var falhas = RegistrarAtalhos();
            if (falhas.Count > 0)
            {
                DesregistrarAtalhos();
                _vkAbrir = antigoAbrir; _vkFechar = antigoFechar; _vkMinimizar = antigoMinimizar; _vkExpandir = antigoExpandir;
                RegistrarAtalhos();
                _pendAbrir = _vkAbrir; _pendFechar = _vkFechar; _pendMinimizar = _vkMinimizar; _pendExpandir = _vkExpandir;
                TxtAtalhoAbrir.Text = "Alt + " + NomeTecla(_vkAbrir);
                TxtAtalhoFechar.Text = "Alt + " + NomeTecla(_vkFechar);
                TxtAtalhoMinimizar.Text = "Alt + " + NomeTecla(_vkMinimizar);
                TxtAtalhoExpandir.Text = "Alt + " + NomeTecla(_vkExpandir);
                TxtConfigStatus.Text = "Não deu para usar " + string.Join(", ", falhas) + " - provavelmente outro programa já usa. Voltei aos atalhos anteriores.";
                return;
            }
            SalvarAtalhosArquivo();
            AtualizarTextosAtalhos();
            TxtConfigStatus.Text = "Atalhos salvos: Alt+" + NomeTecla(_vkAbrir) + " abre, Alt+" + NomeTecla(_vkMinimizar) + " minimiza, Alt+" + NomeTecla(_vkExpandir) + " expande, Alt+" + NomeTecla(_vkFechar) + " fecha.";
        }
        private void BtnSalvarAtalhos_Click(object sender, RoutedEventArgs e) => AplicarNovosAtalhos(_pendAbrir, _pendFechar, _pendMinimizar, _pendExpandir);
        private void BtnPadraoAtalhos_Click(object sender, RoutedEventArgs e)
        {
            _pendAbrir = VK_A; _pendFechar = VK_F; _pendMinimizar = VK_M; _pendExpandir = VK_ESPACO;
            TxtAtalhoAbrir.Text = "Alt + A"; TxtAtalhoFechar.Text = "Alt + F"; TxtAtalhoMinimizar.Text = "Alt + M"; TxtAtalhoExpandir.Text = "Alt + Espaço";
            AplicarNovosAtalhos(VK_A, VK_F, VK_M, VK_ESPACO);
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
                else if (wParam.ToInt32() == HOTKEY_EXPANDIR) { AlternarTelaCheia(); }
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
                string caminho = Path.Combine(PastaPrograma, "assets", "janelinha.ico");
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
        private string Classificar(string nome, string caminho = "")
        {
            string c = (caminho ?? "").ToLower();
            if (c.Contains("\\jogos\\") || c.Contains("\\games\\") || c.Contains("steamapps") || c.Contains("\\jogo\\")) return "Jogo";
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
                string caminhoJson = Path.Combine(PastaPrograma, "jogos.json");
                if (File.Exists(caminhoJson)) _todosApps = JsonSerializer.Deserialize<List<Jogo>>(File.ReadAllText(caminhoJson)) ?? new();
                foreach (var j in _todosApps) { if (string.IsNullOrEmpty(j.Categoria) || j.Categoria == "Diario") j.Categoria = Classificar(j.Nome, j.Caminho); j.Icone = PegarIcone(j); }
                SalvarApps();
            } catch { }
        }
        private string _pastaHomeAtual = null;
        private void AtualizarHome()
        {
            if (!_traduzindoManga) TxtPerfilAtual.Text = $"Todos os apps • {_todosApps.Count} apps";
            MontarPastasHome();
        }
        private ImageSource PegarIcone(Jogo jogo)
        {
            try
            {
                string logoCustom = Path.Combine(PastaPrograma, "logos", jogo.Nome.ToLower() + ".png");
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
        private void SalvarApps() { try { File.WriteAllText(Path.Combine(PastaPrograma, "jogos.json"), JsonSerializer.Serialize(_todosApps, new JsonSerializerOptions { WriteIndented = true })); } catch { } }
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
            _todosApps.Remove(app); SalvarApps(); AtualizarHome(); 
        }
        private void BotaoFechar_Click(object sender, RoutedEventArgs e) => FecharJanelinha();
        private void BotaoMinimizar_Click(object sender, RoutedEventArgs e) => MinimizarJanelinha();
        private void BotaoAdicionar_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Apps (*.exe;*.lnk)|*.exe;*.lnk|Todos|*.*" };
            if (dlg.ShowDialog() != true) return;
            var novo = new Jogo { Nome = Path.GetFileNameWithoutExtension(dlg.FileName), Caminho = dlg.FileName };
            if (_pastaHomeAtual != null) novo.Categoria = _pastaHomeAtual;
            else novo.Categoria = Classificar(novo.Nome, novo.Caminho);
            _todosApps.Add(novo); novo.Icone = PegarIcone(novo); SalvarApps(); AtualizarHome(); 
        }
        // HOME em pastas por categoria, como o menu Iniciar
        private void MontarPastasHome()
        {
            if (PastasHome == null) return;
            string busca = TxtBuscaHome?.Text?.Trim().ToLower() ?? "";
            var baseApps = _todosApps;
            if (!string.IsNullOrEmpty(busca))
            {
                PastasHome.Visibility = Visibility.Collapsed;
                BtnVoltarPastas.Visibility = Visibility.Collapsed;
                ListaHome.Visibility = Visibility.Visible;
                ListaHome.ItemsSource = baseApps.Where(a => a.Nome.ToLower().Contains(busca)).ToList();
                return;
            }
            if (_pastaHomeAtual != null)
            {
                PastasHome.Visibility = Visibility.Collapsed;
                BtnVoltarPastas.Visibility = Visibility.Visible;
                MontarPastasDestino();
                ListaHome.Visibility = Visibility.Visible;
                ListaHome.ItemsSource = baseApps.Where(a => a.Categoria == _pastaHomeAtual).ToList();
                return;
            }
            BtnVoltarPastas.Visibility = Visibility.Collapsed;
            PastasDestino.Visibility = Visibility.Collapsed;
            ListaHome.Visibility = Visibility.Collapsed;
            PastasHome.Visibility = Visibility.Visible;
            PastasHome.Children.Clear();
            var pastas = CarregarPastas();
            foreach (var (categoria, nome) in pastas)
            {
                var apps = baseApps.Where(a => a.Categoria == categoria).ToList();
                var mini = new System.Windows.Controls.Primitives.UniformGrid { Rows = 2, Columns = 2, Width = 96, Height = 96 };
                for (int i = 0; i < 4; i++)
                    mini.Children.Add(i < apps.Count
                        ? new Image { Source = apps[i].Icone, Width = 40, Height = 40, Margin = new Thickness(4) }
                        : new Border { Width = 40, Height = 40, Margin = new Thickness(4) });
                var conteudo = new StackPanel();
                conteudo.Children.Add(mini);
                conteudo.Children.Add(new TextBlock { Text = nome, Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 8, 0, 0) });
                conteudo.Children.Add(new TextBlock { Text = apps.Count + " apps", Foreground = new SolidColorBrush(Color.FromRgb(136, 136, 136)), FontSize = 10, TextAlignment = TextAlignment.Center });
                var botao = new Button
                {
                    Content = conteudo, Width = 150, Height = 165, Margin = new Thickness(0, 0, 12, 12),
                    Background = new SolidColorBrush(Color.FromRgb(26, 26, 26)), BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand, Tag = categoria
                };
                botao.Click += (s2, e2) => { _pastaHomeAtual = categoria; AtualizarHome(); };
                var grade = new Grid();
                grade.Children.Add(botao);
                var btnEditar = new Button { Content = "✎", Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 40, 0), Background = new SolidColorBrush(Color.FromRgb(51,51,51)), Foreground = Brushes.White, BorderThickness = new Thickness(0), Cursor = Cursors.Hand, FontSize = 11 };
                btnEditar.Click += (s2, e2) => RenomearPasta(categoria, nome);
                grade.Children.Add(btnEditar);
                var btnRemover = new Button { Content = "✕", Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 16, 0), Background = new SolidColorBrush(Color.FromRgb(51,51,51)), Foreground = new SolidColorBrush(Color.FromRgb(170,170,170)), BorderThickness = new Thickness(0), Cursor = Cursors.Hand, FontSize = 10 };
                btnRemover.Click += (s2, e2) => RemoverPasta(categoria, nome);
                grade.Children.Add(btnRemover);
                PastasHome.Children.Add(grade);
            }
            var btnNova = new Button { Content = "+\nNova pasta", Width = 150, Height = 165, Margin = new Thickness(0, 0, 12, 12), Background = new SolidColorBrush(Color.FromRgb(26, 26, 26)), Foreground = Brushes.White, FontSize = 14, FontWeight = FontWeights.Bold, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
            btnNova.Click += NovaPasta_Click;
            PastasHome.Children.Add(btnNova);
        }
        private void TxtBuscaHome_TextChanged(object sender, TextChangedEventArgs e) => AtualizarHome();
        private void BtnVoltarPastas_Click(object sender, RoutedEventArgs e) { _pastaHomeAtual = null; AtualizarHome(); }

        // Redimensionar arrastando bordas/cantos (janela sem moldura do Windows)
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private void BordaRedimensionar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_telaCheia) return;
            var codigos = new System.Collections.Generic.Dictionary<string, int>
            {
                ["HTLEFT"] = 10, ["HTRIGHT"] = 11, ["HTTOP"] = 12, ["HTTOPLEFT"] = 13,
                ["HTTOPRIGHT"] = 14, ["HTBOTTOM"] = 15, ["HTBOTTOMLEFT"] = 16, ["HTBOTTOMRIGHT"] = 17
            };
            string tag = (string)((FrameworkElement)sender).Tag;
            if (!codigos.TryGetValue(tag, out int codigo)) return;
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            SendMessage(hwnd, 0xA1, (IntPtr)codigo, IntPtr.Zero);
        }


        // Arrastar programa para outra pasta
        private Point _inicioArrasto;
        private void CardApp_MouseDown(object sender, MouseButtonEventArgs e) => _inicioArrasto = e.GetPosition(null);
        private void CardApp_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var atual = e.GetPosition(null);
            if (Math.Abs(atual.X - _inicioArrasto.X) < 8 && Math.Abs(atual.Y - _inicioArrasto.Y) < 8) return;
            string caminho = (string)((FrameworkElement)sender).Tag;
            DragDrop.DoDragDrop((DependencyObject)sender, caminho, DragDropEffects.Move);
        }
        private void MontarPastasDestino()
        {
            PastasDestino.Visibility = Visibility.Visible;
            PastasDestino.Children.Clear();
            var pastas = CarregarPastas();
            foreach (var (categoria, nome) in pastas)
            {
                if (categoria == _pastaHomeAtual) continue;
                var alvo = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(26, 26, 26)), CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(0, 0, 8, 8), AllowDrop = true,
                    Child = new TextBlock { Text = "📁 " + nome, Foreground = Brushes.White, FontSize = 12 }
                };
                string destino = categoria;
                alvo.Drop += (s2, e2) =>
                {
                    string caminho = (string)e2.Data.GetData(DataFormats.Text);
                    var app = _todosApps.FirstOrDefault(a => a.Caminho == caminho);
                    if (app == null) return;
                    app.Categoria = destino;
                    SalvarApps(); AtualizarHome();
                };
                PastasDestino.Children.Add(alvo);
            }
        }

        // Posicao da barra de botoes (Editar nas configuracoes)
        private void PosicaoBarra_Click(object sender, RoutedEventArgs e)
        {
            string pos = (string)((Button)sender).Tag;
            AplicarPosicaoBarra(pos);
            try { File.WriteAllText(Path.Combine(PastaPrograma, "posicao-barra.txt"), pos); } catch { }
        }
        private void AplicarPosicaoBarra(string pos)
        {
            bool horizontal = pos == "INFERIOR" || pos == "SUPERIOR";
            ConteudoPrincipal.ColumnDefinitions.Clear();
            ConteudoPrincipal.RowDefinitions.Clear();
            if (horizontal)
            {
                ConteudoPrincipal.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                ConteudoPrincipal.RowDefinitions.Add(new RowDefinition { Height = new GridLength(64) });
                int linhaBarra = pos == "SUPERIOR" ? 0 : 1;
                if (pos == "SUPERIOR") { ConteudoPrincipal.RowDefinitions[0].Height = new GridLength(64); ConteudoPrincipal.RowDefinitions[1].Height = new GridLength(1, GridUnitType.Star); }
                Grid.SetRow(Sidebar, linhaBarra); Grid.SetColumn(Sidebar, 0);
                Grid.SetRow(AreaConteudo, pos == "SUPERIOR" ? 1 : 0); Grid.SetColumn(AreaConteudo, 0);
                BotoesBarra.Orientation = Orientation.Horizontal;
                BotoesBarra.Margin = new Thickness(12, 7, 0, 0);
                GradeBarra.RowDefinitions.Clear();
                GradeBarra.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                Grid.SetRow(BotoesBarra, 0); Grid.SetRow(BtnConfig, 0);
                foreach (Button b in BotoesBarra.Children.OfType<Button>()) { b.Width = 54; b.Margin = new Thickness(0, 0, 8, 0); }
                BtnConfig.Width = 54; BtnConfig.HorizontalAlignment = HorizontalAlignment.Right; BtnConfig.Margin = new Thickness(0, 7, 12, 0);
            }
            else
            {
                ConteudoPrincipal.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                ConteudoPrincipal.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                int colunaBarra = pos == "DIREITA" ? 1 : 0;
                if (pos == "DIREITA") { ConteudoPrincipal.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star); ConteudoPrincipal.ColumnDefinitions[1].Width = new GridLength(70); }
                Grid.SetColumn(Sidebar, colunaBarra); Grid.SetRow(Sidebar, 0);
                Grid.SetColumn(AreaConteudo, pos == "DIREITA" ? 0 : 1); Grid.SetRow(AreaConteudo, 0);
                BotoesBarra.Orientation = Orientation.Vertical;
                BotoesBarra.Margin = new Thickness(0, 90, 0, 0);
                GradeBarra.RowDefinitions.Clear();
                GradeBarra.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                GradeBarra.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(BotoesBarra, 0); Grid.SetRow(BtnConfig, 1);
                foreach (Button b in BotoesBarra.Children.OfType<Button>()) { b.Width = double.NaN; b.Margin = new Thickness(8, 0, 8, 8); }
                BtnConfig.Width = double.NaN; BtnConfig.HorizontalAlignment = HorizontalAlignment.Stretch; BtnConfig.Margin = new Thickness(8, 0, 8, 8);
            }
        }
        private void CarregarPosicaoBarra()
        {
            try
            {
                string caminho = Path.Combine(PastaPrograma, "posicao-barra.txt");
                if (File.Exists(caminho)) AplicarPosicaoBarra(File.ReadAllText(caminho).Trim());
            } catch { }
        }

        // Pastas editaveis da HOME
        private System.Collections.Generic.List<(string, string)> CarregarPastas()
        {
            try
            {
                string caminho = Path.Combine(PastaPrograma, "pastas.json");
                if (File.Exists(caminho))
                {
                    var lista = JsonSerializer.Deserialize<System.Collections.Generic.List<string[]>>(File.ReadAllText(caminho));
                    if (lista != null && lista.Count > 0) return lista.Select(x => (x[0], x[1])).ToList();
                }
            } catch { }
            return new System.Collections.Generic.List<(string, string)> { ("Jogo", "Jogos"), ("Loja", "Lojas"), ("Ferramenta", "Ferramentas"), ("Diario", "Uso diário"), ("Raro", "Raros") };
        }
        private void SalvarPastas(System.Collections.Generic.List<(string, string)> pastas)
        {
            try { File.WriteAllText(Path.Combine(PastaPrograma, "pastas.json"), JsonSerializer.Serialize(pastas.Select(x => new[] { x.Item1, x.Item2 }).ToList())); } catch { }
        }
        private string PedirNomePasta(string titulo, string atual)
        {
            var caixa = new TextBox { Text = atual, Margin = new Thickness(12), Height = 34, Padding = new Thickness(8, 6, 8, 6), FontSize = 14 };
            var ok = new Button { Content = "OK", Width = 90, Height = 34, Margin = new Thickness(0, 0, 12, 12), HorizontalAlignment = HorizontalAlignment.Right, Background = new SolidColorBrush(Color.FromRgb(252, 238, 10)), Foreground = Brushes.Black, FontWeight = FontWeights.Bold, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
            var painel = new StackPanel(); painel.Children.Add(caixa); painel.Children.Add(ok);
            var janela = new Window { Title = titulo, Width = 320, Height = 150, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this, ResizeMode = ResizeMode.NoResize, Background = new SolidColorBrush(Color.FromRgb(18, 18, 18)), Content = painel };
            string resultado = null;
            ok.Click += (s2, e2) => { resultado = caixa.Text.Trim(); janela.Close(); };
            caixa.KeyDown += (s2, e2) => { if (e2.Key == Key.Enter) { resultado = caixa.Text.Trim(); janela.Close(); } };
            janela.ShowDialog();
            return string.IsNullOrWhiteSpace(resultado) ? null : resultado;
        }
        private void NovaPasta_Click(object sender, RoutedEventArgs e)
        {
            string nome = PedirNomePasta("Nova pasta", "");
            if (nome == null) return;
            var pastas = CarregarPastas();
            string id = "Pasta_" + DateTime.Now.Ticks;
            pastas.Add((id, nome)); SalvarPastas(pastas); AtualizarHome();
        }
        private void RenomearPasta(string categoria, string nomeAtual)
        {
            string nome = PedirNomePasta("Renomear pasta", nomeAtual);
            if (nome == null) return;
            var pastas = CarregarPastas();
            for (int i = 0; i < pastas.Count; i++) if (pastas[i].Item1 == categoria) pastas[i] = (categoria, nome);
            SalvarPastas(pastas); AtualizarHome();
        }
        private void RemoverPasta(string categoria, string nome)
        {
            var pastas = CarregarPastas();
            if (pastas.Count <= 1) { MessageBox.Show("Precisa sobrar pelo menos uma pasta.", "Janelinha"); return; }
            if (MessageBox.Show("Remover a pasta " + nome + "? Os programas dela vão para outra pasta, nada é desinstalado.", "Janelinha", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            pastas.RemoveAll(x => x.Item1 == categoria);
            string destino = pastas[0].Item1;
            foreach (var a in _todosApps.Where(a => a.Categoria == categoria)) a.Categoria = destino;
            SalvarApps(); SalvarPastas(pastas);
            if (_pastaHomeAtual == categoria) _pastaHomeAtual = null;
            AtualizarHome();
        }

        // Area de fixados embaixo da HOME
        private System.Collections.Generic.List<string> CarregarFixados()
        {
            try
            {
                string caminho = Path.Combine(PastaPrograma, "fixados.json");
                if (File.Exists(caminho)) return JsonSerializer.Deserialize<System.Collections.Generic.List<string>>(File.ReadAllText(caminho)) ?? new();
            } catch { }
            return new System.Collections.Generic.List<string>();
        }
        private void SalvarFixados(System.Collections.Generic.List<string> lista)
        {
            try { File.WriteAllText(Path.Combine(PastaPrograma, "fixados.json"), JsonSerializer.Serialize(lista)); } catch { }
        }
        private void BotaoFixar_Click(object sender, RoutedEventArgs e)
        {
            string caminho = (string)((Button)sender).Tag;
            var lista = CarregarFixados();
            if (!lista.Contains(caminho)) { lista.Add(caminho); SalvarFixados(lista); }
            MontarFixados();
        }
        private void MontarFixados()
        {
            AreaFixados.Children.Clear();
            foreach (string caminho in CarregarFixados())
            {
                var app = _todosApps.FirstOrDefault(a => a.Caminho == caminho);
                if (app == null) continue;
                var conteudo = new StackPanel();
                conteudo.Children.Add(new Image { Source = app.Icone, Width = 36, Height = 36 });
                conteudo.Children.Add(new TextBlock { Text = app.Nome, Foreground = Brushes.White, FontSize = 10, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap });
                var botao = new Button { Content = conteudo, Width = 76, Height = 72, Margin = new Thickness(0, 0, 8, 4), Background = new SolidColorBrush(Color.FromRgb(26,26,26)), BorderThickness = new Thickness(0), Cursor = Cursors.Hand, Tag = caminho };
                botao.Click += BotaoApp_Click;
                var grade = new Grid();
                grade.Children.Add(botao);
                var remover = new Button { Content = "✕", Width = 18, Height = 18, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 10, 0), Background = new SolidColorBrush(Color.FromRgb(51,51,51)), Foreground = new SolidColorBrush(Color.FromRgb(170,170,170)), BorderThickness = new Thickness(0), Cursor = Cursors.Hand, FontSize = 9, Tag = caminho };
                remover.Click += (s2, e2) => { var l = CarregarFixados(); l.Remove(caminho); SalvarFixados(l); MontarFixados(); };
                grade.Children.Add(remover);
                AreaFixados.Children.Add(grade);
            }
            var btnPin = new Button { Content = "📌", Width = 52, Height = 72, Margin = new Thickness(0, 0, 8, 4), Background = new SolidColorBrush(Color.FromRgb(26,26,26)), Foreground = Brushes.White, FontSize = 18, BorderThickness = new Thickness(0), Cursor = Cursors.Hand, ToolTip = "Fixar um programa" };
            btnPin.Click += FixarPelaArea_Click;
            AreaFixados.Children.Add(btnPin);
        }

        private void FixarPelaArea_Click(object sender, RoutedEventArgs e)
        {
            var dialogo = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Escolha um programa para fixar",
                Filter = "Programas e atalhos (*.exe;*.lnk)|*.exe;*.lnk|Todos os arquivos (*.*)|*.*",
                Multiselect = true
            };
            if (dialogo.ShowDialog() != true) return;
            var fixados = CarregarFixados();
            foreach (string caminho in dialogo.FileNames)
            {
                if (!_todosApps.Any(a => a.Caminho == caminho))
                {
                    var novo = new Jogo { Nome = Path.GetFileNameWithoutExtension(caminho), Caminho = caminho, Categoria = Classificar(Path.GetFileNameWithoutExtension(caminho), caminho) };
                    novo.Icone = PegarIcone(novo);
                    _todosApps.Add(novo);
                }
                if (!fixados.Contains(caminho)) fixados.Add(caminho);
            }
            SalvarApps(); SalvarFixados(fixados); AtualizarHome(); MontarFixados();
        }

        // Area de codigo para criar temas (passo 1: editor + terminal)
        private void BtnAreaCodigo_Click(object sender, RoutedEventArgs e)
        {
            var aviso = MessageBox.Show(
                "Nesta área você cria temas escrevendo código.\n\n" +
                "Cuidado ao baixar código de outras pessoas: um código malicioso pode fazer qualquer coisa no seu PC, não só mudar o visual da Janelinha. Só use código de quem você confia e, se souber, leia antes de rodar.\n\n" +
                "Quer entrar mesmo assim?",
                "Janelinha - área de código", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (aviso != MessageBoxResult.Yes) return;
            AbrirAreaCodigo();
        }
        private void AbrirAreaCodigo()
        {
            var editor = new TextBox
            {
                AcceptsReturn = true, AcceptsTab = true, FontFamily = new FontFamily("Consolas"), FontSize = 13,
                Background = new SolidColorBrush(Color.FromRgb(22,22,22)), Foreground = Brushes.White,
                BorderThickness = new Thickness(0), Padding = new Thickness(10), Margin = new Thickness(12,12,12,8),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = "// Código livre em C#: declare os campos como public static string\n// Ex.: public static string Nome = \"Meu tema\";\n// Tema por código - C#, TypeScript, JavaScript, Python ou CSS\n// Exemplos: Nome = \"Meu tema\";  |  nome: \"Meu tema\",  |  --fundo: #101820;\nNome = \"Meu tema\";\nFundo = \"#101820\";\nBorda = \"#00D4FF\";\nLateral = \"#16202A\";\nTexto = \"white\";\nDestaque = \"#00D4FF\";"
            };
            var saida = new TextBox
            {
                IsReadOnly = true, FontFamily = new FontFamily("Consolas"), FontSize = 12,
                Background = new SolidColorBrush(Color.FromRgb(10,10,10)), Foreground = new SolidColorBrush(Color.FromRgb(140,255,170)),
                BorderThickness = new Thickness(0), Padding = new Thickness(10), Margin = new Thickness(12,0,12,8), Height = 130,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = "Terminal da Janelinha. Digite um comando embaixo e aperte Enter."
            };
            var comando = new TextBox
            {
                FontFamily = new FontFamily("Consolas"), FontSize = 13, Height = 34,
                Background = new SolidColorBrush(Color.FromRgb(26,26,26)), Foreground = Brushes.White,
                BorderThickness = new Thickness(0), Padding = new Thickness(10,7,10,7), Margin = new Thickness(12,0,12,12)
            };
            comando.KeyDown += (s2, e2) =>
            {
                if (e2.Key != Key.Enter) return;
                string cmd = comando.Text.Trim();
                if (cmd.Length == 0) return;
                comando.Text = "";
                saida.AppendText("\n> " + cmd + "\n");
                try
                {
                    var processo = new System.Diagnostics.Process
                    {
                        StartInfo = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c " + cmd)
                        {
                            RedirectStandardOutput = true, RedirectStandardError = true,
                            UseShellExecute = false, CreateNoWindow = true,
                            WorkingDirectory = PastaPrograma
                        }
                    };
                    processo.Start();
                    string texto = processo.StandardOutput.ReadToEnd() + processo.StandardError.ReadToEnd();
                    processo.WaitForExit();
                    saida.AppendText(texto.Length > 0 ? texto : "(sem saída)\n");
                }
                catch (Exception ex) { saida.AppendText("Erro: " + ex.Message + "\n"); }
                saida.ScrollToEnd();
            };
            var btnAplicar = new Button { Content = "▶ APLICAR TEMA", Height = 38, Margin = new Thickness(12, 0, 12, 8), Background = new SolidColorBrush(Color.FromRgb(252, 238, 10)), Foreground = Brushes.Black, FontWeight = FontWeights.Bold, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
            btnAplicar.Click += (s2, e2) =>
            {
                if (DetectarLinguagem(editor.Text) == "C#")
                    AplicarCodigoLivreCSharp(editor.Text, saida);
                else
                    AplicarTemaPorCodigo(editor.Text, saida);
            };
            var rotuloLinguagem = new TextBlock { Text = "C#", Foreground = new SolidColorBrush(Color.FromRgb(136,136,136)), FontSize = 11, FontWeight = FontWeights.Bold, Margin = new Thickness(12, 10, 12, 0) };
            editor.TextChanged += (s2, e2) => rotuloLinguagem.Text = DetectarLinguagem(editor.Text);
            var painel = new DockPanel();
            DockPanel.SetDock(rotuloLinguagem, Dock.Top);
            painel.Children.Add(rotuloLinguagem);
            DockPanel.SetDock(btnAplicar, Dock.Bottom);
            DockPanel.SetDock(comando, Dock.Bottom);
            DockPanel.SetDock(saida, Dock.Bottom);
            painel.Children.Add(btnAplicar);
            painel.Children.Add(comando);
            painel.Children.Add(saida);
            painel.Children.Add(editor);
            var janela = new Window
            {
                Title = "Janelinha - criar tema por código", Width = 820, Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this,
                Background = new SolidColorBrush(Color.FromRgb(18,18,18)), Content = painel
            };
            janela.Show();
        }

        private void AplicarTemaPorCodigo(string codigo, TextBox saida)
        {
            string Pegar(string campo)
            {
                var m = System.Text.RegularExpressions.Regex.Match(codigo, campo + @"(?:\s*:\s*string)?\s*[:=]\s*[""']([^""']+)[""']");
                return m.Success ? m.Groups[1].Value : null;
            }
            string PegarCss(string campo)
            {
                var m = System.Text.RegularExpressions.Regex.Match(codigo, "--" + campo + @"\s*:\s*([^;\s]+)");
                return m.Success ? m.Groups[1].Value : null;
            }
            string nome = Pegar("Nome") ?? Pegar("nome") ?? "Tema por código";
            var tema = new TemaCriado
            {
                Id = "CRIADO_" + DateTime.Now.Ticks,
                Nome = nome,
                CorFundo = Pegar("Fundo") ?? Pegar("fundo") ?? PegarCss("fundo") ?? "#121212",
                CorBorda = Pegar("Borda") ?? Pegar("borda") ?? PegarCss("borda") ?? "#444444",
                CorSidebar = Pegar("Lateral") ?? Pegar("lateral") ?? PegarCss("lateral") ?? "#1A1A1A",
                CorTexto = Pegar("Texto") ?? Pegar("texto") ?? PegarCss("texto") ?? "white",
                CorDestaque = Pegar("Destaque") ?? Pegar("destaque") ?? PegarCss("destaque") ?? "#4DB8FF"
            };
            _temasCriados.Add(tema);
            RegistrarTemaCriado(tema);
            SalvarTemasCriados();
            RecriarBotoesMeusTemas();
            AplicarTema(tema.Id);
            saida.AppendText("\nTema \"" + nome + "\" aplicado e salvo em MEUS TEMAS.\n");
            saida.ScrollToEnd();
        }

        private string DetectarLinguagem(string codigo)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(codigo, @"--[a-zA-Z-]+\s*:")) return "CSS";
            if (System.Text.RegularExpressions.Regex.IsMatch(codigo, @":\s*string\b") || codigo.Contains("interface ")) return "TYPESCRIPT";
            if (System.Text.RegularExpressions.Regex.IsMatch(codigo, @"\b(nome|fundo|borda|lateral|texto|destaque)\s*:\s*[""']")) return "JAVASCRIPT";
            if (codigo.Contains("'")) return "PYTHON";
            if (codigo.Contains("using System") || codigo.Contains("namespace ") || codigo.Contains("partial class")) return "C#";
            if (System.Text.RegularExpressions.Regex.IsMatch(codigo, @"\b(Nome|Fundo|Borda|Lateral|Texto|Destaque)\s*=")) return "C#";
            return "CÓDIGO";
        }

        private void AplicarCodigoLivreCSharp(string codigo, TextBox saida)
        {
            try
            {
                string pastaProjeto = null;
                var dir = new DirectoryInfo(PastaPrograma);
                while (dir != null)
                {
                    if (dir.GetFiles("*.csproj").Length > 0) { pastaProjeto = dir.FullName; break; }
                    dir = dir.Parent;
                }
                if (pastaProjeto == null)
                {
                    saida.AppendText("\nNao achei a pasta do projeto. Rode pelo dotnet run na pasta da Janelinha.\n");
                    saida.ScrollToEnd(); return;
                }
                string arquivo = Path.Combine(pastaProjeto, "MainWindow.TemaCodigo.cs");
                string conteudo = codigo.Contains("partial class") ? codigo :
                    "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Threading.Tasks;\nusing System.Windows;\nusing System.Windows.Controls;\nusing System.Windows.Input;\nusing System.Windows.Media;\nusing System.Windows.Media.Animation;\n\nnamespace MeuDesktop\n{\n    public partial class MainWindow\n    {\n" + codigo + "\n    }\n}\n";
                // Renomeia metodos para nao duplicar tema que ja existe no projeto
                conteudo = System.Text.RegularExpressions.Regex.Replace(conteudo,
                    @"\b(AbrirJanelinha\w*|AplicarVisual\w*|ColocarTelaAtualEmJapones|TraduzirTelaAtual|RestaurarPortuguesTemas|AplicarCoresTexto|CriarPalitinhosMiranha|MainWindow_MouseMove|RadarDesligado|RadarLigado)\b", "$1Codigo");
                // Registra o tema colado na lista MEUS TEMAS
                var mVisual = System.Text.RegularExpressions.Regex.Match(conteudo, @"AplicarVisual(\w+)Codigo");
                var mAbrir = System.Text.RegularExpressions.Regex.Match(conteudo, @"AbrirJanelinha(\w+)Codigo");
                string nomeTema = mVisual.Success ? mVisual.Groups[1].Value : "Codigo";
                conteudo += "\nnamespace MeuDesktop { public partial class MainWindow { private bool _temaCodigoRegistrado; private void RegistrarTemaCodigo() { if (_temaCodigoRegistrado) return; _temaCodigoRegistrado = true; Temas.Add(new TemaDef { Id = \"CODIGO_" + nomeTema.ToUpper() + "\", Nome = \"" + nomeTema + " (codigo)\", NomeJapones = \"" + nomeTema + "\", CorBotao = \"#FF222222\", CorTextoBotao = \"White\", CorAtivo = \"#FF4DB8FF\", AplicarVisual = " + (mVisual.Success ? "AplicarVisual" + nomeTema + "Codigo" : "() => { }") + ", Abrir = " + (mAbrir.Success ? "AbrirJanelinha" + nomeTema + "Codigo" : "null") + " }); } } }\n";
                File.WriteAllText(arquivo, conteudo);
                saida.AppendText("\nCodigo gravado em MainWindow.TemaCodigo.cs. Recompilando a Janelinha...\n");
                var processo = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo("dotnet", "build -v q --nologo -o bin\\TemaCodigo")
                    {
                        RedirectStandardOutput = true, RedirectStandardError = true,
                        UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = pastaProjeto
                    }
                };
                processo.Start();
                string texto = processo.StandardOutput.ReadToEnd() + processo.StandardError.ReadToEnd();
                processo.WaitForExit();
                if (processo.ExitCode != 0)
                {
                    saida.AppendText("\nErro no codigo:\n" + texto + "\n");
                    try { File.Delete(arquivo); } catch { }
                }
                else
                {
                    saida.AppendText("\nCompilou sem erros. Reabrindo a Janelinha com o tema novo...\n");
                    saida.ScrollToEnd();
                    System.Threading.Tasks.Task.Delay(800).ContinueWith(_ => Dispatcher.Invoke(() =>
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul && dotnet run")
                        {
                            WorkingDirectory = pastaProjeto, CreateNoWindow = true, UseShellExecute = false
                        });
                        System.Windows.Application.Current.Shutdown();
                    }));
                }
            }
            catch (Exception ex) { saida.AppendText("\nErro: " + ex.Message + "\n"); }
            saida.ScrollToEnd();
        }
        private string PrepararCodigoTema(string codigo)
        {
            bool tinhaEmbrulho = codigo.Contains("partial class");
            // Tira embrulhos de arquivo de tema embutido
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo, @"(?m)^\s*using [^;]+;\s*$", "");
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo, @"namespace\s+\w+\s*\{", "");
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo, @"public\s+partial\s+class\s+MainWindow\s*\{", "");
            // Pecas da janela sem janela. na frente ganham o prefixo
            string[] pecas = { "AreaConteudo", "AreaFixados", "BarraCyber", "BarraManga", "BarraMiniLoading", "BarraMiranhaBorder", "BootOverlay", "BotoesBarra", "BtnAreaCodigo", "BtnConfig", "BtnExpandir", "BtnFechar", "BtnHome", "BtnMinimizar", "BtnNovoTema", "BtnPadraoAtalhos", "BtnPerfis", "BtnSalvarAtalhos", "BtnVoltarPastas", "ChkTemLoading", "CmbEstiloLoading", "CmbVelocidadeLoading", "ConteudoPrincipal", "GiroMiranha", "GiroMiranha2", "GradeBarra", "ImgPixelArtTema", "ImgTema", "ListaHome", "MainBorder", "MangaOverlay", "MiniGiro", "MiniMiranhaBall", "MiniTelaLoading", "MiranhaBarraWrap", "MiranhaLoadingRow", "MiranhaOverlay", "MiranhaTicksPanel", "PainelAtalhos", "PainelCores", "PainelEditar", "PainelEditorTema", "PainelLoading", "PainelMeusTemas", "PainelTemas", "PastasDestino", "PastasHome", "RadarBotaoBase", "RadarCursorLayer", "RadarCursorTri", "RadarGridCanvas", "RadarLayer", "RadarPulse1", "RadarPulse2", "RadarTopButton", "RadarTopButtonWrap", "Sidebar", "SldVelocidadeLoading", "TelaConfig", "TelaHome", "TelaPerfis", "TxtAtalhoAbrir", "TxtAtalhoExpandir", "TxtAtalhoFechar", "TxtAtalhoMinimizar", "TxtBuscaHome", "TxtConfigStatus", "TxtCorBorda", "TxtCorDestaque", "TxtCorFundo", "TxtCorSidebar", "TxtCorTexto", "TxtCyberPct", "TxtEstiloLabel", "TxtMangaJap", "TxtMangaPct", "TxtMangaPt", "TxtMeusTemasLabel", "TxtMiniLoading", "TxtMiniLoadingPct", "TxtMiranhaLoading", "TxtMiranhaPct", "TxtNomeTema", "TxtPerfilAtual", "TxtSemMeusTemas", "TxtSystemOnline", "TxtTextoLoading", "TxtTitulo" };
            foreach (string peca in pecas)
                codigo = System.Text.RegularExpressions.Regex.Replace(codigo, @"(?<![\w.])" + peca + @"\b", "janela." + peca);
            // Metodo de visual do tema vira o Aplicar
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo,
                @"(private|public|protected|internal)?\s*(async\s+)?(void|Task)\s+AplicarVisual\w*\s*\(\s*\)",
                "public static async Task Aplicar(MainWindow janela)");
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo,
                @"(private|public|protected|internal)?\s*(async\s+)?(void|Task)\s+Abrir\w*\s*\(\s*\)",
                "public static async Task AbrirTema(MainWindow janela)");
            // Membros de instancia viram static dentro da classe Tema
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo, @"(?m)^(\s*)(private|protected|internal)\s+(?!static)(async\s+)?", "$1$2 static $3");
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo, @"\bthis\.", "janela.");
            codigo = System.Text.RegularExpressions.Regex.Replace(codigo, @"\.Begin\(this,", ".Begin(janela,");
            string aparado = codigo.TrimEnd();
            for (int i = 0; tinhaEmbrulho && i < 2 && aparado.EndsWith("}"); i++)
                aparado = aparado.Substring(0, aparado.Length - 1).TrimEnd();
            return aparado;
        }
    }
}