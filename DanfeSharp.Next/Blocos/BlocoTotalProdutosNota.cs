using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    /// <summary>
    /// Quadro "Total dos produtos e total da nota" do leiaute da Reforma Tributária (NT 2026.010).
    /// </summary>
    class BlocoTotalProdutosNota : BlocoBase
    {
        public BlocoTotalProdutosNota(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            var m = ViewModel.CalculoImposto;
            bool paisagem = ViewModel.IsPaisagem;

            var linha = AdicionarLinhaCampos()
            .ComCampoNumerico("Valor total dos produtos", m.ValorTotalProdutos)
            .ComCampoNumerico("Valor do frete", m.ValorFrete)
            .ComCampoNumerico("Valor do seguro", m.ValorSeguro)
            .ComCampoNumerico("Desconto", m.Desconto)
            .ComCampoNumerico(paisagem ? "Outras despesas acessórias" : "Outras despesas", m.OutrasDespesas);

            if (paisagem)
            {
                // Na paisagem, a altura é o recurso escasso: o total da nota fica na mesma linha, para sobrar
                // espaço para a tabela de produtos.
                linha.ComCampoNumerico("Valor total da nota", m.ValorTotalNota).ComLargurasIguais();
                return;
            }

            linha.ComLargurasIguais();

            // No modelo retrato da NT 2026.010, o valor total da nota fica sozinho na segunda linha,
            // com a largura de um campo da linha de cima.
            AdicionarLinhaCampos()
            .ComCampoNumerico("Valor total da nota", m.ValorTotalNota)
            .ComLarguras(20F);
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
        public override string Cabecalho => "Total dos produtos e total da nota";
    }
}
