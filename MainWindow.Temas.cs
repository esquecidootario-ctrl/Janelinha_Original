using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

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

        // Os botoes da lista de temas nascem das fichas, nao do XAML.
        private void CriarBotoesTemas()
        {
            foreach (var tema in Temas)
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
