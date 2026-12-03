using System;
using DanfeSharp.Next.Graphics;

namespace DanfeSharp.Next
{
    /// <summary>
    /// Cabeçalho do bloco, normalmente um texto em caixa alta.
    /// </summary>
    internal class CabecalhoBloco : ElementoBase
    {
        public const float MargemSuperior = 0.8F;

        // Altura e recuo do título emoldurado, em mm.
        private const float AlturaEmoldurado = 3.2F;
        private const float RecuoEmoldurado = 0.8F;

        public String Cabecalho { get; set; }

        /// <summary>
        /// Desenha o título em negrito dentro de uma faixa com borda, colada aos campos do quadro, como nos modelos de
        /// referência da NT 2026.010. Quando falso, o título fica acima do quadro, sem borda (leiaute anterior).
        /// </summary>
        public bool Emoldurado { get; set; }

        public CabecalhoBloco(Estilo estilo, String cabecalho) : base(estilo)
        {
            Cabecalho = cabecalho ?? throw new ArgumentNullException(cabecalho);
        }

        private Fonte FonteEmoldurado => Estilo.CriarFonteNegrito(Estilo.FonteBlocoCabecalho.Tamanho);

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            if (Emoldurado)
            {
                gfx.DrawRectangle(BoundingBox);
                gfx.Stroke();
                gfx.DrawString(Cabecalho.ToUpper(), BoundingBox.CutLeft(RecuoEmoldurado), FonteEmoldurado,
                    AlinhamentoHorizontal.Esquerda, AlinhamentoVertical.Centro);
                return;
            }

            gfx.DrawString(Cabecalho.ToUpper(), BoundingBox, Estilo.FonteBlocoCabecalho,
                AlinhamentoHorizontal.Esquerda, AlinhamentoVertical.Base );
        }

        public override float Height
        {
            get => Emoldurado ? AlturaEmoldurado : MargemSuperior + Estilo.FonteBlocoCabecalho.AlturaLinha;
            set => throw new NotSupportedException();
        }

        public override bool PossuiContono => false;
    }
}
