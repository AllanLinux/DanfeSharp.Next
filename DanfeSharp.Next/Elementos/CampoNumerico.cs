using System;
using DanfeSharp.Next.Graphics;

namespace DanfeSharp.Next.Elementos
{
    /// <summary>
    /// Campo para valores numéricos.
    /// </summary>
    internal class CampoNumerico : Campo
    {
        private double? ConteudoNumerico { get; set; }
        public int CasasDecimais { get; set; }

        public CampoNumerico(string cabecalho, double? conteudoNumerico, Estilo estilo, int casasDecimais = 2) : base(cabecalho, null, estilo, AlinhamentoHorizontal.Direita)
        {
            CasasDecimais = casasDecimais;
            ConteudoNumerico = conteudoNumerico;
            // Já formatado, para a altura necessária (AlturaNecessaria) ser calculada antes do desenho.
            base.Conteudo = conteudoNumerico.HasValue ? conteudoNumerico.Value.ToString($"N{casasDecimais}", Formatador.Cultura) : null;
        }

        protected override void DesenharConteudo(Gfx gfx)
        {
            base.Conteudo = ConteudoNumerico.HasValue ? ConteudoNumerico.Value.ToString($"N{CasasDecimais}", Formatador.Cultura) : null;
            base.DesenharConteudo(gfx);
        }
    }
}
