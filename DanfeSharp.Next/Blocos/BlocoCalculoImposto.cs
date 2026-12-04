using System;
using System.Collections.Generic;
using System.Linq;
using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    class BlocoCalculoImposto : BlocoBase
    {
        /// <summary>
        /// Máximo de campos por linha no retrato. Com rótulos de 6 pt (mínimo do MOC 7.0 Anexo II, item 3.7.3), o mais
        /// largo ("BASE DE CÁLC. ICMS S.T.") tem cerca de 25 mm e cabe em 1/7 da largura útil do A4.
        /// </summary>
        public const int MaximoCamposPorLinhaRetrato = 7;

        public BlocoCalculoImposto(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            var m = ViewModel.CalculoImposto;

            var linha1 = new List<Tuple<String, double?>>
            {
                Tuple.Create("BASE DE CÁLC. DO ICMS", (double?)m.BaseCalculoIcms),
                Tuple.Create("VALOR DO ICMS", (double?)m.ValorIcms),
                Tuple.Create("BASE DE CÁLC. ICMS S.T.", (double?)m.BaseCalculoIcmsSt),
                Tuple.Create("VALOR DO ICMS SUBST.", (double?)m.ValorIcmsSt),
                Tuple.Create("V. IMP. IMPORTAÇÃO", (double?)m.ValorII)
            };

            if (ViewModel.ExibirIcmsInterestadual)
            {
                linha1.Add(Tuple.Create("V. ICMS UF REMET.", (double?)m.vICMSUFRemet));
                linha1.Add(Tuple.Create("VALOR DO FCP", (double?)m.vFCPUFDest));
            }

            if (ViewModel.ExibirPisConfins)
                linha1.Add(Tuple.Create("VALOR DO PIS", (double?)m.ValorPis));

            linha1.Add(Tuple.Create("V. TOTAL PRODUTOS", (double?)m.ValorTotalProdutos));

            var linha2 = new List<Tuple<String, double?>>
            {
                Tuple.Create("Valor do Frete", (double?)m.ValorFrete),
                Tuple.Create("Valor do Seguro", (double?)m.ValorSeguro),
                Tuple.Create("Desconto", (double?)m.Desconto),
                Tuple.Create("Outras Despesas", (double?)m.OutrasDespesas),
                Tuple.Create("Valor Ipi", (double?)m.ValorIpi)
            };

            if (ViewModel.ExibirIcmsInterestadual)
            {
                linha2.Add(Tuple.Create("V. ICMS UF DEST.", (double?)m.vICMSUFDest));
                linha2.Add(Tuple.Create("V. TOT. TRIB.", (double?)m.ValorAproximadoTributos));
            }

            if (ViewModel.ExibirPisConfins)
                linha2.Add(Tuple.Create("VALOR DO COFINS", (double?)m.ValorCofins));

            linha2.Add(Tuple.Create("Valor Total da Nota", (double?)m.ValorTotalNota));

            int maximo = ViewModel.IsPaisagem ? int.MaxValue : MaximoCamposPorLinhaRetrato;
            AdicionarLinhas(linha1, maximo);
            AdicionarLinhas(linha2, maximo);
        }

        /// <summary>
        /// Distribui os campos em linhas de larguras iguais, dividindo em partes equilibradas quando passam do máximo.
        /// </summary>
        private void AdicionarLinhas(List<Tuple<String, double?>> campos, int maximo)
        {
            int nLinhas = campos.Count <= maximo ? 1 : (campos.Count + maximo - 1) / maximo;
            int porLinha = (campos.Count + nLinhas - 1) / nLinhas;

            for (int i = 0; i < campos.Count; i += porLinha)
            {
                var linha = AdicionarLinhaCampos();
                foreach (var c in campos.Skip(i).Take(porLinha))
                    linha.ComCampoNumerico(c.Item1, c.Item2);
                linha.ComLargurasIguais();
            }
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
        public override string Cabecalho => "Cálculo do Imposto";
    }
}
