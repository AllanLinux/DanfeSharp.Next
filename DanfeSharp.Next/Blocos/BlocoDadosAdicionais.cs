using DanfeSharp.Next.CTe;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using DanfeSharp.Next;
using System;

namespace DanfeSharp.Next.Blocos
{
    internal class BlocoDadosAdicionais : BlocoBase
    {
        public const float AlturaMinima = 25;
        private CampoMultilinha _cInfComplementares;
        private FlexibleLine _Linha;
        private Campo _cReservadoFisco;
        private CaixaQrCode _cQrCode;
        public const float InfComplementaresLarguraPorcentagem = 75;

        /// <summary>
        /// Largura do quadro do QR Code, em mm. Comporta o QR Code na altura mínima do bloco.
        /// </summary>
        public const float LarguraQrCode = AlturaMinima + 2F;

        public BlocoDadosAdicionais(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            _cInfComplementares = new CampoMultilinha("Informações Complementares", ViewModel.TextoAdicional(), estilo);
            _cReservadoFisco = new CampoMultilinha("Reservado ao fisco", ViewModel.TextoAdicionalFisco(), estilo);

            _Linha = new FlexibleLine() { Height = _cInfComplementares.Height }
            .ComElemento(_cInfComplementares)
            .ComElemento(_cReservadoFisco);

            // NT 2026.010 item 4.5: quadro do QR Code à direita dos dados adicionais, só quando a nota o possuir.
            if (ViewModel.UsarQrCode)
            {
                _cQrCode = new CaixaQrCode(estilo, ViewModel.QrCode, AlturaMinima) { Titulo = "QR CODE" };
                _Linha.ComElemento(_cQrCode);
            }

            DefinirLarguras(0);

            MainVerticalStack.Add(_Linha);
        }

        /// <summary>
        /// Distribui as larguras da linha. O QR Code tem largura fixa em mm, convertida para a largura do bloco.
        /// </summary>
        private void DefinirLarguras(float larguraBloco)
        {
            if (_cQrCode == null)
            {
                _Linha.ComLarguras(InfComplementaresLarguraPorcentagem, 0);
                return;
            }

            float pQr = larguraBloco > 0 ? LarguraQrCode * 100F / larguraBloco : 12F;
            _Linha.ComLarguras(InfComplementaresLarguraPorcentagem - pQr, 0, pQr);
        }

        public override float Width
        {
            get => base.Width;
            set
            {
                base.Width = value;
                // Força o ajuste da altura do InfComplementares
                if (_cInfComplementares != null && _Linha != null)
                {
                    DefinirLarguras(value);
                    _Linha.Width = value;
                    _Linha.Posicionar();
                    _cInfComplementares.Height = AlturaMinima;
                    _Linha.Height = _cInfComplementares.Height;
                }
            }
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Base;
        public override string Cabecalho => "Dados adicionais";
    }
}
