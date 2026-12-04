using DanfeSharp.Next.Graphics;
using System;
using System.Linq;

namespace DanfeSharp.Next
{
    class TextoSimples : ElementoBase
    {
        public String Texto { get; private set; }
        public AlinhamentoHorizontal AlinhamentoHorizontal { get; set; }
        public AlinhamentoVertical AlinhamentoVertical { get; set; }
        public float TamanhoFonte { get; set; }

        public bool Negrito { get; set; }

        /// <summary>
        /// Escreve o texto em cinza (#797979).
        /// </summary>
        public bool Cinza { get; set; }

        public TextoSimples(Estilo estilo, String texto) : base(estilo)
        {
            Texto = texto;
            AlinhamentoHorizontal = AlinhamentoHorizontal.Esquerda;
            AlinhamentoVertical = AlinhamentoVertical.Topo;
            TamanhoFonte = 6;
            
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            if (!String.IsNullOrWhiteSpace(Texto))
            {
                var r = BoundingBox.InflatedRetangle(0.75F);

                var texto = Cinza ? String.Join("\n", Texto.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).Select(l => TextBlock.MarcadorCinza + l)) : Texto;
                var tb = new TextBlock(texto, Negrito ? Estilo.CriarFonteNegrito(TamanhoFonte) : Estilo.CriarFonteRegular(TamanhoFonte));
                tb.AlinhamentoHorizontal = AlinhamentoHorizontal;
                tb.Width = r.Width;
              
                var y = r.Y;

                if(AlinhamentoVertical == AlinhamentoVertical.Centro)                
                    y += (r.Height - tb.Height) / 2F;                

                tb.SetPosition(r.X, y);
                tb.Draw(gfx);
            }

        }

       
    }
}
