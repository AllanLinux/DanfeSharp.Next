using DanfeSharp.Next.CTe;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using DanfeSharp.Next;
using System;
using System.Collections.Generic;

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
        /// Largura do quadro do QR Code, em mm, no leiaute anterior. Comporta o QR Code na altura mínima do bloco.
        /// </summary>
        public const float LarguraQrCode = AlturaMinima + 2F;

        // Proporções medidas no modelo vertical da NT 2026.010: o QR Code é um quadro à parte, separado dos dados
        // adicionais pelo espaço entre quadros, com cerca de 21% da largura; nos dados adicionais, as informações
        // complementares ficam com cerca de 57% e o reservado ao fisco com o restante.
        private const float PorcentagemQuadroQrCodeNt = 21F;
        private const float PorcentagemInfComplementaresComQrCodeNt = 57F;

        /// <summary>
        /// QR Code em quadro separado, à direita dos dados adicionais, como nos modelos da NT 2026.010.
        /// </summary>
        private bool QrCodeEmQuadroSeparado => _cQrCode != null && ViewModel.UsarLeiauteReformaTributaria;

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
                _cQrCode = new CaixaQrCode(estilo, ViewModel.QrCode, AlturaMinima)
                {
                    Titulo = "QR CODE",
                    TituloEmFaixa = ViewModel.UsarLeiauteReformaTributaria
                };

                if (!QrCodeEmQuadroSeparado) _Linha.ComElemento(_cQrCode);
            }

            DefinirLarguras(0);

            MainVerticalStack.Add(_Linha);
        }

        /// <summary>
        /// Distribui as larguras da linha. No leiaute anterior, o QR Code tem largura fixa em mm, convertida para a
        /// largura do bloco.
        /// </summary>
        private void DefinirLarguras(float larguraBloco)
        {
            if (_cQrCode == null)
            {
                _Linha.ComLarguras(InfComplementaresLarguraPorcentagem, 0);
                return;
            }

            if (QrCodeEmQuadroSeparado)
            {
                _Linha.ComLarguras(PorcentagemInfComplementaresComQrCodeNt, 0);
                return;
            }

            float pQr = larguraBloco > 0 ? LarguraQrCode * 100F / larguraBloco : 12F;
            _Linha.ComLarguras(InfComplementaresLarguraPorcentagem - pQr, 0, pQr);
        }

        /// <summary>
        /// Largura do quadro do QR Code separado, em mm.
        /// </summary>
        private float LarguraQuadroQrCode => QrCodeEmQuadroSeparado ? Width * PorcentagemQuadroQrCodeNt / 100F : 0;

        /// <summary>
        /// Largura dos dados adicionais (título, informações complementares e reservado ao fisco), em mm.
        /// </summary>
        private float LarguraDadosAdicionais => QrCodeEmQuadroSeparado ? Width - LarguraQuadroQrCode - Constantes.EspacoEntreQuadros : Width;

        public override float Width
        {
            get => base.Width;
            set
            {
                base.Width = value;
                // Força o ajuste da altura do InfComplementares
                if (_cInfComplementares != null && _Linha != null)
                {
                    DefinirLarguras(LarguraDadosAdicionais);
                    _Linha.Width = LarguraDadosAdicionais;
                    _Linha.Posicionar();
                    _cInfComplementares.Height = AlturaMinima;
                    _Linha.Height = _cInfComplementares.Height;
                }
            }
        }

        /// <summary>
        /// Linhas das informações complementares que não couberam no quadro e continuam nas folhas seguintes. O MOC
        /// 7.0 Anexo II não prevê aviso de continuação em folhas adicionais (o "CONTINUA NO VERSO" do item 3.4 vale só
        /// para o verso), por isso nenhum texto é acrescentado.
        /// </summary>
        public List<String> LinhasExcedentes => _cInfComplementares.LinhasExcedentes;

        /// <summary>
        /// Limita a altura do quadro, em mm. MOC 7.0 Anexo II, item 3.1.8: sem espaço no quadro, as informações
        /// complementares continuam na folha seguinte (item 3.5).
        /// </summary>
        public void LimitarAltura(float alturaMaxima)
        {
            _cInfComplementares.Height = AlturaMinima;
            _cInfComplementares.LimitarAltura(float.MaxValue);
            _Linha.Height = _cInfComplementares.Height;
            if (Height <= alturaMaxima) return;

            _cInfComplementares.LimitarAltura(alturaMaxima - (Height - _cInfComplementares.Height));
            _Linha.Height = _cInfComplementares.Height;
        }

        public override void Draw(Gfx gfx)
        {
            if (!QrCodeEmQuadroSeparado)
            {
                base.Draw(gfx);
                return;
            }

            MainVerticalStack.SetPosition(X, Y);
            MainVerticalStack.Width = LarguraDadosAdicionais;
            MainVerticalStack.Draw(gfx);

            _cQrCode.SetPosition(X + Width - LarguraQuadroQrCode, Y);
            _cQrCode.Width = LarguraQuadroQrCode;
            _cQrCode.Height = Height;
            _cQrCode.Draw(gfx);
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Base;
        public override string Cabecalho => "Dados adicionais";
    }
}
