using DanfeSharp.Next.Graphics;
using System;
using System.Collections.Generic;

namespace DanfeSharp.Next
{
    /// <summary>
    /// Campo multilinha.
    /// </summary>
    internal class CampoMultilinha : Campo
    {   
        TextBlock _tbConteudo;

        public CampoMultilinha(String cabecalho, String conteudo, Estilo estilo, AlinhamentoHorizontal alinhamentoHorizontalConteudo = AlinhamentoHorizontal.Esquerda)
              : base(cabecalho, conteudo, estilo, alinhamentoHorizontalConteudo)
        {
            _tbConteudo = new TextBlock(conteudo ?? String.Empty, estilo.FonteCampoConteudo);
            IsConteudoNegrito = false;
        }

        /// <summary>
        /// Já cresce com o conteúdo (<see cref="Height"/>) ou continua em outra folha.
        /// </summary>
        public override float AlturaNecessaria(float largura) => 0;

        protected override void DesenharConteudo(Gfx gfx)
        {
            if (!String.IsNullOrWhiteSpace(Conteudo))
            {
                _tbConteudo.SetPosition(RetanguloDesenhvael.X, RetanguloDesenhvael.Y + Estilo.FonteCampoCabecalho.AlturaLinha + Estilo.PaddingInferior);
                _tbConteudo.Draw(gfx);
            }
        }        

        public override float Height
        {
            get
            {
                return Math.Max(_tbConteudo.Height + Estilo.FonteCampoCabecalho.AlturaLinha + Estilo.PaddingSuperior + 2*Estilo.PaddingInferior , base.Height);
            }
            set
            {
                base.Height = value;
            }
        }

        /// <summary>
        /// Linhas do conteúdo que não couberam após <see cref="LimitarAltura"/>.
        /// </summary>
        public List<String> LinhasExcedentes => _tbConteudo.LinhasExcedentes;

        /// <summary>
        /// Limita o campo a uma altura máxima, em mm: o conteúdo que não couber fica em <see cref="LinhasExcedentes"/>.
        /// Mantém ao menos uma linha.
        /// </summary>
        public void LimitarAltura(float alturaMaxima)
        {
            _tbConteudo.MaximoLinhas = null;
            if (Height <= alturaMaxima) return;

            float semConteudo = Estilo.FonteCampoCabecalho.AlturaLinha + Estilo.PaddingSuperior + 2 * Estilo.PaddingInferior;
            int linhas = (int)Math.Floor((alturaMaxima - semConteudo) / _tbConteudo.Fonte.AlturaLinha);
            _tbConteudo.MaximoLinhas = Math.Max(1, linhas);
        }

        public override string Conteudo { get => base.Conteudo; set { base.Conteudo = value; } }
        public override float Width { get => base.Width; set { base.Width = value; _tbConteudo.Width = value - 2*Estilo.PaddingHorizontal;  } }

    }
}
