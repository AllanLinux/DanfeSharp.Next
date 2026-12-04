using System;
using System.Linq;
using DanfeSharp.Next.Graphics;

namespace DanfeSharp.Next.CTe
{
    /// <summary>
    /// Caixa com linhas de texto centralizadas.
    /// </summary>
    internal class CaixaTexto : ElementoBase
    {
        private readonly Tuple<String, Fonte>[] _Linhas;

        public CaixaTexto(Estilo estilo, float altura, params Tuple<String, Fonte>[] linhas) : base(estilo)
        {
            _Linhas = linhas;
            Height = altura;
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            var ts = new TextStack(BoundingBox.InflatedRetangle(1F)) { AlinhamentoHorizontal = AlinhamentoHorizontal.Centro, AlinhamentoVertical = AlinhamentoVertical.Centro };
            foreach (var l in _Linhas.Where(l => !String.IsNullOrWhiteSpace(l.Item1)))
                ts.AddLine(l.Item1, l.Item2);

            ts.Draw(gfx);
        }
    }

    /// <summary>
    /// Caixa com o QR Code centralizado.
    /// </summary>
    internal class CaixaQrCode : ElementoBase
    {
        private readonly String _Texto;

        public CaixaQrCode(Estilo estilo, String texto, float altura) : base(estilo)
        {
            _Texto = texto;
            Height = altura;
        }

        /// <summary>
        /// Título em negrito no topo da caixa (ex.: "QR CODE" no DANFE da NT 2026.010). Nulo: só o QR Code.
        /// </summary>
        public String Titulo { get; set; }

        /// <summary>
        /// Título centralizado numa faixa cinza com borda, como o "QR CODE" dos modelos da NT 2026.010.
        /// </summary>
        public bool TituloEmFaixa { get; set; }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            var area = BoundingBox;

            if (!String.IsNullOrEmpty(Titulo) && TituloEmFaixa)
            {
                var faixa = new CabecalhoBloco(Estilo, Titulo) { Emoldurado = true, Centralizado = true };
                faixa.SetPosition(X, Y);
                faixa.Width = Width;
                faixa.Draw(gfx);
                area = area.CutTop(faixa.Height);
            }
            else if (!String.IsNullOrEmpty(Titulo))
            {
                var fonte = Estilo.CriarFonteNegrito(7);
                gfx.DrawString(Titulo, area.InflatedRetangle(0.5F), fonte, AlinhamentoHorizontal.Centro);
                area = area.CutTop(fonte.AlturaLinha + 0.5F);
            }

            float lado = Math.Min(area.Width, area.Height) - 2F;
            var qr = new QrCode(_Texto, lado);
            qr.SetPosition(area.X + (area.Width - lado) / 2F, area.Y + (area.Height - lado) / 2F);
            qr.Draw(gfx);
        }
    }
}
