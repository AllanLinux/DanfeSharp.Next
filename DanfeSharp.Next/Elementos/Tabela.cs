using DanfeSharp.Next.Graphics;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DanfeSharp.Next
{
    internal class Tabela : ElementoBase
    {
        public List<TabelaColuna> Colunas { get; private set; }
        public List<List<String>> Linhas { get; private set; }
        public float PaddingSuperior { get; private set; }
        public float PaddingInferior { get; private set; }
        public float PaddingHorizontal { get; private set; }

        public int LinhaAtual { get; private set; }
        public float TamanhoFonteCabecalho { get; private set; }

        private float _DY;
        private float _DY1;

        public Fonte FonteCorpo { get; private set; }
        public Fonte FonteCabecalho { get; private set; }

        private bool _CabecalhoDestacado;

        /// <summary>
        /// Cabeçalho em negrito sobre faixa cinza, como nos modelos de referência da NT 2026.010.
        /// </summary>
        public bool CabecalhoDestacado
        {
            get => _CabecalhoDestacado;
            set
            {
                _CabecalhoDestacado = value;
                FonteCabecalho = value ? Estilo.CriarFonteNegrito(TamanhoFonteCabecalho) : Estilo.CriarFonteRegular(TamanhoFonteCabecalho);
            }
        }

        public Tabela(Estilo estilo) : base(estilo)
        {
            Colunas = new List<TabelaColuna>();
            Linhas = new List<List<string>>();
            LinhaAtual = 0;
            TamanhoFonteCabecalho = 6;

            PaddingHorizontal = 0.6F;
            PaddingSuperior = 0.75F;
            PaddingInferior = 0.3F;

            // 7.7.7 Conteúdo dos Campos do Quadro “Dados dos Produtos/Serviços”
            // Deverá ter tamanho mínimo de seis(6) pontos, ou 17 CPP.

            FonteCorpo = estilo.CriarFonteRegular(6F);
            FonteCabecalho = estilo.CriarFonteRegular(6F);
        }

        public Tabela ComColuna(float larguraP, AlinhamentoHorizontal ah, params String[] cabecalho)
        {
            Colunas.Add(new TabelaColuna(cabecalho, larguraP, ah));
            return this;
        }

        /// <summary>
        /// Coluna de pares "rótulo / valor" ligados por pontos (<see cref="CelulaRotuloValor"/>).
        /// </summary>
        public Tabela ComColunaRotuloValor(float larguraP, params String[] cabecalho)
        {
            Colunas.Add(new TabelaColuna(cabecalho, larguraP, AlinhamentoHorizontal.Direita) { RotuloValor = true });
            return this;
        }

        public void AdicionarLinha(List<String> linha)
        {
            if (linha.Count != Colunas.Count) throw new ArgumentException(nameof(linha));
            Linhas.Add(linha);
        }

        public void AjustarLarguraColunas()
        {
            var sw = Colunas.Sum(x => x.PorcentagemLargura);

            if (sw > 100F) throw new InvalidOperationException();

            var w = (100F - sw) / (float)Colunas.Where(x => x.PorcentagemLargura == 0).Count();

            foreach (var c in Colunas.Where(x => x.PorcentagemLargura == 0))
            {
                c.PorcentagemLargura = w;
                c.Flexivel = true;
            }

        }

        /// <summary>
        /// Tamanho mínimo do descritivo das colunas do quadro "Dados dos Produtos/Serviços" (MOC 7.0 Anexo II, item 3.7.2).
        /// </summary>
        public const float TamanhoMinimoFonteCabecalho = 5F;

        // Menor fatia que as colunas flexíveis mantêm ao ceder espaço para os valores.
        private const float PorcentagemMinimaFlexivel = 15F;

        private bool _LargurasAjustadasAoConteudo;

        /// <summary>
        /// Alarga as colunas alinhadas à direita (valores) cujo conteúdo não cabe em uma linha, tirando o espaço
        /// das colunas flexíveis. Assim um valor como 1.920.405,15 não é quebrado no meio.
        /// </summary>
        internal void AjustarLargurasAoConteudo()
        {
            if (_LargurasAjustadasAoConteudo || Width <= 0) return;
            _LargurasAjustadasAoConteudo = true;

            var flexiveis = Colunas.Where(c => c.Flexivel).ToList();
            if (flexiveis.Count == 0) return;

            // Mesma folga usada ao desenhar a célula, mais uma margem para arredondamentos da medição.
            float folga = 2F * Estilo.PaddingHorizontal + 0.3F;
            float faltando = 0;

            for (int i = 0; i < Colunas.Count; i++)
            {
                var c = Colunas[i];
                if (c.Flexivel || c.AlinhamentoHorizontal != AlinhamentoHorizontal.Direita) continue;

                float maior = c.RotuloValor
                    ? Linhas.Select(l => CelulaRotuloValor.LarguraNecessaria(l[i], FonteCorpo)).DefaultIfEmpty(0).Max()
                    : Linhas
                    .Select(l => l[i])
                    .Where(v => !String.IsNullOrEmpty(v))
                    .SelectMany(v => v.Split('\n'))
                    .Select(t => FonteCorpo.MedirLarguraTexto(TextBlock.RemoverMarcadores(t)))
                    .DefaultIfEmpty(0)
                    .Max();

                float necessaria = (maior + folga) * 100F / Width;
                if (necessaria > c.PorcentagemLargura)
                {
                    faltando += necessaria - c.PorcentagemLargura;
                    c.PorcentagemLargura = necessaria;
                }
            }

            // MOC 7.0 Anexo II, item 3.7.2: o descritivo das colunas tem no mínimo 5 pt. O cabeçalho é reduzido para
            // caber na coluna, então a coluna precisa comportar a palavra mais larga do cabeçalho em 5 pt.
            float fatorMinimo = TamanhoMinimoFonteCabecalho / FonteCabecalho.Tamanho;
            foreach (var c in Colunas.Where(c => !c.Flexivel))
            {
                float necessaria = PisoCabecalho(c, fatorMinimo);
                if (necessaria > c.PorcentagemLargura)
                {
                    faltando += necessaria - c.PorcentagemLargura;
                    c.PorcentagemLargura = necessaria;
                }
            }

            if (faltando <= 0) return;

            // As flexíveis cedem até a fatia mínima, sem ficar abaixo da palavra mais larga do cabeçalho em 5 pt.
            float MinimoFlexivel(TabelaColuna c) => Math.Max(PorcentagemMinimaFlexivel, PisoCabecalho(c, fatorMinimo));
            float disponivel = flexiveis.Sum(c => Math.Max(0, c.PorcentagemLargura - MinimoFlexivel(c)));
            float retirar = Math.Min(faltando, disponivel);

            foreach (var c in flexiveis)
            {
                float cota = disponivel > 0 ? Math.Max(0, c.PorcentagemLargura - MinimoFlexivel(c)) / disponivel : 0;
                c.PorcentagemLargura -= retirar * cota;
            }

            // Sem espaço suficiente nas flexíveis, tira o excesso das colunas acima do piso (a largura do cabeçalho em
            // 5 pt, item 3.7.2, obrigatória); o valor que deixar de caber numa linha é quebrado (item 3.1). Só se nem
            // os pisos couberem, reduz tudo na proporção.
            float soma = Colunas.Sum(c => c.PorcentagemLargura);
            if (soma > 100F)
            {
                var pisos = Colunas.Select(c => Math.Min(c.PorcentagemLargura, PisoCabecalho(c, fatorMinimo))).ToList();

                float excesso = soma - 100F;
                float redutivel = Colunas.Select((c, i) => c.PorcentagemLargura - pisos[i]).Sum();

                if (redutivel >= excesso && redutivel > 0)
                {
                    float fatorReducao = excesso / redutivel;
                    for (int i = 0; i < Colunas.Count; i++)
                        Colunas[i].PorcentagemLargura -= (Colunas[i].PorcentagemLargura - pisos[i]) * fatorReducao;
                }
                else
                {
                    float fator = 100F / soma;
                    foreach (var c in Colunas) c.PorcentagemLargura *= fator;
                }
            }
        }

        /// <summary>
        /// Largura mínima da coluna, em porcentagem: a palavra mais larga do cabeçalho em 5 pt, mais o recuo.
        /// </summary>
        private float PisoCabecalho(TabelaColuna c, float fatorMinimo)
        {
            var partes = c.Cabecalho.Length == 1 ? c.Cabecalho[0].Split(' ') : c.Cabecalho;
            float maior = partes.Select(p => FonteCabecalho.MedirLarguraTexto(p)).DefaultIfEmpty(0).Max() * fatorMinimo;
            return (maior + 2F + 0.3F) * 100F / Width;
        }

        private Boolean DesenharLinha(Gfx gfx)
        {
            float x = X;
            _DY1 = _DY;

            DrawableBase[] tb = new DrawableBase[Colunas.Count];

            for (int i = 0; i < Colunas.Count; i++)
            {
                var c = Colunas[i];
                var v = Linhas[LinhaAtual][i];

                float w = (Width * c.PorcentagemLargura) / 100F;               

                if (!String.IsNullOrWhiteSpace(v) && c.RotuloValor)
                {
                    tb[i] = new CelulaRotuloValor(v, FonteCorpo)
                    {
                        Width = w - 2F * Estilo.PaddingHorizontal,
                        X = x + PaddingHorizontal,
                        Y = _DY + PaddingSuperior
                    };
                }
                else if (!String.IsNullOrWhiteSpace(v))
                {

                    tb[i] = new TextBlock(v, FonteCorpo)
                    {
                        Width = w - 2F * Estilo.PaddingHorizontal,
                        X = x + PaddingHorizontal,
                        Y = _DY + PaddingSuperior,
                        AlinhamentoHorizontal = c.AlinhamentoHorizontal
                    };
                }

                x += w;

            }

            var tbm = tb.Where(t => t != null).Max(t => t.Height);
            if (tbm + _DY + PaddingInferior + PaddingSuperior > BoundingBox.Bottom) return false;

            for (int i = 0; i < Colunas.Count; i++)
            { 
                if(tb[i] != null)
                    tb[i].Draw(gfx);
            }

             _DY += Math.Max(tbm, FonteCorpo.AlturaLinha) + PaddingSuperior + PaddingInferior;

            return true;
        }


        /// <summary>
        /// Linhas e fonte do cabeçalho de cada coluna. O cabeçalho de uma linha que não cabe é quebrado por palavras,
        /// primeiro no tamanho normal e depois em 5 pt (MOC 7.0 Anexo II, item 3.7.2), dentro das linhas da faixa;
        /// se nem assim couber, a faixa ganha linhas. A fonte nunca fica abaixo de 5 pt.
        /// </summary>
        internal List<CabecalhoColuna> MontarCabecalhos(out int linhasFaixa)
        {
            int linhasBase = Math.Max(1, Colunas.Max(c => c.Cabecalho.Length));
            var resultado = new List<CabecalhoColuna>();

            foreach (var coluna in Colunas)
            {
                float largura = Width * coluna.PorcentagemLargura / 100F - 2F;
                if (coluna.Cabecalho.Length != 1 || FonteCabecalho.MedirLarguraTexto(coluna.Cabecalho[0]) <= largura)
                {
                    resultado.Add(new CabecalhoColuna(coluna.Cabecalho, FonteCabecalho));
                    continue;
                }

                CabecalhoColuna escolhido = null;
                foreach (var tamanho in new[] { FonteCabecalho.Tamanho, Math.Min(FonteCabecalho.Tamanho, TamanhoMinimoFonteCabecalho) }.Distinct())
                {
                    var fonte = FonteCabecalho.Clonar();
                    fonte.Tamanho = tamanho;
                    escolhido = new CabecalhoColuna(QuebrarPorPalavras(coluna.Cabecalho[0], largura, fonte), fonte);
                    if (escolhido.Linhas.Length <= linhasBase) break;
                }
                resultado.Add(escolhido);
            }

            linhasFaixa = Math.Max(linhasBase, resultado.Max(r => r.Linhas.Length));
            return resultado;
        }

        internal sealed class CabecalhoColuna
        {
            public CabecalhoColuna(String[] linhas, Fonte fonte) { Linhas = linhas; Fonte = fonte; }
            public String[] Linhas { get; }
            public Fonte Fonte { get; }
        }

        private static String[] QuebrarPorPalavras(String texto, float largura, Fonte fonte)
        {
            var linhas = new List<String>();
            var atual = "";
            foreach (var palavra in texto.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var teste = atual.Length == 0 ? palavra : atual + " " + palavra;
                if (atual.Length > 0 && fonte.MedirLarguraTexto(teste) > largura)
                {
                    linhas.Add(atual);
                    atual = palavra;
                }
                else
                {
                    atual = teste;
                }
            }
            if (atual.Length > 0) linhas.Add(atual);
            return linhas.ToArray();
        }

        public void DesenharCabecalho(Gfx gfx)
        {
            var cabecalhos = MontarCabecalhos(out int ml);
            float ac = ml * FonteCabecalho.AlturaLinha + 2F;

            float x = X;
            _DY = Y;

            if (CabecalhoDestacado)
            {
                gfx.BeginLocalState();
                gfx.SetFillColor(Constantes.CinzaFaixaTitulo, Constantes.CinzaFaixaTitulo, Constantes.CinzaFaixaTitulo);
                gfx.DrawRectangle(new RectangleF(X, _DY, Width, ac));
                gfx.Fill();
                gfx.EndLocalState();
            }

            for (int ic = 0; ic < Colunas.Count; ic++)
            {
                var coluna = Colunas[ic];
                float w = (Width * coluna.PorcentagemLargura) / 100F;
                var r = new RectangleF(x, _DY, w, ac);

                var rt = r.InflatedRetangle(1F);

                // Cabeçalho em maiúsculas: desce meia folga do descendente para as letras ficarem no meio da faixa.
                if (CabecalhoDestacado)
                    rt.Y += (FonteCabecalho.AlturaLinha - FonteCabecalho.Ascendente) / 2F;

                var tb = new TextStack(rt);
                tb.AlinhamentoVertical = AlinhamentoVertical.Centro;
                tb.AlinhamentoHorizontal = AlinhamentoHorizontal.Centro;

                foreach (var item in cabecalhos[ic].Linhas)
                {
                    tb.AddLine(item, cabecalhos[ic].Fonte);
                }

                tb.Draw(gfx);

                x += w;

                gfx.DrawRectangle(r);
                gfx.DrawRectangle(r.X, BoundingBox.Y, r.Width, BoundingBox.Height);
            }

            _DY += ac;

            gfx.Stroke();
        }


        public override void Draw(Gfx gfx)
        {

            base.Draw(gfx);
            gfx.SetLineWidth(0.25F);

            AjustarLargurasAoConteudo();
            DesenharCabecalho(gfx);


            while (LinhaAtual < Linhas.Count)
            {
                Boolean r = DesenharLinha(gfx);

                if (r)
                {
                    // Destaque divisório na base de cada item, inclusive o último (MOC 7.0, Anexo II, item 3.1.7).
                    gfx.BeginLocalState();
                    gfx.SetStrokeColor(0.5, 0.5, 0.5);
                    gfx.SetLineDash(6, 1);
                    gfx.DrawLine(new PointF(BoundingBox.Left, _DY), new PointF(BoundingBox.Right, _DY));
                    gfx.Stroke();
                    gfx.EndLocalState();

                    LinhaAtual++;
                }
                else
                {
                    break;
                }
            }

          





        }



        public override bool PossuiContono => false;
    }
}
