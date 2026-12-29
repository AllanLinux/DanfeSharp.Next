using System;
using System.Linq;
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
            .ComCampoNumerico("Valor total dos produtos", TotalProdutos())
            .ComCampoNumerico("Valor do frete", m.ValorFreteFinal ?? m.ValorFrete)
            .ComCampoNumerico("Valor do seguro", m.ValorSeguroFinal ?? m.ValorSeguro)
            .ComCampoNumerico("Desconto", m.DescontoFinal ?? m.Desconto)
            .ComCampoNumerico(paisagem ? "Outras despesas acessórias" : "Outras despesas", m.OutrasDespesasFinal ?? m.OutrasDespesas);

            if (paisagem)
            {
                // Na paisagem, a altura é o recurso escasso: o total da nota fica na mesma linha, para sobrar
                // espaço para a tabela de produtos.
                linha.ComCampoNumerico("Valor total da nota", m.ValorFinalNota).EmNegrito().ComLargurasIguais();
                return;
            }

            linha.ComLargurasIguais();

            // No modelo retrato da NT 2026.010, o valor total da nota ocupa sozinho toda a segunda linha.
            AdicionarLinhaCampos()
            .ComCampoNumerico("Valor total da nota", m.ValorFinalNota).EmNegrito()
            .ComLargurasIguais();
        }

        /// <summary>
        /// Soma dos valores totais comerciais dos itens (NT 2026.010 item 4.11): vProdFinalTot ou, sem ele, a soma dos itens
        /// quando algum tiver o valor final. Sem valores finais, é o vProd da nota.
        /// </summary>
        private double? TotalProdutos()
        {
            var m = ViewModel.CalculoImposto;
            if (m.ValorTotalProdutosFinal.HasValue) return m.ValorTotalProdutosFinal;

            return ViewModel.Produtos.Any(p => p.ValorTotalFinal.HasValue)
                ? Math.Round(ViewModel.Produtos.Sum(p => p.ValorTotalFinal ?? p.ValorTotal), 2)
                : m.ValorTotalProdutos;
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
        public override string Cabecalho => "Total dos produtos e total da nota";
    }
}
