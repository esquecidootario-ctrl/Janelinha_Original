using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;

namespace MeuDesktop
{
    // Molde de tema: a ficha que cada tema apresenta ao nucleo.
    // O nucleo consulta esta lista em vez de conhecer cada tema pelo nome.
    public class TemaDef
    {
        public string Id;
        public string Nome;
        public Action AplicarVisual;
        public Func<Task> Abrir; // null = abertura simples do nucleo
        public string NomeJapones;
        public string CorBotao;
        public string CorTextoBotao;
        public Button Botao;
        public string CorAtivo;
    }

    public partial class MainWindow
    {
        private List<TemaDef> _temas;
        private List<TemaDef> Temas => _temas ??= new List<TemaDef>
        {
            new TemaDef { Id = "ORIGINAL_DEFAULT", CorAtivo = "#FF4DB8FF", NomeJapones = "1. オリジナル", CorBotao = "#FF222222", CorTextoBotao = "White", Nome = "1. ORIGINAL_DEFAULT", AplicarVisual = AplicarVisualOriginal, Abrir = null },
            new TemaDef { Id = "CYBERPUNK", CorAtivo = "#FFFCEE0A", NomeJapones = "2. サイバーパンク", CorBotao = "#FFFCEE0A", CorTextoBotao = "Black", Nome = "2. CYBERPUNK", AplicarVisual = AplicarVisualCyberpunk, Abrir = AbrirJanelinhaCyberpunk },
            new TemaDef { Id = "MANGA", CorAtivo = "#FF4DB8FF", NomeJapones = "3. マンガ", CorBotao = "#FFFFFFFF", CorTextoBotao = "Black", Nome = "3. MANGÁ", AplicarVisual = AplicarVisualManga, Abrir = AbrirJanelinhaManga },
            new TemaDef { Id = "MIRANHA", CorAtivo = "#FF00D4FF", NomeJapones = "4. スパイダーマン", CorBotao = "#FF222222", CorTextoBotao = "White", Nome = "4. MIRANHA", AplicarVisual = AplicarVisualMiranha, Abrir = AbrirJanelinhaMiranha },
            new TemaDef { Id = "RADAR", CorAtivo = "#FF00FF88", NomeJapones = "5. レーダー", CorBotao = "#FF222222", CorTextoBotao = "White", Nome = "5. RADAR", AplicarVisual = AplicarVisualRadar, Abrir = () => { AbrirJanelinhaRadar(); return Task.CompletedTask; } },
        };

        private TemaDef TemaAtualDef => Temas.FirstOrDefault(t => t.Id == _temaAtual);

        // ---- Temas criados dentro do programa (sem codigo, sem IA) ----
        public class TemaCriado
        {
            public string Id { get; set; } = "";
            public string Nome { get; set; } = "Meu tema";
            public string CorFundo { get; set; } = "#E6121212";
            public string CorBorda { get; set; } = "#FF333333";
            public string CorSidebar { get; set; } = "#FF1A1A1A";
            public string CorTexto { get; set; } = "#FFFFFFFF";
            public string CorDestaque { get; set; } = "#FFFFFFFF";
            public bool TemLoading { get; set; } = false;
            public string TextoLoading { get; set; } = "CARREGANDO...";
            public string EstiloLoading { get; set; } = "Barra";
            public string VelocidadeLoading { get; set; } = "Normal";
            public double VelocidadeNumero { get; set; } = 1.5;
            public List<string> PixelArt { get; set; } = new();
            public List<string> PixelArtQuadro2 { get; set; } = new();
            public bool PixelArtAnimada { get; set; } = false;
            public string ImagemPequena { get; set; } = "";
            public string ImagemGrande { get; set; } = "";
        }
        private List<TemaCriado> _temasCriados = new();
        private TemaCriado _temaEditando;
        private bool _excluindoTemaCodigo;
        private string CaminhoTemasCriados => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "temas-criados.json");

