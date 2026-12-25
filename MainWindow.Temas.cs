using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Text.Json;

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
            new TemaDef { Id = "ORIGINAL_DEFAULT", CorAtivo = "#FF4DB8FF", NomeJapones = "1. オリジナル 🔒", CorBotao = "#FF222222", CorTextoBotao = "White", Nome = "1. ORIGINAL_DEFAULT 🔒", AplicarVisual = AplicarVisualOriginal, Abrir = null },
            new TemaDef { Id = "CYBERPUNK", CorAtivo = "#FFFCEE0A", NomeJapones = "2. サイバーパンク 🔒", CorBotao = "#FFFCEE0A", CorTextoBotao = "Black", Nome = "2. CYBERPUNK 🔒", AplicarVisual = AplicarVisualCyberpunk, Abrir = AbrirJanelinhaCyberpunk },
            new TemaDef { Id = "MANGA", CorAtivo = "#FF4DB8FF", NomeJapones = "3. マンガ 🔒", CorBotao = "#FFFFFFFF", CorTextoBotao = "Black", Nome = "3. MANGÁ 🔒", AplicarVisual = AplicarVisualManga, Abrir = AbrirJanelinhaManga },
            new TemaDef { Id = "MIRANHA", CorAtivo = "#FF00D4FF", NomeJapones = "4. スパイダーマン 🔒", CorBotao = "#FF222222", CorTextoBotao = "White", Nome = "4. MIRANHA 🔒", AplicarVisual = AplicarVisualMiranha, Abrir = AbrirJanelinhaMiranha },
            new TemaDef { Id = "RADAR", CorAtivo = "#FF00FF88", NomeJapones = "5. レーダー 🔒", CorBotao = "#FF222222", CorTextoBotao = "White", Nome = "5. RADAR 🔒", AplicarVisual = AplicarVisualRadar, Abrir = () => { AbrirJanelinhaRadar(); return Task.CompletedTask; } },
        };

        private TemaDef TemaAtualDef => Temas.FirstOrDefault(t => t.Id == _temaAtual);

        // ---- Temas criados dentro do programa (sem codigo, sem IA) ----
        public class TemaCriado
        {
            public string Id { get; set; } = "";
            public string Nome { get; set; } = "Meu tema";
            public string CorFundo { get; set; } = "#E6121212";
            public string CorBorda { get; set; } = "#FF4DB8FF";
            public string CorSidebar { get; set; } = "#FF1A1A1A";
            public string CorTexto { get; set; } = "#FFFFFFFF";
            public string CorDestaque { get; set; } = "#FF4DB8FF";
        }
        private List<TemaCriado> _temasCriados = new();
        private TemaCriado _temaEditando;
        private string CaminhoTemasCriados => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "temas-criados.json");

        private void CarregarTemasCriados()
        {
            try { if (File.Exists(CaminhoTemasCriados)) _temasCriados = JsonSerializer.Deserialize<List<TemaCriado>>(File.ReadAllText(CaminhoTemasCriados)) ?? new(); } catch { }
            foreach (var criado in _temasCriados) RegistrarTemaCriado(criado);
        }
        private void SalvarTemasCriados() { try { File.WriteAllText(CaminhoTemasCriados, JsonSerializer.Serialize(_temasCriados, new JsonSerializerOptions { WriteIndented = true })); } catch { } }

        private void RegistrarTemaCriado(TemaCriado criado)
        {
            Temas.Add(new TemaDef
            {
                Id = criado.Id, Nome = criado.Nome, NomeJapones = criado.Nome,
                CorBotao = ResolverCor(criado.CorSidebar), CorTextoBotao = "White", CorAtivo = ResolverCor(criado.CorDestaque),
                AplicarVisual = () => AplicarVisualTemaCriado(criado), Abrir = null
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
            if (string.IsNullOrWhiteSpace(texto)) return texto;
            string chave = texto.Trim().ToLower();
            return CoresPorNome.TryGetValue(chave, out var hex) ? hex : texto.Trim();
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
                botao.Click += (s, e) => { AbrirEditorTema(criado); AplicarTema(id); };
                ficha.Botao = botao;
                PainelMeusTemas.Children.Add(botao);
            }
        }

        private void AbrirEditorTema(TemaCriado criado)
        {
            _temaEditando = criado;
            TxtNomeTema.Text = criado.Nome;
            TxtCorFundo.Text = criado.CorFundo; TxtCorBorda.Text = criado.CorBorda;
            TxtCorSidebar.Text = criado.CorSidebar; TxtCorTexto.Text = criado.CorTexto;
            TxtCorDestaque.Text = criado.CorDestaque;
        }

        private void BtnNovoTema_Click(object sender, RoutedEventArgs e)
        {
            var novo = new TemaCriado { Id = "CRIADO_" + DateTime.Now.Ticks, Nome = "Meu tema " + (_temasCriados.Count + 1) };
            _temasCriados.Add(novo); RegistrarTemaCriado(novo); SalvarTemasCriados();
            RecriarBotoesMeusTemas(); AbrirEditorTema(novo); AplicarTema(novo.Id);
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
            _temaEditando.CorFundo = TxtCorFundo.Text.Trim(); _temaEditando.CorBorda = TxtCorBorda.Text.Trim();
            _temaEditando.CorSidebar = TxtCorSidebar.Text.Trim(); _temaEditando.CorTexto = TxtCorTexto.Text.Trim();
            _temaEditando.CorDestaque = TxtCorDestaque.Text.Trim();
            if (_temaAtual == _temaEditando.Id) AplicarVisualTemaCriado(_temaEditando); // previa ao vivo
        }

        private void BtnSalvarTema_Click(object sender, RoutedEventArgs e)
        {
            if (_temaEditando == null) return;
            SalvarTemasCriados(); RecriarBotoesMeusTemas(); AplicarTema(_temaEditando.Id);
        }

        private void BtnExcluirTema_Click(object sender, RoutedEventArgs e)
        {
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
                PainelTemas.Children.Add(botao);
            }
        }
    }
}
