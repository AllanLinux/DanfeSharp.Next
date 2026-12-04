using DanfeSharp.Next.Elementos;
using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    internal class BlocoCanhoto : BlocoBase
    {
        public const float TextoRecebimentoAltura = 10;
        public const float AlturaLinha2 = 9;
        private const float LarguraNumeroNfP = 16;

        private readonly TextoSimples _textoRecebimento;
        private readonly NumeroNfSerie _nfe;
        private readonly VerticalStack _coluna1;
        private readonly FlexibleLine _linha;

        public BlocoCanhoto(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            _textoRecebimento = new TextoSimples(estilo, viewModel.TextoRecebimento) { Height = TextoRecebimentoAltura, TamanhoFonte = estilo.CamposModeloNt2026010 ? 7 : 8, Negrito = estilo.CamposModeloNt2026010 };
            _nfe = new NumeroNfSerie(estilo, viewModel.TextoNumeroNf, viewModel.TextoSerieNf) { Height = AlturaLinha2 + TextoRecebimentoAltura, Width = 30 };

            var campos = new LinhaCampos(Estilo) { Height = AlturaLinha2 }
               .ComCampo("Data de Recebimento", null)
               .ComCampo("Identificação e assinatura do recebedor", null)
               .ComLarguras(50, 0);

            _coluna1 = new VerticalStack();
            _coluna1.Add(_textoRecebimento, campos);

            _linha = new FlexibleLine() { Height = _coluna1.Height }
            .ComElemento(_coluna1)
            .ComElemento(_nfe)
            .ComLarguras(0, LarguraNumeroNfP);

            MainVerticalStack.Add(_linha, new LinhaTracejada(2));
        }

        /// <summary>
        /// O texto "Recebemos de..." leva a razão social (até 60 caracteres) e, no leiaute anterior, o destinatário:
        /// quando não cabe na altura do campo, o canhoto cresce em vez de o texto invadir os campos de baixo.
        /// </summary>
        public override float Width
        {
            get => base.Width;
            set
            {
                base.Width = value;
                if (_linha == null) return;

                float largura = value * (100 - LarguraNumeroNfP) / 100F - 1.5F;
                float necessaria = TextoRecebimentoAltura;
                if (largura > 0 && !string.IsNullOrWhiteSpace(_textoRecebimento.Texto))
                {
                    var tb = new TextBlock(_textoRecebimento.Texto, _textoRecebimento.Negrito ? Estilo.CriarFonteNegrito(_textoRecebimento.TamanhoFonte) : Estilo.CriarFonteRegular(_textoRecebimento.TamanhoFonte)) { Width = largura };
                    necessaria = System.Math.Max(TextoRecebimentoAltura, tb.Height + 1.5F);
                }

                _textoRecebimento.Height = necessaria;
                _linha.Height = _coluna1.Height;
                _nfe.Height = _coluna1.Height;
            }
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;

    }
}