        private void CarregarTemasCriados()
        {
            try { if (File.Exists(CaminhoTemasCriados)) _temasCriados = JsonSerializer.Deserialize<List<TemaCriado>>(File.ReadAllText(CaminhoTemasCriados)) ?? new(); } catch { }
            foreach (var criado in _temasCriados) RegistrarTemaCriado(criado);
            try { GetType().GetMethod("RegistrarTemaCodigo", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(this, null); } catch { }
        }
        private void SalvarTemasCriados() { try { File.WriteAllText(CaminhoTemasCriados, JsonSerializer.Serialize(_temasCriados, new JsonSerializerOptions { WriteIndented = true })); } catch { } }

        private void RegistrarTemaCriado(TemaCriado criado)
        {
            Temas.Add(new TemaDef
            {
                Id = criado.Id, Nome = criado.Nome, NomeJapones = criado.Nome,
                CorBotao = ResolverCor(criado.CorSidebar), CorTextoBotao = "White", CorAtivo = ResolverCor(criado.CorDestaque),
                AplicarVisual = () => AplicarVisualTemaCriado(criado), Abrir = () => AbrirTemaCriado(criado)
            });
        }

        // Nomes de cor em portugues aceitos no editor, alem do hex.
        private static readonly Dictionary<string, string> CoresPorNome = new()
        {
            ["preto"]="#FF000000",["branco"]="#FFFFFFFF",["cinza"]="#FF808080",["cinza claro"]="#FFD3D3D3",["cinza escuro"]="#FF404040",
            ["vermelho"]="#FFFF0000",["vermelho escuro"]="#FF8B0000",["laranja"]="#FFFFA500",["laranja avermelhado"]="#FFFF4500",["amarelo"]="#FFFFFF00",
            ["amarelo ouro"]="#FFFFD700",["verde"]="#FF008000",["verde claro"]="#FF90EE90",["verde escuro"]="#FF006400",["verde neon"]="#FF00FF88",
            ["azul"]="#FF0000FF",["azul claro"]="#FFADD8E6",["azul celeste"]="#FF87CEEB",["azul escuro"]="#FF00008B",["azul marinho"]="#FF001F3F",
            ["ciano"]="#FF00FFFF",["turquesa"]="#FF40E0D0",["roxo"]="#FF800080",["violeta"]="#FF8A2BE2",["lilás"]="#FFC8A2C8",["lilas"]="#FFC8A2C8",
            ["rosa"]="#FFFFC0CB",["rosa choque"]="#FFFF1493",["magenta"]="#FFFF00FF",["marrom"]="#FF8B4513",["bege"]="#FFF5F5DC",
            ["vermelho claro"]="#FFFF6666",["vinho"]="#FF722F37",["bordô"]="#FF800020",["bordo"]="#FF800020",["salmão"]="#FFFA8072",["salmao"]="#FFFA8072",
            ["coral"]="#FFFF7F50",["pêssego"]="#FFFFDAB9",["pessego"]="#FFFFDAB9",["laranja claro"]="#FFFFB347",["laranja escuro"]="#FFFF8C00",
            ["âmbar"]="#FFFFBF00",["ambar"]="#FFFFBF00",["amarelo claro"]="#FFFFFF99",["amarelo escuro"]="#FFCCCC00",["limão"]="#FFBFFF00",["limao"]="#FFBFFF00",
            ["verde água"]="#FF00FFC8",["verde agua"]="#FF00FFC8",["verde musgo"]="#FF8A9A5B",["verde oliva"]="#FF808000",["verde bandeira"]="#FF009B3A",
            ["azul royal"]="#FF4169E1",["azul petróleo"]="#FF005F6B",["azul petroleo"]="#FF005F6B",["azul gelo"]="#FFD6EAF8",["azul bebê"]="#FF89CFF0",["azul bebe"]="#FF89CFF0",
            ["índigo"]="#FF4B0082",["indigo"]="#FF4B0082",["roxo escuro"]="#FF4B0082",["roxo claro"]="#FFB19CD9",["lavanda"]="#FFE6E6FA",
            ["rosa claro"]="#FFFFB6C1",["rosa escuro"]="#FFC2185B",["pink"]="#FFFF69B4",["fúcsia"]="#FFFF00FF",["fucsia"]="#FFFF00FF",
            ["marrom claro"]="#FFC19A6B",["marrom escuro"]="#FF5C3317",["chocolate"]="#FF7B3F00",["café"]="#FF6F4E37",["cafe"]="#FF6F4E37",
            ["areia"]="#FFC2B280",["creme"]="#FFFFFDD0",["marfim"]="#FFFFFFF0",["gelo"]="#FFF0F8FF",["grafite"]="#FF383838",
            ["chumbo"]="#FF2F4F4F",["ardósia"]="#FF708090",["ardosia"]="#FF708090",["bronze"]="#FFCD7F32",["cobre"]="#FFB87333",
            ["dourado"]="#FFDAA520",["prata"]="#FFC0C0C0",["transparente"]="#00000000",
        };

        private string ResolverCor(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "#FF4DB8FF";
            string chave = texto.Trim().ToLower();
            if (CoresPorNome.TryGetValue(chave, out var hex)) return hex;
            try { ColorConverter.ConvertFromString(texto.Trim()); return texto.Trim(); }
            catch { return "#FF4DB8FF"; }
        }

        private SolidColorBrush Pincel(string hex, string padrao)
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(ResolverCor(hex))); }
            catch { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(padrao)); }
        }

        private void AplicarVisualTemaCriado(TemaCriado criado)
        {
            MainBorder.Visibility = Visibility.Visible;
            MainBorder.CornerRadius = new CornerRadius(12);
            MainBorder.Background = Pincel(criado.CorFundo, "#E6121212");
            MainBorder.BorderBrush = Pincel(criado.CorBorda, "#FF4DB8FF");
            MainBorder.BorderThickness = new Thickness(2);
            Sidebar.CornerRadius = new CornerRadius(12, 0, 0, 12);
            Sidebar.Background = Pincel(criado.CorSidebar, "#FF1A1A1A");
            BootOverlay.Visibility = Visibility.Collapsed; MangaOverlay.Visibility = Visibility.Collapsed; MiranhaOverlay.Visibility = Visibility.Collapsed;
            TxtTitulo.Foreground = Pincel(criado.CorTexto, "#FFFFFFFF");
            MostrarPixelArtTema(criado);
            MostrarImagemTema(criado);
        }

        private void RecriarBotoesMeusTemas()
        {
            PainelMeusTemas.Children.Clear();
            TxtSemMeusTemas.Visibility = _temasCriados.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var criado in _temasCriados)
            {
                var ficha = Temas.FirstOrDefault(x => x.Id == criado.Id);
                if (ficha == null) continue;
                ficha.Nome = criado.Nome; ficha.NomeJapones = criado.Nome;
                ficha.CorBotao = ResolverCor(criado.CorSidebar); ficha.CorAtivo = ResolverCor(criado.CorDestaque);
                var botao = new Button
                {
                    Content = criado.Nome, Height = 32, Margin = new Thickness(0, 0, 0, 6),
                    Background = Pincel(criado.CorSidebar, "#FF222222"), Foreground = Brushes.White,
                    BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand
                };
                string id = criado.Id;
                botao.Click += (s, e) => AplicarTema(id);
                ficha.Botao = botao;
                var alvo = criado;
                PainelMeusTemas.Children.Add(LinhaTemaComCadeado(botao, () => AbrirEditorTema(alvo)));
            }
        }

        private void AbrirEditorTema(TemaCriado criado)
        {
            _excluindoTemaCodigo = false;
            _temaEditando = criado;
            TxtNomeTema.Text = criado.Nome;
            TxtCorFundo.Text = criado.CorFundo; TxtCorBorda.Text = criado.CorBorda;
            TxtCorSidebar.Text = criado.CorSidebar; TxtCorTexto.Text = criado.CorTexto;
            TxtCorDestaque.Text = criado.CorDestaque;
            ChkTemLoading.IsChecked = criado.TemLoading;
            TxtTextoLoading.Text = criado.TextoLoading;
            foreach (ComboBoxItem item in CmbEstiloLoading.Items) if ((string)item.Content == criado.EstiloLoading) CmbEstiloLoading.SelectedItem = item;
            CmbVelocidadeLoading.Text = criado.VelocidadeNumero.ToString("0,00", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + "x";
            SldVelocidadeLoading.Value = Math.Max(0.25, Math.Min(3, criado.VelocidadeNumero));
            AtualizarMiniTelaLoading(criado);
        }

        private void BtnNovoTema_Click(object sender, RoutedEventArgs e)
        {
            var novo = new TemaCriado { Id = "CRIADO_" + DateTime.Now.Ticks, Nome = "Meu tema " + (_temasCriados.Count + 1) };
            _temasCriados.Add(novo); RegistrarTemaCriado(novo); SalvarTemasCriados();
            RecriarBotoesMeusTemas(); AbrirEditorTema(novo); AplicarTema(novo.Id); PainelEditorTema.Visibility = Visibility.Visible;
        }

        private void PrepararSugestoesCores()
        {
            var sugestoes = CoresPorNome.Keys.OrderBy(x => x).Concat(CoresPorNome.Values.Distinct()).ToList();
            foreach (var caixa in new[] { TxtCorFundo, TxtCorBorda, TxtCorSidebar, TxtCorTexto, TxtCorDestaque })
            {
                caixa.ItemsSource = sugestoes;
            }
        }

        private void EditorTema_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_temaEditando == null) return;
            _temaEditando.Nome = TxtNomeTema.Text;
            if (!string.IsNullOrWhiteSpace(TxtCorFundo.Text)) _temaEditando.CorFundo = TxtCorFundo.Text.Trim();
            if (!string.IsNullOrWhiteSpace(TxtCorBorda.Text)) _temaEditando.CorBorda = TxtCorBorda.Text.Trim();
            if (!string.IsNullOrWhiteSpace(TxtCorSidebar.Text)) _temaEditando.CorSidebar = TxtCorSidebar.Text.Trim();
            if (!string.IsNullOrWhiteSpace(TxtCorTexto.Text)) _temaEditando.CorTexto = TxtCorTexto.Text.Trim();
            if (!string.IsNullOrWhiteSpace(TxtCorDestaque.Text)) _temaEditando.CorDestaque = TxtCorDestaque.Text.Trim();
            if (_temaAtual == _temaEditando.Id) AplicarVisualTemaCriado(_temaEditando); // previa ao vivo
        }

        private void BtnSalvarTema_Click(object sender, RoutedEventArgs e)
        {
            if (_temaEditando == null) return;
            SalvarTemasCriados(); RecriarBotoesMeusTemas(); AplicarTema(_temaEditando.Id); AtualizarMiniTelaLoading(_temaEditando);
        }

        private void BtnExcluirTema_Click(object sender, RoutedEventArgs e)
        {
            // Tema por codigo vive no arquivo MainWindow.TemaCodigo.cs:
            // excluir e apagar esse arquivo e reabrir sem ele, igual a criacao.
            if (_excluindoTemaCodigo)
            {
                try
                {
                    string pastaProjeto = null;
                    var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
                    while (dir != null)
                    {
                        if (dir.GetFiles("*.csproj").Length > 0) { pastaProjeto = dir.FullName; break; }
                        dir = dir.Parent;
                    }
                    if (pastaProjeto == null)
                    {
                        MessageBox.Show("Nao achei a pasta do projeto. Rode pelo dotnet run na pasta da Janelinha.", "Janelinha");
                        return;
                    }
                    string arquivo = Path.Combine(pastaProjeto, "MainWindow.TemaCodigo.cs");
                    if (File.Exists(arquivo)) File.Delete(arquivo);
                    _excluindoTemaCodigo = false;
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul && dotnet run")
                    {
                        WorkingDirectory = pastaProjeto, CreateNoWindow = true, UseShellExecute = false
                    });
                    System.Windows.Application.Current.Shutdown();
                }
                catch (Exception ex) { MessageBox.Show("Não consegui excluir o tema por código:\n" + ex.Message, "Janelinha"); }
                return;
            }
            if (_temaEditando == null) return;
            _temasCriados.Remove(_temaEditando);
            Temas.RemoveAll(x => x.Id == _temaEditando.Id);
            _temaEditando = null; SalvarTemasCriados(); RecriarBotoesMeusTemas();
            AplicarTema("ORIGINAL_DEFAULT");
        }

        // Os botoes da lista de temas nascem das fichas, nao do XAML.
        private void CriarBotoesTemas()
        {
            foreach (var tema in Temas.Where(x => !x.Id.StartsWith("CRIADO_")))
            {
                var botao = new Button
                {
                    Content = tema.Nome,
                    Height = 32,
                    Margin = new Thickness(0, 0, 0, 6),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(tema.CorBotao)),
                    Foreground = tema.CorTextoBotao == "Black" ? Brushes.Black : Brushes.White,
                    FontWeight = tema.CorTextoBotao == "Black" ? FontWeights.Bold : FontWeights.Normal,
                    BorderThickness = new Thickness(0),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                string id = tema.Id;
                botao.Click += (s, e) => AplicarTema(id);
                tema.Botao = botao;
                PainelTemas.Children.Add(LinhaTemaComCadeado(botao, () =>
                {
                    _excluindoTemaCodigo = id.StartsWith("CODIGO_");
                    if (_excluindoTemaCodigo) _temaEditando = null;
                }));
            }
        }

        // ---- Grafico de cores (color picker): quadrado saturacao/brilho + faixa de matiz ----
        private double _matiz = 0, _saturacao = 1, _brilho = 1;
        private ComboBox _caixaAlvoCor;
        private Window _janelaCor;
        private Image _imgQuadradoCor;
        private TextBlock _txtHexCor;
        private Border _previaCor;
        private System.Windows.Shapes.Ellipse _bolinhaCor;
        private Border _tracoMatiz;

        private void AbrirGraficoCor(ComboBox caixa)
        {
            _caixaAlvoCor = caixa;
            try
            {
                var c = (Color)ColorConverter.ConvertFromString(ResolverCor(caixa.Text.Trim()));
                RgbParaHsv(c, out _matiz, out _saturacao, out _brilho);
            } catch { }
            if (_janelaCor != null) { _janelaCor.Activate(); AtualizarGraficoCor(); return; }
            _imgQuadradoCor = new Image { Width = 280, Height = 280, Cursor = Cursors.Cross };
            _imgQuadradoCor.MouseLeftButtonDown += (s, e) => PegarCorQuadrado(e);
            _imgQuadradoCor.MouseMove += (s, e) => { if (e.LeftButton == MouseButtonState.Pressed) PegarCorQuadrado(e); };
            var faixa = new Image { Width = 280, Height = 22, Margin = new Thickness(0, 10, 0, 10), Cursor = Cursors.Hand, Source = GerarFaixaMatiz() };
            faixa.MouseLeftButtonDown += (s, e) => { _matiz = Math.Max(0, Math.Min(359, e.GetPosition(faixa).X / 280 * 360)); AtualizarGraficoCor(); };
            faixa.MouseMove += (s, e) => { if (e.LeftButton == MouseButtonState.Pressed) { _matiz = Math.Max(0, Math.Min(359, e.GetPosition(faixa).X / 280 * 360)); AtualizarGraficoCor(); } };
            _previaCor = new Border { Width = 60, Height = 34, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 10, 0) };
            _txtHexCor = new TextBlock { Foreground = Brushes.White, FontSize = 15, VerticalAlignment = VerticalAlignment.Center };
            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            linha.Children.Add(_previaCor); linha.Children.Add(_txtHexCor);
            _bolinhaCor = new System.Windows.Shapes.Ellipse { Width = 14, Height = 14, Stroke = Brushes.White, StrokeThickness = 2, Fill = Brushes.Transparent, IsHitTestVisible = false };
            var gradeQuadrado = new Grid { Width = 280, Height = 280 };
            gradeQuadrado.Children.Add(_imgQuadradoCor); gradeQuadrado.Children.Add(_bolinhaCor);
            _tracoMatiz = new Border { Width = 4, Height = 26, Background = Brushes.White, BorderBrush = Brushes.Black, BorderThickness = new Thickness(1), IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center };
            var gradeFaixa = new Grid { Width = 280, Height = 22, Margin = new Thickness(0, 10, 0, 10) };
            faixa.Margin = new Thickness(0);
            gradeFaixa.Children.Add(faixa); gradeFaixa.Children.Add(_tracoMatiz);
            var painel = new StackPanel { Margin = new Thickness(16) };
            painel.Children.Add(new TextBlock { Text = "ESCOLHER COR", Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });
            painel.Children.Add(gradeQuadrado); painel.Children.Add(gradeFaixa); painel.Children.Add(linha);
            var btnGotas = new Button { Content = "💧 Conta-gotas (pegar cor da tela)", Height = 34, Margin = new Thickness(0, 12, 0, 0), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF222222")), Foreground = Brushes.White, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
            btnGotas.Click += (s, e) => IniciarContaGotas();
            painel.Children.Add(btnGotas);
            _janelaCor = new Window
            {
                Title = "Janelinha - cores", Width = 330, Height = 500, ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF161616")),
                Content = painel, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            _janelaCor.Closed += (s, e) => _janelaCor = null;
            AtualizarGraficoCor();
            _janelaCor.Show();
        }

        private void PegarCorQuadrado(MouseEventArgs e)
        {
            var pos = e.GetPosition(_imgQuadradoCor);
            _saturacao = Math.Max(0, Math.Min(1, pos.X / 280));
            _brilho = Math.Max(0, Math.Min(1, 1 - pos.Y / 280));
            AtualizarGraficoCor();
        }

        private void AtualizarGraficoCor()
        {
            if (_imgQuadradoCor == null) return;
            _imgQuadradoCor.Source = GerarQuadradoCor(_matiz);
            var cor = HsvParaRgb(_matiz, _saturacao, _brilho);
            string hex = $"#FF{cor.R:X2}{cor.G:X2}{cor.B:X2}";
            _previaCor.Background = new SolidColorBrush(cor);
            if (_bolinhaCor != null) _bolinhaCor.Margin = new Thickness(_saturacao * 280 - 7, (1 - _brilho) * 280 - 7, 0, 0);
            if (_bolinhaCor != null) { _bolinhaCor.HorizontalAlignment = HorizontalAlignment.Left; _bolinhaCor.VerticalAlignment = VerticalAlignment.Top; }
            if (_tracoMatiz != null) { _tracoMatiz.HorizontalAlignment = HorizontalAlignment.Left; _tracoMatiz.Margin = new Thickness(_matiz / 360 * 280 - 2, 0, 0, 0); }
            _txtHexCor.Text = hex;
            if (_caixaAlvoCor != null) _caixaAlvoCor.Text = hex; // previa ao vivo no tema
        }

        private WriteableBitmap GerarQuadradoCor(double matiz)
        {
            int w = 140, h = 140;
            var bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);
            var pixels = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = HsvParaRgb(matiz, x / (double)(w - 1), 1 - y / (double)(h - 1));
                    int i = (y * w + x) * 4;
                    pixels[i] = c.B; pixels[i + 1] = c.G; pixels[i + 2] = c.R; pixels[i + 3] = 255;
                }
            bmp.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
            return bmp;
        }

        private WriteableBitmap GerarFaixaMatiz()
        {
            int w = 280, h = 22;
            var bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);
            var pixels = new byte[w * h * 4];
            for (int x = 0; x < w; x++)
            {
                var c = HsvParaRgb(x / (double)w * 360, 1, 1);
                for (int y = 0; y < h; y++)
                {
                    int i = (y * w + x) * 4;
                    pixels[i] = c.B; pixels[i + 1] = c.G; pixels[i + 2] = c.R; pixels[i + 3] = 255;
                }
            }
            bmp.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
            return bmp;
        }

        private static Color HsvParaRgb(double h, double s, double v)
        {
            double c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; } else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
        }

        private static void RgbParaHsv(Color cor, out double h, out double s, out double v)
        {
            double r = cor.R / 255.0, g = cor.G / 255.0, b = cor.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max; s = max == 0 ? 0 : d / max;
            if (d == 0) h = 0;
            else if (max == r) h = 60 * (((g - b) / d) % 6);
            else if (max == g) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
            if (h < 0) h += 360;
        }

        private void BtnGraficoCor_Click(object sender, RoutedEventArgs e)
        {
            string alvo = (string)((Button)sender).Tag;
            var caixa = alvo == "FUNDO" ? TxtCorFundo : alvo == "BORDA" ? TxtCorBorda : alvo == "LATERAL" ? TxtCorSidebar : alvo == "TEXTO" ? TxtCorTexto : TxtCorDestaque;
            AbrirGraficoCor(caixa);
        }

        // ---- Conta-gotas: clica em qualquer pixel da tela e pega a cor ----
        [DllImport("gdi32.dll")] private static extern uint GetPixel(IntPtr hdc, int x, int y);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out System.Drawing.Point p);

        private void IniciarContaGotas()
        {
            var overlay = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true,
                Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
                WindowState = WindowState.Maximized, Topmost = true, Cursor = Cursors.Cross,
                ShowInTaskbar = false
            };
            var dica = new TextBlock
            {
                Text = "Clique em qualquer lugar para pegar a cor - Esc cancela",
                Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)),
                FontSize = 14, Padding = new Thickness(12, 8, 12, 8), HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 24, 0, 0)
            };
            overlay.Content = dica;
            overlay.MouseLeftButtonDown += (s, e) =>
            {
                GetCursorPos(out var p);
                IntPtr dc = GetDC(IntPtr.Zero);
                uint pixel = GetPixel(dc, p.X, p.Y);
                ReleaseDC(IntPtr.Zero, dc);
                overlay.Close();
                if (pixel == 0xFFFFFFFF) return;
                var cor = Color.FromRgb((byte)(pixel & 0xFF), (byte)((pixel >> 8) & 0xFF), (byte)((pixel >> 16) & 0xFF));
                RgbParaHsv(cor, out _matiz, out _saturacao, out _brilho);
                AtualizarGraficoCor();
                _janelaCor?.Activate();
            };
            overlay.KeyDown += (s, e) => { if (e.Key == Key.Escape) { overlay.Close(); _janelaCor?.Activate(); } };
            overlay.Show();
            overlay.Activate();
        }

        private async Task AbrirTemaCriado(TemaCriado criado)
        {
            if (!criado.TemLoading)
            {
                MainBorder.Visibility = Visibility.Visible; MainBorder.Opacity = 1;
                ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1;
                BootOverlay.Visibility = Visibility.Collapsed;
                try { var sb = (Storyboard)this.FindResource("AnimAbrir"); sb.Begin(this, true); } catch { }
                return;
            }
            int passo = Math.Max(5, (int)(33 / Math.Max(0.1, criado.VelocidadeNumero)));
            MainBorder.Visibility = Visibility.Visible; MainBorder.Opacity = 0;
            ConteudoPrincipal.Opacity = 1; Sidebar.Opacity = 1;
            BootOverlay.Background = Pincel(criado.CorFundo, "#FF0A0A0A");
            BootOverlay.Visibility = Visibility.Visible; BootOverlay.Opacity = 1;
            TxtSystemOnline.Foreground = Pincel(criado.CorDestaque, "#FFFCEE0A");
            BarraCyber.Foreground = Pincel(criado.CorDestaque, "#FFFCEE0A");
            BarraCyber.Visibility = criado.EstiloLoading == "Barra" ? Visibility.Visible : Visibility.Collapsed;
            TxtSystemOnline.Text = criado.TextoLoading;
            TxtCyberPct.Text = "0%"; BarraCyber.Value = 0;
            for (int i = 0; i <= 100; i += 2)
            {
                BarraCyber.Value = i; TxtCyberPct.Text = i + "%";
                if (criado.EstiloLoading == "3 pontinhos") TxtSystemOnline.Text = criado.TextoLoading + new string('.', i / 25 % 4);
                if (criado.EstiloLoading == "Pontos") TxtSystemOnline.Text = criado.TextoLoading + "  " + string.Concat(Enumerable.Range(0, 4).Select(k => k == i / 25 % 4 ? "●" : "○"));
                if (criado.EstiloLoading == "Barra retrô") TxtSystemOnline.Text = criado.TextoLoading + "  [" + new string('█', i / 10) + new string('░', 10 - i / 10) + "]";
                if (criado.EstiloLoading == "Piscando") TxtSystemOnline.Opacity = (i / 10) % 2 == 0 ? 1 : 0.15;
                await Task.Delay(passo);
            }
            TxtSystemOnline.Opacity = 1;
            BootOverlay.Opacity = 0; BootOverlay.Visibility = Visibility.Collapsed; MainBorder.Opacity = 1;
            try { var sb = (Storyboard)this.FindResource("AnimAbrir"); sb.Begin(this, true); } catch { }
        }

        private void EditorLoading_Mudou(object sender, RoutedEventArgs e)
        {
            if (_temaEditando == null) return;
            _temaEditando.TemLoading = ChkTemLoading.IsChecked == true;
            _temaEditando.TextoLoading = TxtTextoLoading.Text;
            _temaEditando.EstiloLoading = (CmbEstiloLoading.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Barra";
            string velTexto = CmbVelocidadeLoading.Text ?? "";
            _temaEditando.VelocidadeLoading = velTexto;
            var numeros = System.Text.RegularExpressions.Regex.Match(velTexto.Replace('.', ','), @"\d+,?\d*");
            if (numeros.Success && double.TryParse(numeros.Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.GetCultureInfo("pt-BR"), out double vel))
                _temaEditando.VelocidadeNumero = Math.Max(0.1, Math.Min(5, vel));
            AtualizarMiniTelaLoading(_temaEditando);
        }

        // ---- Etapa 3: pixel art criada no programa (16x16, 1 ou 2 quadros) ----
        private System.Windows.Threading.DispatcherTimer _timerPixel;
        private bool _quadroPixel2 = false;

        private WriteableBitmap GerarBitmapPixelArt(List<string> pixels)
        {
            int n = 16;
            var bmp = new WriteableBitmap(n, n, 96, 96, PixelFormats.Bgra32, null);
            var dados = new byte[n * n * 4];
            for (int i = 0; i < n * n && i < pixels.Count; i++)
            {
                if (string.IsNullOrEmpty(pixels[i])) continue;
                try
                {
                    var c = (Color)ColorConverter.ConvertFromString(ResolverCor(pixels[i]));
                    dados[i * 4] = c.B; dados[i * 4 + 1] = c.G; dados[i * 4 + 2] = c.R; dados[i * 4 + 3] = c.A;
                } catch { }
            }
            bmp.WritePixels(new Int32Rect(0, 0, n, n), dados, n * 4, 0);
            return bmp;
        }

        private void MostrarPixelArtTema(TemaCriado criado)
        {
            _timerPixel?.Stop();
            if (criado.PixelArt == null || criado.PixelArt.All(string.IsNullOrEmpty))
            { ImgPixelArtTema.Visibility = Visibility.Collapsed; return; }
            ImgPixelArtTema.Source = GerarBitmapPixelArt(criado.PixelArt);
            ImgPixelArtTema.Visibility = Visibility.Visible;
            if (criado.PixelArtAnimada && criado.PixelArtQuadro2 != null && criado.PixelArtQuadro2.Any(p => !string.IsNullOrEmpty(p)))
            {
                _timerPixel = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                _timerPixel.Tick += (s, e) =>
                {
                    _quadroPixel2 = !_quadroPixel2;
                    ImgPixelArtTema.Source = GerarBitmapPixelArt(_quadroPixel2 ? criado.PixelArtQuadro2 : criado.PixelArt);
                };
                _timerPixel.Start();
            }
        }

        private void BtnPixelArt_Click(object sender, RoutedEventArgs e)
        {
            if (_temaEditando == null) { MessageBox.Show("Crie ou selecione um tema seu primeiro.", "Janelinha"); return; }
            var criado = _temaEditando;
            while (criado.PixelArt.Count < 256) criado.PixelArt.Add("");
            while (criado.PixelArtQuadro2.Count < 256) criado.PixelArtQuadro2.Add("");
            int quadro = 1;
            var grade = new System.Windows.Controls.Primitives.UniformGrid { Rows = 16, Columns = 16, Width = 384, Height = 384 };
            var botoes = new List<Button>();
            var txtCorPixel = new TextBox { Text = criado.CorDestaque, Width = 180, Height = 32, Background = Brushes.White, Foreground = Brushes.Black, Padding = new Thickness(8, 6, 8, 6) };
            bool borracha = false;
            void Redesenhar()
            {
                var pixels = quadro == 1 ? criado.PixelArt : criado.PixelArtQuadro2;
                for (int i = 0; i < 256; i++)
                    botoes[i].Background = string.IsNullOrEmpty(pixels[i]) ? new SolidColorBrush(Color.FromRgb(34, 34, 34)) : Pincel(pixels[i], "#FF222222");
            }
            for (int i = 0; i < 256; i++)
            {
                int indice = i;
                var b = new Button { BorderBrush = new SolidColorBrush(Color.FromRgb(60, 60, 60)), BorderThickness = new Thickness(0.5), Cursor = Cursors.Hand };
                b.Click += (s, e) =>
                {
                    var pixels = quadro == 1 ? criado.PixelArt : criado.PixelArtQuadro2;
                    pixels[indice] = borracha ? "" : ResolverCor(txtCorPixel.Text.Trim());
                    Redesenhar(); MostrarPixelArtTema(criado);
                };
                botoes.Add(b); grade.Children.Add(b);
            }
            var chkAnimada = new CheckBox { Content = "Animada (alterna os 2 quadros)", Foreground = Brushes.White, IsChecked = criado.PixelArtAnimada, Margin = new Thickness(0, 10, 0, 0) };
            chkAnimada.Checked += (s, e) => { criado.PixelArtAnimada = true; MostrarPixelArtTema(criado); };
            chkAnimada.Unchecked += (s, e) => { criado.PixelArtAnimada = false; MostrarPixelArtTema(criado); };
            Button Botao(string texto, Action acao)
            {
                var b = new Button { Content = texto, Height = 32, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 0, 12, 0), Background = new SolidColorBrush(Color.FromRgb(34, 34, 34)), Foreground = Brushes.White, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
                b.Click += (s, e) => acao();
                return b;
            }
            var linha1 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 8) };
            linha1.Children.Add(new TextBlock { Text = "Cor:", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            linha1.Children.Add(txtCorPixel);
            linha1.Children.Add(Botao("Borracha", () => borracha = !borracha));
            var linha2 = new WrapPanel();
            linha2.Children.Add(Botao("Quadro 1", () => { quadro = 1; Redesenhar(); }));
            linha2.Children.Add(Botao("Quadro 2", () => { quadro = 2; Redesenhar(); }));
            linha2.Children.Add(Botao("Limpar quadro", () => { var p = quadro == 1 ? criado.PixelArt : criado.PixelArtQuadro2; for (int i = 0; i < 256; i++) p[i] = ""; Redesenhar(); MostrarPixelArtTema(criado); }));
            linha2.Children.Add(Botao("Salvar pixel art", () => { SalvarTemasCriados(); MostrarPixelArtTema(criado); }));
            linha2.Children.Add(Botao("Importar imagem", () =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Imagens|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp", Title = "Escolher imagem para virar pixel art" };
                if (dlg.ShowDialog() != true) return;
                try
                {
                    var pixels = ConverterImagemPixelArt(dlg.FileName);
                    if (quadro == 1) criado.PixelArt = pixels; else criado.PixelArtQuadro2 = pixels;
                    Redesenhar(); MostrarPixelArtTema(criado);
                }
                catch (Exception ex) { MessageBox.Show("Não consegui converter essa imagem:\n" + ex.Message, "Janelinha"); }
            }));
            var painel = new StackPanel { Margin = new Thickness(16) };
            painel.Children.Add(new TextBlock { Text = "PIXEL ART 16x16", Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });
            painel.Children.Add(grade); painel.Children.Add(linha1); painel.Children.Add(linha2); painel.Children.Add(chkAnimada);
            var janela = new Window
            {
                Title = "Janelinha - pixel art", Width = 580, Height = 640, ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(22, 22, 22)), Content = painel,
                Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            Redesenhar();
            janela.Show();
        }

        // ---- Etapa 4: converter imagem/foto em pixel art 16x16 ----
        private List<string> ConverterImagemPixelArt(string caminho)
        {
            var img = new BitmapImage(new Uri(caminho));
            int w = img.PixelWidth, h = img.PixelHeight;
            var conv = new FormatConvertedBitmap(img, PixelFormats.Bgra32, null, 0);
            var dados = new byte[w * h * 4];
            conv.CopyPixels(dados, w * 4, 0);
            int n = 16;
            var resultado = new List<string>();
            for (int gy = 0; gy < n; gy++)
                for (int gx = 0; gx < n; gx++)
                {
                    int x0 = gx * w / n, x1 = Math.Max(x0 + 1, (gx + 1) * w / n);
                    int y0 = gy * h / n, y1 = Math.Max(y0 + 1, (gy + 1) * h / n);
                    long sb = 0, sg = 0, sr = 0, sa = 0, conta = 0;
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                        {
                            int i = (y * w + x) * 4;
                            sb += dados[i]; sg += dados[i + 1]; sr += dados[i + 2]; sa += dados[i + 3]; conta++;
                        }
                    byte a = (byte)(sa / conta);
                    if (a < 40) { resultado.Add(""); continue; }
                    // posteriza: reduz para degraus de cor, cara de pixel art
                    byte Post(long soma) { int v = (int)(soma / conta); return (byte)(Math.Round(v / 51.0) * 51); }
                    resultado.Add($"#FF{Post(sr):X2}{Post(sg):X2}{Post(sb):X2}");
                }
            return resultado;
        }

        // ---- Etapa 5: imagens do tema (pequena no padrao, grande na expandida) ----
        private TemaCriado _temaComImagem;

        private string CopiarImagemTema(string caminho)
        {
            string pasta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "temas-criados");
            Directory.CreateDirectory(pasta);
            string destino = Path.Combine(pasta, DateTime.Now.Ticks + Path.GetExtension(caminho));
            File.Copy(caminho, destino, true);
            return Path.Combine("assets", "temas-criados", Path.GetFileName(destino));
        }

        private void MostrarImagemTema(TemaCriado criado)
        {
            _temaComImagem = criado;
            string rel = _telaCheia && !string.IsNullOrEmpty(criado.ImagemGrande) ? criado.ImagemGrande : criado.ImagemPequena;
            if (string.IsNullOrEmpty(rel)) { ImgTema.Visibility = Visibility.Collapsed; return; }
            string caminho = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, rel);
            if (!File.Exists(caminho)) { ImgTema.Visibility = Visibility.Collapsed; return; }
            ImgTema.Source = new BitmapImage(new Uri(caminho));
            ImgTema.Width = _telaCheia ? 420 : 140;
            ImgTema.Height = _telaCheia ? 420 : 140;
            ImgTema.Visibility = Visibility.Visible;
        }

        private void BtnImagemTema_Click(object sender, RoutedEventArgs e)
        {
            if (_temaEditando == null) { MessageBox.Show("Crie ou selecione um tema seu primeiro.", "Janelinha"); return; }
            bool grande = (string)((Button)sender).Tag == "GRANDE";
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Imagens|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp", Title = grande ? "Imagem grande (tela expandida)" : "Imagem pequena (tamanho padrao)" };
            if (dlg.ShowDialog() != true) return;
            try
            {
                string rel = CopiarImagemTema(dlg.FileName);
                if (grande) _temaEditando.ImagemGrande = rel; else _temaEditando.ImagemPequena = rel;
                SalvarTemasCriados();
                MostrarImagemTema(_temaEditando);
            }
            catch (Exception ex) { MessageBox.Show("Não consegui adicionar essa imagem:\n" + ex.Message, "Janelinha"); }
        }

        // Linha do tema com cadeado: editor escondido ate desbloquear
        private Grid LinhaTemaComCadeado(Button botaoTema, Action desbloquear)
        {
            botaoTema.Margin = new Thickness(0);
            var cadeado = new Button
            {
                Content = "🔒", Width = 34, Height = 32, Margin = new Thickness(6, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(34, 34, 34)), Foreground = Brushes.White,
                BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand, FontSize = 13
            };
            cadeado.Click += (s, e) =>
            {
                bool aberto = (string)cadeado.Content == "🔓";
                cadeado.Content = aberto ? "🔒" : "🔓";
                if (aberto) { PainelEditorTema.Visibility = Visibility.Collapsed; return; }
                desbloquear();
                PainelEditorTema.Visibility = Visibility.Visible;
            };
            var grade = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(botaoTema, 0); Grid.SetColumn(cadeado, 1);
            grade.Children.Add(botaoTema); grade.Children.Add(cadeado);
            return grade;
        }


        // Menu que desce com animacao ao clicar no titulo
        private void MenuDeslizante_Click(object sender, RoutedEventArgs e)
        {
            string nome = (string)((Button)sender).Tag;
            var painel = nome == "PainelLoading" ? PainelLoading : PainelCores;
            bool abrir = painel.Visibility != Visibility.Visible;
            if (abrir)
            {
                painel.Visibility = Visibility.Visible;
                painel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double alvo = painel.DesiredSize.Height;
                painel.Height = 0;
                var anim = new DoubleAnimation(0, alvo, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                anim.Completed += (s, ev) => { painel.BeginAnimation(FrameworkElement.HeightProperty, null); painel.BeginAnimation(UIElement.OpacityProperty, null); painel.Height = double.NaN; painel.Opacity = 1; };
                painel.BeginAnimation(FrameworkElement.HeightProperty, anim);
                painel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
            }
            else
            {
                double atual = painel.ActualHeight;
                var anim = new DoubleAnimation(atual, 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
                anim.Completed += (s, ev) => { painel.BeginAnimation(FrameworkElement.HeightProperty, null); painel.BeginAnimation(UIElement.OpacityProperty, null); painel.Visibility = Visibility.Collapsed; };
                painel.BeginAnimation(FrameworkElement.HeightProperty, anim);
                painel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180)));
            }
        }

        // Mini tela: mostra o loading salvo, so muda depois de salvar o tema
        private void AtualizarMiniTelaLoading(TemaCriado criado)
        {
            MiniTelaLoading.Background = Pincel(criado.CorFundo, "#FF0A0A0A");
            TxtMiniLoading.Text = criado.TemLoading ? criado.TextoLoading : "(sem tela de loading)";
            TxtMiniLoading.Foreground = Pincel(criado.CorDestaque, "#FFFFFFFF");
            BarraMiniLoading.Foreground = Pincel(criado.CorDestaque, "#FFFFFFFF");
            BarraMiniLoading.Visibility = criado.TemLoading && criado.EstiloLoading == "Barra" ? Visibility.Visible : Visibility.Collapsed;
            TxtMiniLoadingPct.Visibility = BarraMiniLoading.Visibility;
            RodarMiniLoading(criado);
        }

        private System.Windows.Threading.DispatcherTimer _timerMiniLoading;
        private int _miniLoadingPct = 0;

        private void RodarMiniLoading(TemaCriado criado)
        {
            _timerMiniLoading?.Stop();
            if (!criado.TemLoading) return;
            int passo = Math.Max(10, (int)(98 / Math.Max(0.1, criado.VelocidadeNumero)));
            _timerMiniLoading = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(passo) };
            _timerMiniLoading.Tick += (s, e) =>
            {
                _miniLoadingPct = (_miniLoadingPct + 2) % 104;
                int pct = Math.Min(_miniLoadingPct, 100);
                BarraMiniLoading.Value = pct;
                TxtMiniLoadingPct.Text = pct + "%";
                if (criado.EstiloLoading == "3 pontinhos")
                    TxtMiniLoading.Text = criado.TextoLoading + new string('.', pct / 25 % 4);
                else if (criado.EstiloLoading == "Pontos")
                    TxtMiniLoading.Text = criado.TextoLoading + "  " + string.Concat(Enumerable.Range(0, 4).Select(i => i == pct / 25 % 4 ? "●" : "○"));
                else if (criado.EstiloLoading == "Barra retrô")
                    TxtMiniLoading.Text = criado.TextoLoading + "  [" + new string('█', pct / 10) + new string('░', 10 - pct / 10) + "]";
                else
                    TxtMiniLoading.Text = criado.TextoLoading;
                TxtMiniLoading.Opacity = criado.EstiloLoading == "Piscando" ? ((pct / 10) % 2 == 0 ? 1 : 0.15) : 1;
            };
            _timerMiniLoading.Start();
        }

        private void SldVelocidade_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_temaEditando == null || CmbVelocidadeLoading == null) return;
            CmbVelocidadeLoading.Text = e.NewValue.ToString("0,00", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + "x";
        }
    }
}
