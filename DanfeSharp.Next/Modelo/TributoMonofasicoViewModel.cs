using System;

namespace DanfeSharp.Next.Modelo
{
    /// <summary>
    /// Parcela do IBS ou da CBS monofásicos de um item (grupo gIBSCBSMono - UB84).
    /// </summary>
    public class TributoMonofasicoViewModel
    {
        /// <summary>
        /// Tributo: IBS, IBS UF, IBS MUN ou CBS.
        /// </summary>
        public String Tributo { get; set; }

        /// <summary>
        /// Parcela: MONO (padrão), MONO RETEN (sujeita à retenção), MONO RET ANT (retida anteriormente) ou DIF BIO
        /// (mistura de biocombustível diferente da obrigatória).
        /// </summary>
        public String Parcela { get; set; }

        /// <summary>
        /// Verdadeiro na modalidade ad rem: a base é uma quantidade e a alíquota é um valor por unidade de medida.
        /// Falso na ad valorem: a base é monetária e a alíquota é percentual.
        /// </summary>
        public bool AdRem { get; set; }

        public double? BaseCalculo { get; set; }
        public double? Aliquota { get; set; }
        public double? Valor { get; set; }

        /// <summary>
        /// Rótulo impresso no DANFE.
        /// </summary>
        public String Nome => $"{Tributo} {Parcela}";
    }
}
