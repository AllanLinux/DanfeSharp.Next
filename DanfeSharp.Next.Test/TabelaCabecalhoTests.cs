using System;
using System.Linq;
using DanfeSharp.Next.Graphics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// MOC 7.0 Anexo II, item 3.7.2: o descritivo das colunas do quadro "Dados dos Produtos/Serviços" tem no mínimo
    /// 5 pt. Achado pelo teste aleatório: no leiaute anterior com todos os tributos, a coluna da descrição ficava
    /// estreita e "DESCRIÇÃO DO PRODUTO /" era reduzido a cerca de 4 pt para caber em duas linhas.
    /// </summary>
    [TestClass]
    public class TabelaCabecalhoTests
    {
        private static Tabela Montar(float largura)
        {
            var estilo = new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico());
            var t = new Tabela(estilo)
                .ComColuna(6, AlinhamentoHorizontal.Centro, "CÓDIGO", "PRODUTO")
                .ComColuna(0, AlinhamentoHorizontal.Esquerda, "DESCRIÇÃO DO PRODUTO / SERVIÇO")
                .ComColuna(5, AlinhamentoHorizontal.Centro, "NCM/SH")
                .ComColuna(3, AlinhamentoHorizontal.Centro, "CST")
                .ComColuna(3, AlinhamentoHorizontal.Centro, "CFOP")
                .ComColuna(3, AlinhamentoHorizontal.Centro, "UN")
                .ComColuna(6, AlinhamentoHorizontal.Direita, "QUANT.")
                .ComColuna(6, AlinhamentoHorizontal.Direita, "VALOR", "UNIT.")
                .ComColuna(6, AlinhamentoHorizontal.Direita, "VALOR", "TOTAL")
                .ComColuna(6, AlinhamentoHorizontal.Direita, "B.CÁLC", "ICMS")
                .ComColuna(6, AlinhamentoHorizontal.Direita, "VALOR", "ICMS")
                .ComColuna(6, AlinhamentoHorizontal.Direita, "VALOR", "IPI")
                .ComColuna(4, AlinhamentoHorizontal.Direita, "ALÍQ.", "ICMS")
                .ComColuna(4, AlinhamentoHorizontal.Direita, "ALÍQ.", "IPI");
            t.AjustarLarguraColunas();

            // Valores largos alargam as colunas da direita, tirando espaço da descrição.
            t.AdicionarLinha(new[] { "1", "PRODUTO", "00000000", "000", "5102", "UN", "1.234.567,8901", "1.234.567,8901", "123.456.789,01",
                "123.456.789,01", "12.345.678,90", "12.345.678,90", "18,00", "15,00" }.ToList());
            t.Width = largura;
            return t;
        }

        [DataTestMethod]
        [DataRow(560F)]
        [DataRow(400F)]
        [DataRow(300F)]
        public void Cabecalho_ColunaEstreita_NaoFicaAbaixoDe5pt(float largura)
        {
            var t = Montar(largura);
            t.AjustarLargurasAoConteudo();
            var cabecalhos = t.MontarCabecalhos(out int linhas);

            for (int i = 0; i < t.Colunas.Count; i++)
            {
                var c = cabecalhos[i];
                float w = largura * t.Colunas[i].PorcentagemLargura / 100F - 2F;
                Assert.IsTrue(c.Fonte.Tamanho >= Tabela.TamanhoMinimoFonteCabecalho, $"Coluna {i}: {c.Fonte.Tamanho} pt.");
                foreach (var l in c.Linhas)
                    Assert.IsTrue(c.Fonte.MedirLarguraTexto(l) <= w + 0.01F, $"Coluna {i}: \"{l}\" não cabe em {w:0.00}.");
                Assert.IsTrue(c.Linhas.Length <= linhas);
            }

            Assert.AreEqual(t.Colunas[1].Cabecalho[0], String.Join(" ", cabecalhos[1].Linhas), "Nada do cabeçalho se perde.");
        }
    }
}
