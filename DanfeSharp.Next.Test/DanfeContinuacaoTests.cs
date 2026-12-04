using System;
using System.IO;
using System.Linq;
using DanfeSharp.Next.Blocos;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// Campos no tamanho máximo do leiaute: informações complementares que continuam nas folhas seguintes (MOC 7.0
    /// Anexo II, itens 3.1.8 e 3.5) e número de duplicata longo.
    /// </summary>
    [TestClass]
    public class DanfeContinuacaoTests
    {
        private const string Chave = "52261011222333000181550010000011161480416747";

        private static string Xml(string infCpl = null, string nDup = null, string chave = null)
        {
            var xml = File.ReadAllText(Path.Combine("Xml", "NFe", "v4.00", "v4_ComDesconto.xml"));

            if (nDup != null)
                xml = xml.Replace("<pag>", $"<cobr><dup><nDup>{nDup}</nDup><dVenc>2026-11-30</dVenc><vDup>854.05</vDup></dup></cobr><pag>");

            if (infCpl != null)
                xml = xml.Replace("</pag>", $"</pag><infAdic><infCpl>{infCpl}</infCpl></infAdic>");

            if (chave != null)
                xml = xml.Replace("Id=\"NFe" + Chave + "\"", "Id=\"" + chave + "\"");

            return xml;
        }

        // 5000 caracteres, o tamanho máximo de infCpl no leiaute da NF-e, em linhas curtas: não cabe numa folha.
        private static string TextoLongo() =>
            String.Join("\n", Enumerable.Range(1, 1000).Select(i => "P" + i.ToString("0000"))).Substring(0, 5000);

        private static Danfe Gerar(DanfeViewModel model, string nome)
        {
            var danfe = new Danfe(model);
            danfe.Gerar();
            Directory.CreateDirectory("Output");
            danfe.Salvar(Path.Combine("Output", nome));
            return danfe;
        }

        [DataTestMethod]
        [DataRow(true, Orientacao.Retrato)]
        [DataRow(false, Orientacao.Retrato)]
        [DataRow(true, Orientacao.Paisagem)]
        [DataRow(false, Orientacao.Paisagem)]
        public void InformacoesComplementaresMaximas_ContinuamNaFolhaSeguinte(bool reformaTributaria, Orientacao orientacao)
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(Xml(TextoLongo()));
            model.ExibirLeiauteReformaTributaria = reformaTributaria;
            model.Orientacao = orientacao;

            using (var danfe = Gerar(model, $"Danfe_InfCplMaximo_{reformaTributaria}_{orientacao}.pdf"))
            {
                var dados = danfe._Blocos.OfType<BlocoDadosAdicionais>().Single();
                Assert.IsTrue(dados.LinhasExcedentes.Count > 0, "O texto deve passar do quadro da primeira folha.");
                Assert.IsTrue(danfe.Paginas.Count >= 2, "A continuação fica nas folhas seguintes.");

                // As linhas que continuam terminam o texto original.
                var fim = dados.LinhasExcedentes.Last().Trim();
                StringAssert.EndsWith(TextoLongo(), fim);
            }
        }

        [TestMethod]
        public void InformacoesComplementaresCurtas_FicamNaPrimeiraFolha()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(Xml("PEDIDO 123"));

            using (var danfe = Gerar(model, "Danfe_InfCplCurto.pdf"))
            {
                Assert.AreEqual(0, danfe._Blocos.OfType<BlocoDadosAdicionais>().Single().LinhasExcedentes.Count);
                Assert.AreEqual(1, danfe.Paginas.Count);
            }
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void NumeroDuplicataMaximo_Gera(bool reformaTributaria)
        {
            // nDup tem até 60 caracteres; antes, no leiaute anterior, o valor alinhado à direita saía da folha.
            var model = DanfeViewModelCreator.CriarDeStringXml(Xml(nDup: new string('9', 60)));
            model.ExibirLeiauteReformaTributaria = reformaTributaria;

            using (Gerar(model, $"Danfe_nDupMaximo_{reformaTributaria}.pdf")) { }
        }

        [TestMethod]
        public void IdComPrefixoEChaveCurta_ErroClaro()
        {
            // "NFe" + 41 caracteres também soma 44: não pode ser lido como uma chave sem prefixo.
            var e = Assert.ThrowsException<ArgumentException>(() => DanfeViewModelCreator.CriarDeStringXml(Xml(chave: "NFe" + Chave.Substring(0, 41))));
            StringAssert.Contains(e.Message, "Id");
        }
    }
}
