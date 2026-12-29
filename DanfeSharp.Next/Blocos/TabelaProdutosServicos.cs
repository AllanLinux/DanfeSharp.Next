using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    internal class TabelaProdutosServicos : ElementoBase
    {
        public CabecalhoBloco CabecalhoBloco { get; private set; }
        public Tabela Tabela { get; private set; }
        public DanfeViewModel ViewModel { get; private set; }

        public TabelaProdutosServicos(DanfeViewModel viewModel, Estilo estilo) : base(estilo)
        {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            CabecalhoBloco = new CabecalhoBloco(estilo, "DADOS DOS PRODUTOS / SERVIÇOS") { Emoldurado = viewModel.UsarLeiauteReformaTributaria };

            var ad = AlinhamentoHorizontal.Direita;
            var ac = AlinhamentoHorizontal.Centro;
            var ae = AlinhamentoHorizontal.Esquerda;

            Tabela = new Tabela(Estilo);
            String cabecalho4 = ViewModel.Emitente.CRT == "3" ? "CST" : "CSOSN";

            if (ViewModel.UsarLeiauteReformaTributaria)
            {
                ConfigurarLeiauteReformaTributaria();
                return;
            }

            // Colunas de desconto e ICMS ST: só quando a nota as utiliza (MOC 7.0, Anexo II, item 3.1.7).
            bool exibirDesconto = ViewModel.Produtos.Any(p => p.ValorDesconto > 0);
            bool exibirIcmsSt = ViewModel.Produtos.Any(p => p.BaseIcmsSt > 0 || p.ValorIcmsSt > 0);

            if (exibirDesconto || exibirIcmsSt)
            {
                ConfigurarColunasComDescontoOuIcmsSt(cabecalho4, exibirDesconto, exibirIcmsSt);
            }
            else if (ViewModel.IsRetrato)
            {
                Tabela
                .ComColuna(8.5f, ac, "CÓDIGO", "PRODUTO")
                .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
                .ComColuna(5.6F, ac, "NCM/SH")
                .ComColuna(3.9F, ac, cabecalho4)
                .ComColuna(3.5F, ac, "CFOP")
                .ComColuna(3.25F, ac, "UN")
                .ComColuna(6F, ad, "QUANTI.")
                .ComColuna(6F, ad, "VALOR", "UNIT.")
                .ComColuna(6F, ad, "VALOR", "TOTAL")
                .ComColuna(6F, ad, "B CÁLC", "ICMS")
                .ComColuna(5, ad, "VALOR", "ICMS")
                .ComColuna(5, ad, "VALOR", "IPI")
                .ComColuna(3.5F, ad, "ALIQ.", "ICMS")
                .ComColuna(3.5F, ad, "ALIQ.", "IPI");
            }
            else
            {
                Tabela
                .ComColuna(8.1f, ac, "CÓDIGO PRODUTO")
                .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
                .ComColuna(5.5F, ac, "NCM/SH")
                .ComColuna(3.1F, ac, cabecalho4)
                .ComColuna(3.1F, ac, "CFOP")
                .ComColuna(3F, ac, "UN")
                .ComColuna(5.25F, ad, "QUANTI.")
                .ComColuna(5.6F, ad, "VALOR UNIT.")
                .ComColuna(5.6F, ad, "VALOR TOTAL")
                .ComColuna(5.6F, ad, "B CÁLC ICMS")
                .ComColuna(5.6F, ad, "VALOR ICMS")
                .ComColuna(5.6F, ad, "VALOR IPI")
                .ComColuna(3F, ad, "ALIQ.", "ICMS")
                .ComColuna(3F, ad, "ALIQ.", "IPI");
            }

            Tabela.AjustarLarguraColunas();

            foreach (var p in ViewModel.Produtos)
            {
                var linha = new List<String>
                {
                    p.Codigo,
                    p.DescricaoCompleta,
                    p.Ncm,
                    p.OCst,
                    p.Cfop.Formatar("N0"),
                    p.Unidade,
                    p.Quantidade.Formatar(),
                    p.ValorUnitario.Formatar()
                };

                if (exibirDesconto) linha.Add(p.ValorDesconto.Formatar());

                linha.Add(p.ValorTotal.Formatar());
                linha.Add(p.BaseIcms.Formatar());

                if (exibirIcmsSt) linha.Add(p.BaseIcmsSt.Formatar());

                linha.Add(p.ValorIcms.Formatar());

                if (exibirIcmsSt) linha.Add(p.ValorIcmsSt.Formatar());

                linha.Add(p.ValorIpi.Formatar());
                linha.Add(p.AliquotaIcms.Formatar());
                linha.Add(p.AliquotaIpi.Formatar());

                Tabela.AdicionarLinha(linha);
            }
        }

        /// <summary>
        /// Colunas do quadro com Desconto e ICMS ST, na ordem do MOC 7.0, Anexo II, itens 3.8.1 e 3.8.2.
        /// </summary>
        private void ConfigurarColunasComDescontoOuIcmsSt(String cabecalhoCst, bool exibirDesconto, bool exibirIcmsSt)
        {
            var ad = AlinhamentoHorizontal.Direita;
            var ac = AlinhamentoHorizontal.Centro;
            var ae = AlinhamentoHorizontal.Esquerda;

            float valor = ViewModel.IsRetrato ? 5.2F : 4.8F;
            float imposto = 4.8F;
            float aliquota = ViewModel.IsRetrato ? 3.5F : 3F;

            Tabela
            .ComColuna(6.5F, ac, "CÓDIGO", "PRODUTO")
            .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
            .ComColuna(5.6F, ac, "NCM/SH")
            .ComColuna(3.9F, ac, cabecalhoCst)
            .ComColuna(3.5F, ac, "CFOP")
            .ComColuna(3.25F, ac, "UN")
            .ComColuna(valor, ad, "QUANTI.")
            .ComColuna(valor, ad, "VALOR", "UNIT.");

            if (exibirDesconto) Tabela.ComColuna(valor, ad, "DESCONTO");

            Tabela
            .ComColuna(valor, ad, "VALOR", "TOTAL")
            .ComColuna(valor, ad, "B CÁLC", "ICMS");

            if (exibirIcmsSt) Tabela.ComColuna(valor, ad, "B CÁLC", "ICMS ST");

            Tabela.ComColuna(imposto, ad, "VALOR", "ICMS");

            if (exibirIcmsSt) Tabela.ComColuna(imposto, ad, "VALOR", "ICMS ST");

            Tabela
            .ComColuna(imposto, ad, "VALOR", "IPI")
            .ComColuna(aliquota, ad, "ALIQ.", "ICMS")
            .ComColuna(aliquota, ad, "ALIQ.", "IPI");
        }

        /// <summary>
        /// Leiaute do quadro "Dados dos Produtos/Serviços" da NT 2026.010 item 4.3, com as bases, alíquotas
        /// e valores agrupados por tributo. Tributos ausentes no XML não são impressos (item 4.4).
        /// </summary>
        private void ConfigurarLeiauteReformaTributaria()
        {
            var ad = AlinhamentoHorizontal.Direita;
            var ae = AlinhamentoHorizontal.Esquerda;
            String rotuloCst = ViewModel.Emitente.CRT == "3" ? "CST" : "CSOSN";

            // Os modelos de referência da NT 2026.010 não têm a coluna do código do produto: ele vai junto do NCM e
            // do cClassTrib, na última linha da descrição, o que deixa mais largura para a descrição.
            Tabela.CabecalhoDestacado = true;
            // Larguras e cabeçalhos medidos no modelo vertical da NT 2026.010; a descrição fica com o restante (~21%).
            Tabela
            .ComColuna(0, ae, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
            // Rótulo à esquerda e valor à direita, ligados por pontos, como no "CST.....000" dos modelos.
            .ComColunaRotuloValor(6.1F, "CST /", "CFOP")
            .ComColuna(7.6F, ad, "QTD / UN")
            .ComColuna(8.7F, ad, "VLR UNIT")
            .ComColuna(8.8F, ad, "VLR TOTAL")
            .ComColunaRotuloValor(13.8F, "BASES DE CÁLCULO")
            .ComColunaRotuloValor(13.8F, "ALÍQUOTAS")
            .ComColunaRotuloValor(19.9F, "VALOR DOS TRIBUTOS");

            Tabela.AjustarLarguraColunas();

            foreach (var p in ViewModel.Produtos)
            {
                var classificacao = new StringBuilder();
                if (!String.IsNullOrWhiteSpace(p.Codigo)) classificacao.Append("Cód. ").Append(p.Codigo.Trim()).Append(' ');
                if (!String.IsNullOrWhiteSpace(p.Ncm)) classificacao.Append("NCM ").Append(p.Ncm);
                if (!String.IsNullOrWhiteSpace(p.ClassificacaoTributaria)) classificacao.Append(" cClassTrib ").Append(p.ClassificacaoTributaria);

                // Como nos modelos da NT 2026.010: as informações adicionais do item em cinza e a linha do código, NCM e
                // cClassTrib em cinza, alinhada à direita, no pé da descrição.
                var cinza = TextBlock.MarcadorCinza.ToString();
                var descricao = p.Descricao;
                if (!String.IsNullOrWhiteSpace(p.InformacoesAdicionais))
                    descricao += "\n" + String.Join("\n", p.InformacoesAdicionais.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).Select(l => cinza + l));
                if (classificacao.Length > 0) descricao += "\n" + cinza + TextBlock.MarcadorAlinharDireita + classificacao.ToString().Trim();

                bool icms = p.PossuiIcms;

                // Imposto Seletivo por unidade (ad rem), distinto do percentual quando os dois coexistem (item 4.5).
                bool isAdRem = p.AliquotaEspecificaIs > 0;
                bool isPercentual = !isAdRem || p.AliquotaIs > 0;
                String rotuloIsAdRem = String.IsNullOrWhiteSpace(p.UnidadeTributavelIs) ? "IS AD REM" : $"IS ({p.UnidadeTributavelIs.Trim()})";

                var mono = p.TributosMonofasicos ?? new List<TributoMonofasicoViewModel>();

                var linha = new List<String>
                {
                    descricao,
                    // Origem e CST juntos, como no "CST.....000" dos modelos da NT 2026.010. Sem o grupo do ICMS no
                    // XML não há CST/CSOSN, e a linha não é impressa (item 4.4).
                    LinhasTributos(
                        new[] { String.IsNullOrWhiteSpace(p.OCst) ? null : $"{rotuloCst}{CelulaRotuloValor.SeparadorRotulo}{p.OCst.Replace(" ", "")}" },
                        new[] { $"CFOP{CelulaRotuloValor.SeparadorRotulo}{p.Cfop}" }),
                    $"{p.Quantidade.Formatar()}\n{cinza}{p.Unidade}",
                    // Preço comercial, já com IBS, CBS e IS (itens 4.8 e 4.9), quando informado.
                    (p.ValorUnitarioFinal ?? p.ValorUnitario).Formatar(),
                    (p.ValorTotalFinal ?? p.ValorTotal).Formatar(),
                    Juntar(LinhasTributos(
                        new[] { Tributo("ICMS", icms ? p.BaseIcms : (double?)null) },
                        new[] { Tributo("IBS / CBS", p.BaseIbsCbs) },
                        new[] { Tributo("IS", isPercentual ? p.BaseIs : null) },
                        new[] { Tributo("IPI", p.BaseIpi) }),
                        BasesMonofasicas(mono).Concat(new[] { isAdRem ? Quantidade(rotuloIsAdRem, p.QuantidadeTributavelIs) : null })),
                    Juntar(GradeTributos(
                        Tributo("ICMS", icms ? p.AliquotaIcms : (double?)null, "%"), Tributo("CBS", p.AliquotaCbs, "%"),
                        Tributo("IBS UF", p.AliquotaIbsUf, "%"), Tributo("IPI", p.AliquotaIpi, "%"),
                        Tributo("IBS MUN", p.AliquotaIbsMunicipio, "%"), Tributo("IS", isPercentual ? p.AliquotaIs : null, "%")),
                        mono.Select(t => t.AdRem ? TributoPorUnidade(t.Nome, t.Aliquota) : Tributo(t.Nome, t.Aliquota, "%"))
                            .Concat(new[] { isAdRem ? TributoPorUnidade(rotuloIsAdRem, p.AliquotaEspecificaIs) : null })),
                    Juntar(GradeTributos(
                        Tributo("ICMS", icms ? p.ValorIcms : (double?)null), Tributo("CBS", p.ValorCbs),
                        Tributo("IBS UF", p.ValorIbsUf), Tributo("IPI", p.ValorIpi),
                        Tributo("IBS MUN", p.ValorIbsMunicipio), Tributo("IS", p.ValorIs)),
                        mono.Select(t => Tributo(t.Nome, t.Valor)))
                };

                Tabela.AdicionarLinha(linha);
            }
        }

        private static String Tributo(String nome, double? valor, String sufixo = null)
        {
            return valor.HasValue ? $"{nome}{CelulaRotuloValor.SeparadorRotulo}{valor.Formatar()}{sufixo}" : null;
        }

        /// <summary>
        /// Alíquota ad rem, em reais por unidade de medida: nunca com o símbolo de percentual (itens 4.4 e 4.5).
        /// </summary>
        private static String TributoPorUnidade(String nome, double? valor)
        {
            return valor.HasValue ? $"{nome}{CelulaRotuloValor.SeparadorRotulo}R$ {valor.Formatar()}" : null;
        }

        private static String Quantidade(String nome, double? valor)
        {
            return valor.HasValue ? $"{nome}{CelulaRotuloValor.SeparadorRotulo}{valor.Formatar(Formatador.FormatoNumero)}" : null;
        }

        /// <summary>
        /// Bases da tributação monofásica: quantidade no ad rem e valor no ad valorem (item 4.4). O IBS e a CBS com a mesma
        /// base ficam numa linha só, como no "IBS / CBS" dos modelos.
        /// </summary>
        private static IEnumerable<String> BasesMonofasicas(IEnumerable<TributoMonofasicoViewModel> tributos)
        {
            return tributos.Where(t => t.BaseCalculo.HasValue)
                .GroupBy(t => new { t.Parcela, t.AdRem, t.BaseCalculo })
                .Select(g =>
                {
                    String nome = String.Join(" / ", g.Select(t => t.Tributo.Split(' ')[0]).Distinct()) + " " + g.Key.Parcela;
                    return g.Key.AdRem ? Quantidade(nome, g.Key.BaseCalculo) : Tributo(nome, g.Key.BaseCalculo);
                });
        }

        private static String Juntar(String linhas, IEnumerable<String> outras)
        {
            return String.Join("\n", new[] { linhas }.Concat(outras).Where(l => !String.IsNullOrEmpty(l)));
        }

        /// <summary>
        /// Grade de alíquotas ou valores dos modelos da NT 2026.010: ICMS | CBS, IBS UF | IPI e IBS MUN | IS.
        /// Quando faltam tributos, a grade deixa pares soltos, deslocados entre as colunas (sem ICMS, IPI e IS, o CBS
        /// ficaria sozinho à direita e os IBS à esquerda). Se um tributo por linha não ocupar mais linhas que a grade,
        /// eles ficam um abaixo do outro, alinhados como na coluna das bases de cálculo.
        /// </summary>
        private static String GradeTributos(String icms, String cbs, String ibsUf, String ipi, String ibsMun, String @is)
        {
            var grade = new[] { new[] { icms, cbs }, new[] { ibsUf, ipi }, new[] { ibsMun, @is } };
            var presentes = grade.SelectMany(g => g).Where(t => t != null).ToArray();

            if (presentes.Length <= grade.Count(g => g.Any(t => t != null)))
                return LinhasTributos(presentes.Select(t => new[] { t }).ToArray());

            return LinhasTributos(grade);
        }

        /// <summary>
        /// Monta uma linha por grupo de tributos, separados por " / ". Grupos sem nenhum tributo são omitidos; num grupo
        /// com um tributo ausente, a posição dele fica vazia, para os valores continuarem alinhados em colunas.
        /// </summary>
        private static String LinhasTributos(params String[][] grupos)
        {
            return String.Join("\n", grupos
                .Where(g => g.Any(t => t != null))
                .Select(g => String.Join(CelulaRotuloValor.SeparadorPares, g.Select(t => t ?? String.Empty))));
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            Tabela.SetPosition(RetanguloTabela.Location);
            Tabela.SetSize(RetanguloTabela.Size);
            Tabela.Draw(gfx);

            CabecalhoBloco.SetPosition(X, Y);
            CabecalhoBloco.Width = Width;
            CabecalhoBloco.Draw(gfx);    
        }


        public RectangleF RetanguloTabela => BoundingBox.CutTop(CabecalhoBloco.Height);
        public Boolean CompletamenteDesenhada => Tabela.LinhaAtual == ViewModel.Produtos.Count;
        public override bool PossuiContono => false;
    }
}
