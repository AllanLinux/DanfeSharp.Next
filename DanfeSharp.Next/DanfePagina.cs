using System;
using System.Drawing;
using System.Linq;
using DanfeSharp.Next.Blocos;
using DanfeSharp.Next.Graphics;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace DanfeSharp.Next
{
    internal class DanfePagina
    {
        public Danfe Danfe { get; private set; }
        public PdfPage PdfPage { get; private set; }
        public Gfx Gfx { get; private set; }
        public RectangleF RetanguloNumeroFolhas { get;  set; }
        public RectangleF RetanguloCorpo { get; private set; }
        public RectangleF RetanguloDesenhavel { get; private set; }
        public RectangleF RetanguloCreditos { get; private set; }
        public RectangleF Retangulo { get; private set; }

        public DanfePagina(Danfe danfe)
        {
            Danfe = danfe ?? throw new ArgumentNullException(nameof(danfe));
            if (Danfe.ViewModel.Orientacao == Orientacao.Retrato)            
                Retangulo = new RectangleF(0, 0, Constantes.A4Largura, Constantes.A4Altura);            
            else            
                Retangulo = new RectangleF(0, 0, Constantes.A4Altura, Constantes.A4Largura);
            
            RetanguloDesenhavel = Retangulo.InflatedRetangle(Danfe.ViewModel.Margem);
            RetanguloCreditos = new RectangleF(RetanguloDesenhavel.X, RetanguloDesenhavel.Bottom + Danfe.EstiloPadrao.PaddingSuperior, RetanguloDesenhavel.Width, Retangulo.Height - RetanguloDesenhavel.Height - Danfe.EstiloPadrao.PaddingSuperior);

            PdfPage = Danfe.AdicionarPagina(Retangulo.Width, Retangulo.Height);
            Gfx = new Gfx(XGraphics.FromPdfPage(PdfPage));
        }

        public void DesenharCreditos()
        {
            if (!Danfe.ImprimirCreditos) return;
            Gfx.DrawString(Danfe.Creditos, RetanguloCreditos, Danfe.EstiloPadrao.CriarFonteItalico(6), AlinhamentoHorizontal.Direita);
        }

        private void DesenharCanhoto()
        {
            if (Danfe.ViewModel.QuantidadeCanhotos == 0) return;

            var canhoto = Danfe.Canhoto;
            canhoto.SetPosition(RetanguloDesenhavel.Location);

            if (Danfe.ViewModel.Orientacao == Orientacao.Retrato)
            {           
                canhoto.Width = RetanguloDesenhavel.Width;

                for (int i = 0; i < Danfe.ViewModel.QuantidadeCanhotos; i++)
                {
                    canhoto.Draw(Gfx);
                    canhoto.Y += canhoto.Height;
                }

                RetanguloDesenhavel = RetanguloDesenhavel.CutTop(canhoto.Height * Danfe.ViewModel.QuantidadeCanhotos);
            }
            else
            {
                canhoto.Width = RetanguloDesenhavel.Height;
                Gfx.BeginLocalState();
                Gfx.Rotacionar90AntiHorario(canhoto.Width + canhoto.X + canhoto.Y);

                for (int i = 0; i < Danfe.ViewModel.QuantidadeCanhotos; i++)
                {
                    canhoto.Draw(Gfx);
                    canhoto.Y += canhoto.Height;
                }              

                Gfx.EndLocalState();
                RetanguloDesenhavel = RetanguloDesenhavel.CutLeft(canhoto.Height * Danfe.ViewModel.QuantidadeCanhotos);

            }
        }

        public void DesenhaNumeroPaginas(int n, int total)
        {
            if (n <= 0) throw new ArgumentOutOfRangeException(nameof(n));
            if (total <= 0) throw new ArgumentOutOfRangeException(nameof(n));
            if (n > total) throw new ArgumentOutOfRangeException("O número da página atual deve ser menor que o total.");

            Gfx.DrawString($"Folha {n}/{total}", RetanguloNumeroFolhas, Danfe.EstiloPadrao.FonteNumeroFolhas, AlinhamentoHorizontal.Centro);
            Gfx.Flush();
        }

        public void DesenharAvisoHomologacao()
        {
            // Quando os quadros ocupam a folha quase toda e não sobra corpo para a tabela, a marca d'água vai no centro da folha.
            var area = RetanguloCorpo.Height >= 20F ? RetanguloCorpo : Retangulo;

            TextStack ts = new TextStack(area) { AlinhamentoVertical = AlinhamentoVertical.Centro, AlinhamentoHorizontal = AlinhamentoHorizontal.Centro, LineHeightScale = 1F }
                        .AddLine("SEM VALOR FISCAL", Danfe.EstiloPadrao.CriarFonteRegular(48))
                        .AddLine("AMBIENTE DE HOMOLOGAÇÃO", Danfe.EstiloPadrao.CriarFonteRegular(30));

            Gfx.BeginLocalState();
            Gfx.SetFillColor(0.35, 0.35, 0.35);
            ts.Draw(Gfx);
            Gfx.EndLocalState();
        }

        public void DesenharBlocos(bool isPrimeirapagina = false)
        {
            if (isPrimeirapagina && Danfe.ViewModel.QuantidadeCanhotos > 0) DesenharCanhoto();

            var blocos = (isPrimeirapagina ? Danfe._Blocos : Danfe._Blocos.Where(x => x.VisivelSomentePrimeiraPagina == false)).ToList();

            // Nos modelos da NT 2026.010 cada quadro tem a própria borda, separado dos vizinhos por um espaço.
            float espaco = Danfe.ViewModel.UsarLeiauteReformaTributaria ? Constantes.EspacoEntreQuadros : 0F;

            foreach (var bloco in blocos)
                bloco.Width = RetanguloDesenhavel.Width;

            // MOC 7.0 Anexo II, item 3.1.8: as informações complementares que não cabem, deixando o espaço mínimo da
            // tabela de produtos, continuam na folha seguinte (item 3.5).
            var dadosAdicionais = blocos.OfType<BlocoDadosAdicionais>().FirstOrDefault();
            if (dadosAdicionais != null)
            {
                float outros = blocos.Where(b => b != dadosAdicionais).Sum(b => b.Height + espaco);
                dadosAdicionais.LimitarAltura(RetanguloDesenhavel.Height - outros - espaco - Danfe.AlturaMinimaTabela);
            }

            foreach (var bloco in blocos)
            {
                if (bloco.Posicao == PosicaoBloco.Topo)
                {
                    bloco.SetPosition(RetanguloDesenhavel.Location);
                    RetanguloDesenhavel = RetanguloDesenhavel.CutTop(bloco.Height + espaco);
                }
                else
                {
                    bloco.SetPosition(RetanguloDesenhavel.X, RetanguloDesenhavel.Bottom - bloco.Height);
                    RetanguloDesenhavel = RetanguloDesenhavel.CutBottom(bloco.Height + espaco);
                }

                bloco.Draw(Gfx);

                if (bloco is BlocoIdentificacaoEmitente)
                {
                    var rf = (bloco as BlocoIdentificacaoEmitente).RetanguloNumeroFolhas;
                    RetanguloNumeroFolhas = rf;
                }
            }

            RetanguloCorpo = RetanguloDesenhavel;
            Gfx.Flush();
        }
    }
}
