using System;

namespace DanfeSharp.Next.Elementos
{
    /// <summary>
    /// Linha de campos, posiciona e muda a largura desses elementos de forma proporcional.
    /// </summary>
    internal class LinhaCampos : FlexibleLine
    {
        public Estilo Estilo { get; private set; }

        public LinhaCampos(Estilo estilo, float width, float height = Constantes.CampoAltura) : base()
        {
            Estilo = estilo;
            SetSize(width, height);
        }

        public LinhaCampos(Estilo estilo) : base()
        {
            Estilo = estilo;
        }

        public virtual LinhaCampos ComCampo(String cabecalho, String conteudo, AlinhamentoHorizontal alinhamentoHorizontalConteudo = AlinhamentoHorizontal.Esquerda)
        {
            var campo = new Campo(cabecalho, conteudo, Estilo, alinhamentoHorizontalConteudo);
            Elementos.Add(campo);
            return this;
        }

        /// <summary>
        /// Campo que mantém o alinhamento informado também nos modelos da NT 2026.010.
        /// </summary>
        public LinhaCampos ComCampoAlinhamentoFixo(String cabecalho, String conteudo, AlinhamentoHorizontal alinhamentoHorizontalConteudo)
        {
            Elementos.Add(new Campo(cabecalho, conteudo, Estilo, alinhamentoHorizontalConteudo) { AlinhamentoFixo = true });
            return this;
        }

        /// <summary>
        /// Mantém em negrito o conteúdo do último campo adicionado também nos modelos da NT 2026.010 (campos marcados
        /// "Negrito" no MOC 7.0, Anexo II, item 3.8).
        /// </summary>
        public LinhaCampos EmNegrito()
        {
            if (Elementos.Count > 0 && Elementos[Elementos.Count - 1] is Campo campo) campo.NegritoFixo = true;
            return this;
        }

        public virtual LinhaCampos ComCampoNumerico(String cabecalho, double? conteudoNumerico, int casasDecimais = 2)
        {
            var campo = new CampoNumerico(cabecalho, conteudoNumerico, Estilo, casasDecimais);
            Elementos.Add(campo);
            return this;
        }
    }
}
