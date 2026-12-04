using System;
using System.IO;
using System.Linq;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// O quadro Fatura/Duplicatas fica só na primeira folha (MOC 7.0 Anexo II, item 3.5) e precisa ter todas as
    /// duplicatas (item 3.3.2). Quando não cabe deixando espaço para a tabela de produtos, a geração falha com uma
    /// mensagem que informa quantas duplicatas cabem, em vez de produzir um DANFE com quadros sobrepostos.
    /// </summary>
    [TestClass]
    public class DanfeDuplicatasCapacidadeTests
    {
        private static DanfeViewModel Modelo(bool leiauteNt, Orientacao orientacao, int duplicatas)
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine("Xml", "NFe", "v4.00", "v4_ComDesconto.xml"));
            model.ExibirLeiauteReformaTributaria = leiauteNt;
            model.Orientacao = orientacao;
            model.Duplicatas = Enumerable.Range(1, duplicatas).Select(i => new DuplicataViewModel
            {
                Numero = i.ToString("000"),
                Vecimento = new DateTime(2027, 1, 10).AddMonths(i),
                Valor = 1234.56 * i
            }).ToList();
            return model;
        }

        private static string Gerar(DanfeViewModel model)
        {
            try
            {
                using (var danfe = new Danfe(model))
                using (var ms = new MemoryStream())
                {
                    danfe.Gerar();
                    danfe.Salvar(ms);
                }
                return null;
            }
            catch (InvalidOperationException e)
            {
                return e.Message;
            }
        }

        [DataTestMethod]
        [DataRow(true, Orientacao.Retrato, 30)]
        [DataRow(true, Orientacao.Paisagem, 9)]
        [DataRow(false, Orientacao.Retrato, 50)]
        [DataRow(false, Orientacao.Paisagem, 25)]
        public void AcimaDaCapacidade_ErroComCapacidade_ECapacidadeGera(bool leiauteNt, Orientacao orientacao, int capacidadeMinima)
        {
            // 120 é o máximo de dup no schema da NF-e.
            var erro = Gerar(Modelo(leiauteNt, orientacao, 120));
            Assert.IsNotNull(erro, "120 duplicatas não cabem na primeira folha.");
            StringAssert.Contains(erro, "A NF-e tem 120 duplicatas");
            StringAssert.Contains(erro, orientacao == Orientacao.Retrato ? "orientação retrato" : "orientação paisagem");
            StringAssert.Contains(erro, leiauteNt ? "leiaute da NT 2026.010" : "leiaute anterior");

            var m = System.Text.RegularExpressions.Regex.Match(erro, @"comporta até (\d+)");
            Assert.IsTrue(m.Success, erro);
            int capacidade = int.Parse(m.Groups[1].Value);
            Assert.IsTrue(capacidade >= capacidadeMinima, $"Capacidade {capacidade} menor que a esperada ({capacidadeMinima}).");

            // A capacidade informada é exata: com ela gera, com uma a mais falha.
            Assert.IsNull(Gerar(Modelo(leiauteNt, orientacao, capacidade)), $"{capacidade} duplicatas deveriam caber.");
            var erro2 = Gerar(Modelo(leiauteNt, orientacao, capacidade + 1));
            Assert.IsNotNull(erro2, $"{capacidade + 1} duplicatas não deveriam caber.");
            StringAssert.Contains(erro2, $"comporta até {capacidade} ");
        }

        [TestMethod]
        public void Mensagem_SugereAlternativa()
        {
            StringAssert.Contains(Gerar(Modelo(true, Orientacao.Paisagem, 120)), "Use a orientação retrato ou o leiaute anterior.");
            StringAssert.Contains(Gerar(Modelo(false, Orientacao.Paisagem, 120)), "Use a orientação retrato.");
            StringAssert.Contains(Gerar(Modelo(true, Orientacao.Retrato, 120)), "Use o leiaute anterior.");
        }
    }
}
