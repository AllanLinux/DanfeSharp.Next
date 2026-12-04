using System;
using System.Collections.Generic;
using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    /// <summary>
    /// Continuação das informações complementares nas folhas adicionais, abaixo da identificação do emitente
    /// (MOC 7.0 Anexo II, itens 3.1.8 e 3.5).
    /// </summary>
    internal class BlocoContinuacaoInformacoesComplementares : BlocoBase
    {
        private readonly CampoMultilinha _campo;
        private readonly FlexibleLine _linha;

        public BlocoContinuacaoInformacoesComplementares(DanfeViewModel viewModel, Estilo estilo, IEnumerable<String> linhas) : base(viewModel, estilo)
        {
            // As linhas já vêm quebradas na largura do quadro da primeira folha, que é menor: cabem sem nova quebra.
            _campo = new CampoMultilinha("Informações Complementares", String.Join("\n", linhas), estilo);
            _linha = new FlexibleLine() { Height = _campo.Height }.ComElemento(_campo).ComLarguras(0);
            MainVerticalStack.Add(_linha);
        }

        public List<String> LinhasExcedentes => _campo.LinhasExcedentes;

        public override float Width
        {
            get => base.Width;
            set
            {
                base.Width = value;
                if (_linha == null) return;
                _linha.Width = value;
                _linha.Posicionar();
                _campo.Height = Constantes.CampoAltura;
                _linha.Height = _campo.Height;
            }
        }

        public void LimitarAltura(float alturaMaxima)
        {
            _campo.Height = Constantes.CampoAltura;
            _campo.LimitarAltura(float.MaxValue);
            _linha.Height = _campo.Height;
            if (Height <= alturaMaxima) return;

            _campo.LimitarAltura(alturaMaxima - (Height - _campo.Height));
            _linha.Height = _campo.Height;
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
        // MOC 7.0 Anexo II, item 3.1.8: a continuação fica "neste mesmo quadro", com o mesmo título da primeira folha.
        public override string Cabecalho => "Dados adicionais";
    }
}
