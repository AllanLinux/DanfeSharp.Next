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

        // Menor fatia que as colunas flexíveis mantêm ao ceder espaço para os valores.
        private const float PorcentagemMinimaFlexivel = 15F;

        private bool _LargurasAjustadasAoConteudo;

        /// <summary>
        /// Alarga as colunas alinhadas à direita (valores) cujo conteúdo não cabe em uma linha, tirando o espaço
        /// das colunas flexíveis. Assim um valor como 1.920.405,15 não é quebrado no meio.
        /// </summary>
        private void AjustarLargurasAoConteudo()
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
                    .Select(t => FonteCorpo.MedirLarguraTexto(t))
                    .DefaultIfEmpty(0)
                    .Max();

                float necessaria = (maior + folga) * 100F / Width;
                if (necessaria > c.PorcentagemLargura)
                {
                    faltando += necessaria - c.PorcentagemLargura;
                    c.PorcentagemLargura = necessaria;
                }
            }

            if (faltando <= 0) return;

            float disponivel = flexiveis.Sum(c => Math.Max(0, c.PorcentagemLargura - PorcentagemMinimaFlexivel));
            float retirar = Math.Min(faltando, disponivel);

            foreach (var c in flexiveis)
            {
                float cota = disponivel > 0 ? Math.Max(0, c.PorcentagemLargura - PorcentagemMinimaFlexivel) / disponivel : 0;
                c.PorcentagemLargura -= retirar * cota;
            }

            // Sem espaço suficiente nas flexíveis, reduz as colunas alargadas na proporção, para a soma voltar a 100%.
            float soma = Colunas.Sum(c => c.PorcentagemLargura);
            if (soma > 100F)
            {
                float fator = 100F / soma;
                foreach (var c in Colunas) c.PorcentagemLargura *= fator;
            }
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

        public void DesenharCabecalho(Gfx gfx)
        {
            var ml = Colunas.Max(c => c.Cabecalho.Length);
            float ac = ml * FonteCabecalho.AlturaLinha + 2F;

            float x = X;
            _DY = Y;

            foreach (var coluna in Colunas)
            {
                float w = (Width * coluna.PorcentagemLargura) / 100F;
                var r = new RectangleF(x, _DY, w, ac);

                var tb = new TextStack(r.InflatedRetangle(1F));
                tb.AlinhamentoVertical = AlinhamentoVertical.Centro;
                tb.AlinhamentoHorizontal = AlinhamentoHorizontal.Centro;

                foreach (var item in coluna.Cabecalho)
                {
                    tb.AddLine(item, FonteCabecalho);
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
