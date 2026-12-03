using System;
using System.Drawing;
using System.Linq;
using DanfeSharp.Next.Graphics;

namespace DanfeSharp.Next
{
    /// <summary>
    /// Célula da tabela com pares "rótulo / valor" ligados por pontos, como nas colunas de bases, alíquotas e valores
    /// dos tributos dos modelos da NT 2026.010 ("ICMS..........1.280.334,11").
    /// <para>Cada linha do texto é um ou mais pares separados por <see cref="SeparadorPares"/>; em cada par, o rótulo e o
    /// valor são separados por <see cref="SeparadorRotulo"/>. Os pares de uma linha dividem a largura em partes iguais.</para>
    /// </summary>
    internal class CelulaRotuloValor : DrawableBase
    {
        public const char SeparadorRotulo = '\t';

        // Separador interno dos pares (não aparece em rótulos como "IBS / CBS") e o texto impresso entre eles.
        public const String SeparadorPares = "\u0003";
        private const String BarraImpressa = " / ";

        private readonly String[] _Linhas;
        private readonly Fonte _Fonte;

        public CelulaRotuloValor(String texto, Fonte fonte)
        {
            _Fonte = fonte ?? throw new ArgumentNullException(nameof(fonte));
            _Linhas = (texto ?? String.Empty).Split('\n');
            Height = _Linhas.Length * fonte.AlturaLinha;
        }

        /// <summary>
        /// Largura mínima para desenhar a célula sem sobrepor rótulo e valor.
        /// </summary>
        public static float LarguraNecessaria(String texto, Fonte fonte)
        {
            if (String.IsNullOrEmpty(texto)) return 0;

            float pontos = fonte.MedirLarguraTexto("...");
            float separador = fonte.MedirLarguraTexto(BarraImpressa);

            return texto.Split('\n').Select(linha =>
            {
                var pares = linha.Split(new[] { SeparadorPares }, StringSplitOptions.None);
                float maiorPar = pares.Max(p => fonte.MedirLarguraTexto(p.Replace(SeparadorRotulo.ToString(), String.Empty)) + pontos);
                return maiorPar * pares.Length + separador * (pares.Length - 1);
            }).Max();
        }

        public override void Draw(Gfx gfx)
        {
            float y = Y;
            float larguraSeparador = _Fonte.MedirLarguraTexto(BarraImpressa);
            float larguraPonto = _Fonte.MedirLarguraTexto(".");

            foreach (var linha in _Linhas)
            {
                var pares = linha.Split(new[] { SeparadorPares }, StringSplitOptions.None);
                float larguraPar = (Width - larguraSeparador * (pares.Length - 1)) / pares.Length;
                float x = X;

                for (int i = 0; i < pares.Length; i++)
                {
                    if (i > 0)
                    {
                        // A barra só separa dois pares preenchidos; uma posição vazia não leva separador.
                        if (pares[i].Length > 0 && pares[i - 1].Length > 0)
                            gfx.DrawString(BarraImpressa, new RectangleF(x, y, larguraSeparador, _Fonte.AlturaLinha), _Fonte, AlinhamentoHorizontal.Centro);
                        x += larguraSeparador;
                    }

                    DesenharPar(gfx, pares[i], new RectangleF(x, y, larguraPar, _Fonte.AlturaLinha), larguraPonto);
                    x += larguraPar;
                }

                y += _Fonte.AlturaLinha;
            }
        }

        private void DesenharPar(Gfx gfx, String par, RectangleF r, float larguraPonto)
        {
            if (String.IsNullOrEmpty(par)) return;

            int t = par.IndexOf(SeparadorRotulo);
            if (t < 0)
            {
                gfx.DrawString(par, r, _Fonte, AlinhamentoHorizontal.Direita);
                return;
            }

            String rotulo = par.Substring(0, t);
            String valor = par.Substring(t + 1);

            float wRotulo = _Fonte.MedirLarguraTexto(rotulo);
            float wValor = _Fonte.MedirLarguraTexto(valor);
            float livre = r.Width - wRotulo - wValor;
            int pontos = larguraPonto > 0 ? Math.Max(0, (int)(livre / larguraPonto) - 1) : 0;

            gfx.DrawString(rotulo + new String('.', pontos), r, _Fonte, AlinhamentoHorizontal.Esquerda);
            gfx.DrawString(valor, r, _Fonte, AlinhamentoHorizontal.Direita);
        }
    }
}
