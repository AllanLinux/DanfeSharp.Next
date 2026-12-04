using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DanfeSharp.Next
{
    internal class Duplicata : ElementoBase, IAlturaNecessaria
    {
        public Fonte FonteA { get; private set; }
        public Fonte FonteB { get; private set; }
        public DuplicataViewModel ViewModel { get; private set; }

        private static readonly String[] Chaves = { "Número", "Vencimento:", "Valor:" };

        public Duplicata(Estilo estilo, DuplicataViewModel viewModel) : base(estilo)
        {
            ViewModel = viewModel;
            FonteA = estilo.CriarFonteRegular(7.5F);
            FonteB = estilo.CriarFonteNegrito(7.5F);
            Height = AlturaBase;
        }

        private float AlturaBase => 3 * FonteB.AlturaLinha + Estilo.PaddingSuperior + Estilo.PaddingInferior;

        private String[] Valores => new[] { ViewModel.Numero, ViewModel.Vecimento.Formatar(), ViewModel.Valor.FormatarMoeda() };

        /// <summary>
        /// Linhas de cada campo: o valor ao lado do rótulo quando cabe; senão, nas linhas de baixo, quebrado na largura,
        /// sem reduzir a fonte nem cortar (nDup tem até 60 caracteres; MOC 7.0 Anexo II, itens 3.1 e 3.3.2).
        /// </summary>
        private List<Tuple<String, String>> Linhas(float larguraUtil)
        {
            var r = new List<Tuple<String, String>>();
            var valores = Valores;
            for (int i = 0; i < Chaves.Length; i++)
            {
                var texto = valores[i] ?? String.Empty;
                float disponivel = larguraUtil - FonteA.MedirLarguraTexto(Chaves[i] + " ");
                if (larguraUtil <= 0 || FonteB.MedirLarguraTexto(texto) <= disponivel)
                {
                    r.Add(Tuple.Create(Chaves[i], texto));
                    continue;
                }

                r.Add(Tuple.Create(Chaves[i], (String)null));
                foreach (var l in IdentificacaoEmitente.QuebrarLinha(texto, FonteB, larguraUtil)) r.Add(Tuple.Create((String)null, l));
            }
            return r;
        }

        public float AlturaNecessaria(float largura) =>
            Linhas(largura - 2 * Estilo.PaddingHorizontal).Count * FonteB.AlturaLinha + Estilo.PaddingSuperior + Estilo.PaddingInferior;

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            var r = BoundingBox.InflatedRetangle(Estilo.PaddingSuperior, Estilo.PaddingInferior, Estilo.PaddingHorizontal);

            foreach (var l in Linhas(r.Width))
            {
                if (l.Item1 != null) gfx.DrawString(l.Item1, r, FonteA, AlinhamentoHorizontal.Esquerda);
                if (!String.IsNullOrEmpty(l.Item2)) gfx.DrawString(l.Item2, r, FonteB, AlinhamentoHorizontal.Direita);
                r = r.CutTop(FonteB.AlturaLinha);
            }
        }
    }
}
