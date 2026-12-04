using DanfeSharp.Next.Modelo;
using System.Linq;

namespace DanfeSharp.Next.Blocos
{
    internal class BlocoDuplicataFatura : BlocoBase
    {
        // Modelos da NT 2026.010: três duplicatas por linha, cada uma com os campos Fatura/Duplicata, Vencimento e Valor.
        public const int DuplicatasPorLinhaNt = 3;

        public BlocoDuplicataFatura(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {
            if (ViewModel.UsarLeiauteReformaTributaria)
            {
                MontarLeiauteNt();
                return;
            }

            var de = viewModel.Duplicatas.Select(x => new Duplicata(estilo, x)).ToList();
            var eh = de.First().Height;

           int numeroElementosLinha = ViewModel.IsPaisagem ? 7 : 6;

            int i = 0;

            while (i < de.Count)
            {
                FlexibleLine fl = new FlexibleLine(Width, eh);

                int i2;
                for (i2 = 0; i2 < numeroElementosLinha && i < de.Count; i2++, i++)
                {
                    fl.ComElemento(de[i]);
                }

                for(; i2 < numeroElementosLinha; i2++)
                    fl.ComElemento(new ElementoVazio());


                fl.ComLargurasIguais();
                MainVerticalStack.Add(fl);
            }

        }

        /// <summary>
        /// Duplicatas em campos lado a lado, como no quadro "Fatura / Duplicatas" dos modelos da NT 2026.010.
        /// </summary>
        private void MontarLeiauteNt()
        {
            const float larguraCampo = 100F / (DuplicatasPorLinhaNt * 3);
            var duplicatas = ViewModel.Duplicatas;

            // NT 2026.010, item 4.4: o quadro é formado pelas tags cobr, dup, nDup, dVenc e vDup, na ordem do modelo
            // (Fatura/Duplicata, Vencimento, Valor). O grupo fat não faz parte do quadro.
            // Os três campos têm a mesma largura (no modelo a fatura é mais larga) para o valor caber com 10 pt, o
            // mínimo do MOC 7.0, Anexo II, item 3.7.9.

            for (int i = 0; i < duplicatas.Count; i += DuplicatasPorLinhaNt)
            {
                var grupo = duplicatas.Skip(i).Take(DuplicatasPorLinhaNt).ToList();
                var linha = AdicionarLinhaCampos();

                foreach (var d in grupo)
                {
                    linha
                    .ComCampo("Fatura/Duplicata", d.Numero)
                    .ComCampo("Vencimento", d.Vecimento.Formatar(), AlinhamentoHorizontal.Centro)
                    .ComCampoNumerico("Valor", d.Valor);
                }

                // Na última linha, as duplicatas ocupam só as suas posições; o restante fica livre.
                linha.ComLarguras(Enumerable.Repeat(larguraCampo, grupo.Count * 3).ToArray());
            }
        }

        public override string Cabecalho => ViewModel.UsarLeiauteReformaTributaria ? "Fatura / Duplicatas" : "Fatura / Duplicata";
        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
    }
}
