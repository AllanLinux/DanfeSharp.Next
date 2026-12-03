using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DanfeSharp.Next
{
    internal class TabelaColuna
    {
        public String[] Cabecalho { get; private set; }
        public float PorcentagemLargura { get; set; }
        public AlinhamentoHorizontal AlinhamentoHorizontal { get; private set; }

        /// <summary>
        /// Coluna criada sem largura definida, que recebe o espaço restante da tabela (a descrição do produto).
        /// </summary>
        public bool Flexivel { get; set; }

        /// <summary>
        /// Coluna de pares "rótulo / valor" ligados por pontos, desenhada com <see cref="CelulaRotuloValor"/>.
        /// </summary>
        public bool RotuloValor { get; set; }

        public TabelaColuna(String[] cabecalho, float porcentagemLargura, AlinhamentoHorizontal alinhamentoHorizontal = AlinhamentoHorizontal.Esquerda)
        {
            Cabecalho = cabecalho ?? throw new ArgumentNullException(nameof(cabecalho));
            PorcentagemLargura = porcentagemLargura;
            AlinhamentoHorizontal = alinhamentoHorizontal;
        }

        public override string ToString()
        {
            return String.Join(" ", Cabecalho);
        }
    }
}
