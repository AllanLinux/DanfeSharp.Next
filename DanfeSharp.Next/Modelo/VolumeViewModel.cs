using System;

namespace DanfeSharp.Next.Modelo
{
    /// <summary>
    /// Grupo de volumes transportados (tag vol, X26). A NF-e pode ter vários grupos.
    /// </summary>
    public class VolumeViewModel
    {
        /// <summary>
        /// <para>Quantidade de volumes transportados.</para>
        /// <para>Tag qVol</para>
        /// </summary>
        public Double? QuantidadeVolumes { get; set; }

        /// <summary>
        /// <para>Espécie dos volumes transportados.</para>
        /// <para>Tag esp</para>
        /// </summary>
        public String Especie { get; set; }

        /// <summary>
        /// <para>Marca dos volumes transportados.</para>
        /// <para>Tag marca</para>
        /// </summary>
        public String Marca { get; set; }

        /// <summary>
        /// <para>Numeração dos volumes transportados.</para>
        /// <para>Tag nVol</para>
        /// </summary>
        public String Numeracao { get; set; }

        /// <summary>
        /// <para>Peso Líquido (em kg).</para>
        /// <para>Tag pesoL</para>
        /// </summary>
        public Double? PesoLiquido { get; set; }

        /// <summary>
        /// <para>Peso Bruto (em kg).</para>
        /// <para>Tag pesoB</para>
        /// </summary>
        public Double? PesoBruto { get; set; }

        /// <summary>
        /// Verdadeiro quando o grupo tem algum dado a apresentar.
        /// </summary>
        public bool PossuiDados =>
            QuantidadeVolumes > 0 || PesoBruto > 0 || PesoLiquido > 0
            || !String.IsNullOrWhiteSpace(Especie) || !String.IsNullOrWhiteSpace(Marca) || !String.IsNullOrWhiteSpace(Numeracao);
    }
}
