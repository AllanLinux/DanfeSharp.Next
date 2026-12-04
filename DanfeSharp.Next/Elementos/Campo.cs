using DanfeSharp.Next.Graphics;
using System;
using System.Drawing;

namespace DanfeSharp.Next
{
    /// <summary>
    /// Campo de única linha.
    /// </summary>
    internal class Campo : ElementoBase, IAlturaNecessaria
    {
        public virtual String Cabecalho { get; set; }
        public virtual String Conteudo { get; set; }

        public AlinhamentoHorizontal AlinhamentoHorizontalConteudo { get; set; }

        public Boolean IsConteudoNegrito { get; set; }

        /// <summary>
        /// Mantém o alinhamento do conteúdo mesmo com <see cref="Estilo.CamposModeloNt2026010"/>, que alinha os
        /// demais campos à esquerda.
        /// </summary>
        public Boolean AlinhamentoFixo { get; set; }

        /// <summary>
        /// Mantém o negrito do conteúdo mesmo com <see cref="Estilo.CamposModeloNt2026010"/>.
        /// </summary>
        public Boolean NegritoFixo { get; set; }

        /// <summary>
        /// Mantém o conteúdo numa linha só (reduzindo a fonte se preciso) mesmo com <see cref="Estilo.QuebrarConteudoCampos"/>.
        /// Ex.: a chave de acesso, que o MOC 7.0 Anexo II, item 3.7.5, só exige em negrito, sem tamanho mínimo.
        /// </summary>
        public Boolean LinhaUnica { get; set; }

        public Campo(String cabecalho, String conteudo, Estilo estilo, AlinhamentoHorizontal alinhamentoHorizontalConteudo = AlinhamentoHorizontal.Esquerda) : base(estilo)
        {
            Cabecalho = cabecalho;
            this.Conteudo = conteudo;
            AlinhamentoHorizontalConteudo = alinhamentoHorizontalConteudo;
            IsConteudoNegrito = true;
            Height = Constantes.CampoAltura;
        }

        protected virtual void DesenharCabecalho(Gfx gfx)
        {
            if (String.IsNullOrWhiteSpace(Cabecalho)) return;

            if (Estilo.CamposModeloNt2026010)
            {
                gfx.BeginLocalState();
                gfx.SetFillColor(Estilo.CinzaRotuloCampo, Estilo.CinzaRotuloCampo, Estilo.CinzaRotuloCampo);
            }

            // Rótulo vindo do XML (ex.: nome do componente do valor no DACTE) que não cabe na largura: reduz só ele,
            // para não invadir o campo vizinho. Os rótulos fixos do DANFE cabem no tamanho normal.
            var fonte = Estilo.FonteCampoCabecalho;
            var rotulo = Cabecalho.ToUpper();
            float largura = fonte.MedirLarguraTexto(rotulo);
            if (largura > RetanguloDesenhvael.Width && RetanguloDesenhvael.Width > 0)
            {
                fonte = fonte.Clonar();
                fonte.Tamanho = fonte.Tamanho * RetanguloDesenhvael.Width / largura;
            }

            gfx.DrawString(rotulo, RetanguloDesenhvael, fonte, AlinhamentoHorizontal.Esquerda, AlinhamentoVertical.Topo);

            if (Estilo.CamposModeloNt2026010) gfx.EndLocalState();
        }

        private Fonte FonteConteudo()
        {
            bool negrito = IsConteudoNegrito && (!Estilo.CamposModeloNt2026010 || NegritoFixo);
            return (negrito ? Estilo.FonteCampoConteudoNegrito : Estilo.FonteCampoConteudo).Clonar();
        }

        private float _alturaLargura = -1;
        private String _alturaConteudo;
        private float _alturaValor;

        /// <summary>
        /// Com <see cref="Estilo.QuebrarConteudoCampos"/>, o conteúdo que não cabe numa linha é quebrado em mais
        /// linhas, no tamanho normal da fonte (MOC 7.0 Anexo II, itens 3.1 e 3.7.9), e o campo precisa de mais altura.
        /// </summary>
        public virtual float AlturaNecessaria(float largura)
        {
            if (!Estilo.QuebrarConteudoCampos || LinhaUnica || String.IsNullOrWhiteSpace(Conteudo)) return 0;
            if (largura == _alturaLargura && Conteudo == _alturaConteudo) return _alturaValor;

            var fonte = FonteConteudo();
            float w = largura - 2 * Estilo.PaddingHorizontal;
            float altura = 0;
            if (w > 0 && fonte.MedirLarguraTexto(Conteudo) > w)
            {
                var tb = new TextBlock(Conteudo, fonte) { Width = w };
                altura = Constantes.CampoAltura + tb.Height - fonte.AlturaLinha;
            }

            _alturaLargura = largura;
            _alturaConteudo = Conteudo;
            _alturaValor = altura;
            return altura;
        }

        protected virtual void DesenharConteudo(Gfx gfx)
        {
            var rDesenhavel = RetanguloDesenhvael;
            var texto = Conteudo;

            bool modeloNt = Estilo.CamposModeloNt2026010;
            var alinhamento = modeloNt && !AlinhamentoFixo ? AlinhamentoHorizontal.Esquerda : AlinhamentoHorizontalConteudo;

            var fonte = FonteConteudo();

            if (!String.IsNullOrWhiteSpace(Conteudo))
            {
                var textWidth = fonte.MedirLarguraTexto(Conteudo);

                if (textWidth > rDesenhavel.Width && Estilo.QuebrarConteudoCampos && !LinhaUnica)
                {
                    // Em mais linhas, sem reduzir a fonte nem cortar o texto; a linha de campos cresce (AlturaNecessaria).
                    var tb = new TextBlock(Conteudo, fonte) { Width = rDesenhavel.Width, AlinhamentoHorizontal = alinhamento };
                    float topo = rDesenhavel.Y + Estilo.FonteCampoCabecalho.AlturaLinha;
                    tb.SetPosition(rDesenhavel.X, Math.Max(topo, rDesenhavel.Bottom - tb.Height));
                    tb.Draw(gfx);
                    return;
                }

                // Trata o overflown
                if (textWidth > rDesenhavel.Width)
                {
                    fonte.Tamanho = rDesenhavel.Width * fonte.Tamanho / textWidth;

                    if (fonte.Tamanho < Estilo.FonteTamanhoMinimo)
                    {
                        fonte.Tamanho = Estilo.FonteTamanhoMinimo;

                        texto = "...";
                        String texto2;

                        for (int i = 1; i <= Conteudo.Length; i++)
                        {
                            texto2 = Conteudo.Substring(0, i) + "...";
                            if (fonte.MedirLarguraTexto(texto2) < rDesenhavel.Width)
                            {
                                texto = texto2;
                            }
                            else
                            {
                                break;
                            }

                        }
                    }
                }

                gfx.DrawString(texto, rDesenhavel, fonte, alinhamento, AlinhamentoVertical.Base);

            }
        }


        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);
            DesenharCabecalho(gfx);
            DesenharConteudo(gfx);
        }

        public RectangleF RetanguloDesenhvael => BoundingBox.InflatedRetangle(Estilo.PaddingSuperior, Estilo.PaddingInferior, Estilo.PaddingHorizontal);

        public override string ToString()
        {
            return Cabecalho;
        }
    }
}
