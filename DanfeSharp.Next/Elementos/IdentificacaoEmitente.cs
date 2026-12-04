using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using PdfSharp.Drawing;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace DanfeSharp.Next
{
    internal class IdentificacaoEmitente : ElementoBase, IAlturaNecessaria
    {
        public EmpresaViewModel Emitente { get; private set; }
        public bool PreferirNomeFantasia { get; private set; }
        public XImage Logo { get;  set; }

        /// <summary>
        /// Escreve "IDENTIFICAÇÃO DO EMITENTE" no topo do quadro quando não há logotipo. Os modelos da NT 2026.010 não têm o título.
        /// </summary>
        public bool ExibirTitulo { get; set; } = true;

        public IdentificacaoEmitente(Estilo estilo, DanfeViewModel viewModel) : this(estilo, viewModel.Emitente, viewModel.PreferirEmitenteNomeFantasia)
        {
            ExibirTitulo = !viewModel.UsarLeiauteReformaTributaria;
        }

        public IdentificacaoEmitente(Estilo estilo, EmpresaViewModel emitente, bool preferirNomeFantasia) : base(estilo)
        {
            Emitente = emitente;
            PreferirNomeFantasia = preferirNomeFantasia;
            Logo = null;
        }

        /// <summary>
        /// Quebra o texto em palavras para caber na largura. Uma palavra sozinha mais larga que a área é quebrada
        /// entre caracteres.
        /// </summary>
        internal static List<String> QuebrarLinha(String texto, Fonte fonte, float largura)
        {
            var resultado = new List<String>();
            var atual = "";

            foreach (var palavra in texto.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var tentativa = atual.Length == 0 ? palavra : atual + " " + palavra;
                if (fonte.MedirLarguraTexto(tentativa) <= largura) { atual = tentativa; continue; }

                if (atual.Length > 0) resultado.Add(atual);
                atual = palavra;

                // Palavra que sozinha não cabe: quebra entre caracteres.
                while (atual.Length > 1 && fonte.MedirLarguraTexto(atual) > largura)
                {
                    int n = 1;
                    while (n < atual.Length - 1 && fonte.MedirLarguraTexto(atual.Substring(0, n + 1)) <= largura) n++;
                    resultado.Add(atual.Substring(0, n));
                    atual = atual.Substring(n);
                }
            }

            resultado.Add(atual);
            return resultado;
        }

        /// <summary>
        /// Quebra as linhas na largura. Com <paramref name="reduzir"/>, se não couberem na altura, reduz todas as
        /// fontes na mesma proporção, de 5% em 5%, até caberem (no limite de 30% do tamanho original). No DANFE não se
        /// reduz: o quadro cresce (MOC 7.0 Anexo II, item 3.7.6).
        /// </summary>
        internal static List<Tuple<String, Fonte>> AjustarLinhas(IList<Tuple<String, Fonte>> linhas, float largura, float altura, bool reduzir = true)
        {
            for (float escala = 1F; ; escala -= 0.05F)
            {
                var quebradas = linhas.SelectMany(l =>
                {
                    var fonte = escala >= 1F ? l.Item2 : new Fonte(l.Item2.Familia, l.Item2.Tamanho * escala);
                    return QuebrarLinha(l.Item1, fonte, largura).Select(t => Tuple.Create(t, fonte));
                }).ToList();

                if (!reduzir || quebradas.Sum(l => l.Item2.AlturaLinha) <= altura || escala <= 0.3F)
                    return quebradas;
            }
        }

        private const float AlturaMaximaLogoHorizontal = 14F;

        // Folga entre as linhas: com 0,9 em, os acentos das maiúsculas encostam na linha de cima.
        private const float EspacamentoLinhas = 1.1F;

        private Fonte FonteTitulo => Estilo.CriarFonteRegular(6);

        private Tuple<String, Fonte>[] Linhas()
        {
            // MOC 7.0, Anexo II, item 3.7.6: razão social e/ou nome fantasia com 12 pt; o restante com 8 pt, tudo em negrito.
            Fonte f2 = Estilo.CriarFonteNegrito(12);
            Fonte f3 = Estilo.CriarFonteNegrito(8);

            string nome = Emitente.RazaoSocial;
            if (PreferirNomeFantasia && !String.IsNullOrWhiteSpace(Emitente.NomeFantasia)) nome = Emitente.NomeFantasia;

            return new[]
            {
                Tuple.Create(nome ?? "", f2),
                Tuple.Create(Emitente.EnderecoLinha1.Trim(), f3),
                Tuple.Create(Emitente.EnderecoLinha2.Trim(), f3),
                Tuple.Create(Emitente.EnderecoLinha3.Trim(), f3)
            };
        }

        /// <summary>
        /// Área do texto depois do título ou do logotipo.
        /// </summary>
        private RectangleF AreaTexto(RectangleF rp, out RectangleF rLogo)
        {
            rLogo = RectangleF.Empty;
            if (Logo == null)
            {
                if (ExibirTitulo) rp = rp.CutTop(FonteTitulo.AlturaLinha + 0.5F);
            }
            else if (Logo.PointWidth > Logo.PointHeight)
            {
                rLogo = new RectangleF(rp.X, rp.Y, rp.Width, AlturaMaximaLogoHorizontal);
                rp = rp.CutTop(AlturaMaximaLogoHorizontal);
            }
            else
            {
                float lw = (float)(rp.Height * Logo.PointWidth / Logo.PointHeight);
                rLogo = new RectangleF(rp.X, rp.Y, lw, rp.Height);
                rp = rp.CutLeft(lw);
            }
            return rp;
        }

        /// <summary>
        /// No DANFE (<see cref="Estilo.QuebrarConteudoCampos"/>), a altura para mostrar tudo nos tamanhos mínimos.
        /// </summary>
        public float AlturaNecessaria(float largura)
        {
            if (!Estilo.QuebrarConteudoCampos || largura <= 1.5F) return 0;
            // Altura de referência do quadro (a do código de barras e da chave), para o logotipo vertical.
            var caixa = new RectangleF(0, 0, largura, Blocos.BlocoIdentificacaoEmitente.AlturaLinha1).InflatedRetangle(0.75F);
            var rp = AreaTexto(caixa, out _);
            var quebradas = AjustarLinhas(Linhas(), rp.Width, rp.Height, false);
            float texto = quebradas.Sum(l => l.Item2.AlturaLinha * EspacamentoLinhas) - quebradas.Last().Item2.AlturaLinha * (EspacamentoLinhas - 1);
            float necessaria = texto + (caixa.Height - rp.Height) + 1.5F + 0.5F;
            return necessaria;
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            var rp = AreaTexto(BoundingBox.InflatedRetangle(0.75F), out var rLogo);

            if (Logo == null)
            {
                if (ExibirTitulo)
                    gfx.DrawString("IDENTIFICAÇÃO DO EMITENTE", BoundingBox.InflatedRetangle(0.75F), FonteTitulo, AlinhamentoHorizontal.Centro);
            }
            else gfx.ShowXObject(Logo, rLogo);

            // As linhas longas quebram em mais linhas para manter os tamanhos mínimos. No DANFE o quadro cresce
            // (AlturaNecessaria); nos outros documentos, se nem assim couberem, as fontes diminuem na mesma proporção.
            var quebradas = AjustarLinhas(Linhas(), rp.Width, rp.Height, !Estilo.QuebrarConteudoCampos);

            var ts = new TextStack(rp) { LineHeightScale = Estilo.QuebrarConteudoCampos ? EspacamentoLinhas : 1 };
            foreach (var l in quebradas) ts.AddLine(l.Item1, l.Item2);

            ts.AlinhamentoHorizontal = AlinhamentoHorizontal.Centro;
            ts.AlinhamentoVertical = AlinhamentoVertical.Centro;
            ts.Draw(gfx);
        }
    }
}
