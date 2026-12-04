using DanfeSharp.Next.Graphics;
using System;

namespace DanfeSharp.Next
{
    /// <summary>
    /// Coleção de fontes e medidas a serem compartilhadas entre os elementos básicos.
    /// </summary>
    internal class Estilo 
    {
        public float PaddingSuperior { get; set; }
        public float PaddingInferior { get; set; }
        public float PaddingHorizontal { get; set; }
        public float FonteTamanhoMinimo { get; set; }

        public FamiliaFonte FonteInternaRegular { get; set; }
        public FamiliaFonte FonteInternaNegrito { get; set; }
        public FamiliaFonte FonteInternaItalico { get; set; }

        public Fonte FonteCampoCabecalho { get; private set; }
        public Fonte FonteCampoConteudo { get; private set; }
        public Fonte FonteCampoConteudoNegrito { get; private set; }
        public Fonte FonteBlocoCabecalho { get; private set; }
        public Fonte FonteNumeroFolhas { get; private set; }

        /// <summary>
        /// Campos como nos modelos de referência da NT 2026.010: rótulo em cinza e conteúdo sem negrito, alinhado à
        /// esquerda (exceto nos campos com <see cref="Campo.AlinhamentoFixo"/> ou <see cref="Campo.NegritoFixo"/>).
        /// Número, série, folha e tipo de operação continuam em negrito: o modelo da NT os mostra sem negrito, mas o
        /// MOC 7.0, Anexo II, item 3.7.4, exige negrito, e a NT não altera os padrões de fonte do MOC.
        /// </summary>
        public bool CamposModeloNt2026010 { get; set; }

        /// <summary>
        /// Tom de cinza (0 a 1) dos rótulos dos campos quando <see cref="CamposModeloNt2026010"/>: #797979, como nos
        /// modelos.
        /// </summary>
        public const double CinzaRotuloCampo = 0x79 / 255.0;

        /// <summary>
        /// O conteúdo de campo que não cabe numa linha é quebrado em mais linhas, mantendo o tamanho da fonte, em vez
        /// de ser reduzido ou cortado (DANFE: MOC 7.0 Anexo II, itens 3.1 e 3.7.9).
        /// </summary>
        public bool QuebrarConteudoCampos { get; set; }

        public Estilo(FamiliaFonte fontRegular, FamiliaFonte fontBold, FamiliaFonte fontItalic, float tamanhoFonteCampoCabecalho = 6, float tamanhoFonteConteudo = 10)
        {
            PaddingHorizontal = 0.75F;
            PaddingSuperior = 0.65F;
            PaddingInferior = 0.3F;

            FonteInternaRegular = fontRegular;
            FonteInternaNegrito = fontBold;
            FonteInternaItalico = fontItalic;

            FonteCampoCabecalho = CriarFonteRegular(tamanhoFonteCampoCabecalho);
            FonteCampoConteudo = CriarFonteRegular(tamanhoFonteConteudo);
            FonteCampoConteudoNegrito = CriarFonteNegrito(tamanhoFonteConteudo);
            FonteBlocoCabecalho = CriarFonteRegular(7);
            FonteNumeroFolhas = CriarFonteNegrito(10F);
            FonteTamanhoMinimo = 5.75F;
        }

        public Fonte CriarFonteRegular(float emSize) => new Fonte(FonteInternaRegular, emSize);
        public Fonte CriarFonteNegrito(float emSize) => new Fonte(FonteInternaNegrito, emSize);
        public Fonte CriarFonteItalico(float emSize) => new Fonte(FonteInternaItalico, emSize);

    }
}
