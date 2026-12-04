using System;
using System.Linq;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Elementos;
using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    /// <summary>
    /// Define um bloco básico do DANFE.
    /// </summary>
    internal abstract class BlocoBase : ElementoBase
    {
        /// <summary>
        /// Constante de proporção dos campos para o formato retrato A4, porcentagem dividida pela largura desenhável.
        /// </summary>
        public const float Proporcao = 100F / 200F;

        public DanfeViewModel ViewModel { get; private set; }

        public abstract PosicaoBloco Posicao { get; }

        /// <summary>
        /// Pilha principal.
        /// </summary>
        public VerticalStack MainVerticalStack { get; private set; }

        /// <summary>
        /// Quando verdadeiro, o bloco é mostrado apenas na primeira página, caso contário é mostrado em todas elas.
        /// </summary>
        public virtual Boolean VisivelSomentePrimeiraPagina => true;

        public virtual String Cabecalho => null;

        public BlocoBase(DanfeViewModel viewModel, Estilo estilo) : base(estilo)
        {
            MainVerticalStack = new VerticalStack();
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            if (!String.IsNullOrWhiteSpace(Cabecalho))
            {
                // Nos modelos da NT 2026.010, o título fica em negrito dentro da borda do quadro.
                MainVerticalStack.Add(new CabecalhoBloco(estilo, Cabecalho) { Emoldurado = viewModel.UsarLeiauteReformaTributaria });
            }
        }

        public LinhaCampos AdicionarLinhaCampos()
        {
            var l = new LinhaCampos(Estilo, Width);
            l.Width = Width;
            l.Height = Constantes.CampoAltura;
            MainVerticalStack.Add(l);
            return l;
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);
            MainVerticalStack.SetPosition(X, Y);
            MainVerticalStack.Width = Width;
            MainVerticalStack.Draw(gfx);
        }

        public override float Height { get => MainVerticalStack.Height; set => throw new NotSupportedException(); }

        /// <summary>
        /// Repassa a largura às linhas, para que a altura do bloco já considere os campos que precisam de mais de uma
        /// linha antes de o bloco ser posicionado.
        /// </summary>
        public override float Width
        {
            get => base.Width;
            set
            {
                base.Width = value;
                if (MainVerticalStack == null) return;
                MainVerticalStack.Width = value;
                foreach (var linha in MainVerticalStack.Drawables.OfType<FlexibleLine>()) linha.Width = value;
            }
        }
        public override bool PossuiContono => false;            
    }
}
