using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    internal class BlocoCalculoIssqn : BlocoBase
    {
        public BlocoCalculoIssqn(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            var m = viewModel.CalculoIssqn;

            AdicionarLinhaCampos()
                .ComCampo("INSCRIÇÃO MUNICIPAL", m.InscricaoMunicipal, AlinhamentoHorizontal.Centro)
                .ComCampoNumerico("VALOR TOTAL DOS SERVIÇOS", m.ValorTotalServicos)
                .ComCampoNumerico("BASE DE CÁLCULO DO ISSQN", m.BaseIssqn)
                .ComCampoNumerico(viewModel.UsarLeiauteReformaTributaria ? "VALOR DO ISSQN" : "VALOR TOTAL DO ISSQN", m.ValorIssqn)
                .ComLargurasIguais();
        }

        // Nos modelos da NT 2026.010, o quadro fica no topo, logo após os totais; no leiaute anterior, no rodapé.
        public override PosicaoBloco Posicao => ViewModel.UsarLeiauteReformaTributaria ? PosicaoBloco.Topo : PosicaoBloco.Base;
        public override string Cabecalho => "CÁLCULO DO ISSQN";
    }
}
