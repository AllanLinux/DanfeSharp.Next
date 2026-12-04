using System;
using System.Collections.Generic;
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
        }

        /// <summary>
        /// Altura na largura atual: o par que não cabe numa linha ocupa mais linhas (rótulo em cima, valor embaixo),
        /// mantendo o tamanho da fonte (MOC 7.0 Anexo II, itens 3.1 e 3.7.7).
        /// </summary>
        public override float Height
        {
            get => _Linhas.Sum(l => LinhasDaLinha(l)) * _Fonte.AlturaLinha;
            set { }
        }

        private float LarguraPar(int pares) => (Width - _Fonte.MedirLarguraTexto(BarraImpressa) * (pares - 1)) / pares;

        private int LinhasDaLinha(String linha)
        {
            var pares = linha.Split(new[] { SeparadorPares }, StringSplitOptions.None);
            float largura = LarguraPar(pares.Length);
            return pares.Max(p => Partes(p, largura).Count);
        }

        /// <summary>
        /// Linhas de um par: uma só ("rótulo....valor") quando cabe; senão o rótulo e o valor, cada um quebrado na
        /// largura. Nulo marca a linha do rótulo com pontos.
        /// </summary>
        private List<Tuple<String, String>> Partes(String par, float largura)
        {
            var r = new List<Tuple<String, String>>();
            if (String.IsNullOrEmpty(par)) { r.Add(Tuple.Create<String, String>(null, null)); return r; }

            int t = par.IndexOf(SeparadorRotulo);
            String rotulo = t < 0 ? null : par.Substring(0, t);
            String valor = t < 0 ? par : par.Substring(t + 1);

            float wRotulo = rotulo == null ? 0 : _Fonte.MedirLarguraTexto(rotulo);
            float wValor = _Fonte.MedirLarguraTexto(valor);
            if (largura <= 0 || wRotulo + wValor + _Fonte.MedirLarguraTexto(".") <= largura)
            {
                r.Add(Tuple.Create(rotulo, valor));
                return r;
            }

            if (!String.IsNullOrEmpty(rotulo))
                foreach (var l in IdentificacaoEmitente.QuebrarLinha(rotulo, _Fonte, largura)) r.Add(Tuple.Create(l, (String)null));
            foreach (var l in IdentificacaoEmitente.QuebrarLinha(valor, _Fonte, largura)) r.Add(Tuple.Create((String)null, l));
            return r;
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
                float larguraPar = LarguraPar(pares.Length);
                float x = X;
                int linhas = 1;

                for (int i = 0; i < pares.Length; i++)
                {
                    if (i > 0)
                    {
                        // A barra só separa dois pares preenchidos; uma posição vazia não leva separador.
                        if (pares[i].Length > 0 && pares[i - 1].Length > 0)
                            gfx.DrawString(BarraImpressa, new RectangleF(x, y, larguraSeparador, _Fonte.AlturaLinha), _Fonte, AlinhamentoHorizontal.Centro);
                        x += larguraSeparador;
                    }

                    var partes = Partes(pares[i], larguraPar);
                    linhas = Math.Max(linhas, partes.Count);
                    for (int k = 0; k < partes.Count; k++)
                        DesenharPar(gfx, partes[k].Item1, partes[k].Item2, new RectangleF(x, y + k * _Fonte.AlturaLinha, larguraPar, _Fonte.AlturaLinha), larguraPonto, partes.Count == 1);
                    x += larguraPar;
                }

                y += linhas * _Fonte.AlturaLinha;
            }
        }

        private void DesenharPar(Gfx gfx, String rotulo, String valor, RectangleF r, float larguraPonto, bool comPontos)
        {
            if (!String.IsNullOrEmpty(rotulo))
            {
                int pontos = 0;
                if (comPontos && larguraPonto > 0)
                {
                    float livre = r.Width - _Fonte.MedirLarguraTexto(rotulo) - _Fonte.MedirLarguraTexto(valor ?? "");
                    pontos = Math.Max(0, (int)(livre / larguraPonto) - 1);
                }

                // Como nos modelos da NT 2026.010: nome do tributo e pontos em cinza, valor em preto.
                gfx.BeginLocalState();
                gfx.SetFillColor(TextBlock.Cinza, TextBlock.Cinza, TextBlock.Cinza);
                gfx.DrawString(rotulo + new String('.', pontos), r, _Fonte, AlinhamentoHorizontal.Esquerda);
                gfx.EndLocalState();
            }

            if (!String.IsNullOrEmpty(valor))
                gfx.DrawString(valor, r, _Fonte, AlinhamentoHorizontal.Direita);
        }
    }
}
