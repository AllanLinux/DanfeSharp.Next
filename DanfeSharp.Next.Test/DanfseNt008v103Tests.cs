using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DanfeSharp.Next.NFSe;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// NT 008 v1.03.01: DANFSe v2.1 (Simples Nacional, ajustes da base e informações complementares) e DANFSe Especial v1.0.
    /// </summary>
    [TestClass]
    public class DanfseNt008v103Tests
    {
        private static readonly string OutputDirectory = Path.Combine("Output", "Nt008v103");

        public DanfseNt008v103Tests()
        {
            Directory.CreateDirectory(OutputDirectory);
        }

        /// <summary>Troca a primeira ocorrência de cada padrão (expressão regular).</summary>
        private static string Trocar(string xml, params string[] trocas)
        {
            for (int i = 0; i < trocas.Length; i += 2)
            {
                var r = new Regex(trocas[i], RegexOptions.Singleline);
                Assert.IsTrue(r.IsMatch(xml), trocas[i]);
                string novo = trocas[i + 1];
                xml = r.Replace(xml, _ => novo, 1);
            }
            return xml;
        }

        private static string Xml(params string[] trocas) => Trocar(File.ReadAllText(Path.Combine("Xml", "NFSe", "nfse_nt009_release2.xml")), trocas);

        private static DanfseViewModel Ler(string xml) => DanfseViewModelCreator.CriarDeStringXml(xml);

        private static void Gerar(DanfseViewModel m, string pdf)
        {
            using (var danfse = new Danfse(m))
            {
                danfse.Gerar();
                Assert.AreEqual(1, danfse.PdfDocument.PageCount);
                danfse.Salvar(Path.Combine(OutputDirectory, pdf));
            }
        }

        #region DANFSe v2.1

        private static string XmlSimplesNacional(string opSimpNac = "3") => Xml(
            "<opSimpNac>1</opSimpNac>", $"<opSimpNac>{opSimpNac}</opSimpNac><regApTribSN>1</regApTribSN><regApIBSCBSSN>1</regApIBSCBSSN>",
            "</xDescServ>", "</xDescServ><cAtvSN>12</cAtvSN>",
            "<vCalcAjusteBCIBSCBS>500.00</vCalcAjusteBCIBSCBS>", "<vCalcAjusteBCIBSCBS>500.00</vCalcAjusteBCIBSCBS><vReceitaBrutaSN>119500.00</vReceitaBrutaSN>",
            "</gTribCompraGov>", "</gTribCompraGov><gTribSN><pIBSSN>1.10</pIBSSN><vIBSSN>1314.50</vIBSSN><pCBSSN>2.20</pCBSSN><vCBSSN>2629.00</vCBSSN></gTribSN>",
            "<totTrib>.*?</totTrib>", "<totTrib><pTotTribSN>8.50</pTotTribSN></totTrib>");

        [TestMethod]
        public void SimplesNacional_CamposDoXml()
        {
            var m = Ler(XmlSimplesNacional());

            Assert.IsFalse(m.Especial);
            Assert.IsTrue(m.ExibirSimplesNacional);
            Assert.AreEqual("IBS e CBS apurados pelo SN", m.Prestador.RegimeApuracaoIbsCbsSimplesNacional);
            StringAssert.StartsWith(m.AtividadeSimplesNacional, "Prestação de serviços da área da construção civil");
            Assert.AreEqual(119500, m.ReceitaBrutaSimplesNacional);
            Assert.AreEqual(1.10, m.AliquotaIbsSimplesNacional);
            Assert.AreEqual(1314.50, m.ValorIbsSimplesNacional);
            Assert.AreEqual(2.20, m.AliquotaCbsSimplesNacional);
            Assert.AreEqual(2629.00, m.ValorCbsSimplesNacional);
            StringAssert.EndsWith(m.InformacoesComplementares, "\nAlíquota no Simples Nacional: 8,50 %");
            Gerar(m, "v21_simples_nacional.pdf");
        }

        [TestMethod]
        public void SimplesNacional_SemDados_QuadroSuprimido()
        {
            var m = Ler(Xml());
            Assert.IsFalse(m.ExibirSimplesNacional);
            Assert.IsNull(m.AtividadeSimplesNacional);
            Gerar(m, "v21_nao_optante.pdf");
        }

        [DataTestMethod]
        [DataRow("07", "Prestação de serviços, cessão de direitos")]
        [DataRow("7", "Prestação de serviços, cessão de direitos")]
        [DataRow("14", "Prestação de serviços - Anexo IV")]
        [DataRow("90", "Operações não tributadas")]
        [DataRow("99", "99")]
        public void AtividadeSimplesNacional_Codigos(string codigo, string inicio)
        {
            StringAssert.StartsWith(Ler(Xml("</xDescServ>", $"</xDescServ><cAtvSN>{codigo}</cAtvSN>")).AtividadeSimplesNacional, inicio);
        }

        [TestMethod]
        public void TotalDeAjustesDoIssqn_SomaInformadoECalculado()
        {
            Assert.AreEqual(40000.0, Ler(Xml()).TotalDeducoesReducoes);
            Assert.AreEqual(42500.0, Ler(Xml("<vBC>80000.00</vBC>", "<vCalcAjusteBCISSQN>2500.00</vCalcAjusteBCISSQN><vBC>80000.00</vBC>")).TotalDeducoesReducoes);
        }

        [DataTestMethod]
        [DataRow("-1000.00", 7880.0)]
        [DataRow("-10000.00", 1120.0)] // somatório negativo sai sem o sinal
        public void AjustesDoIbsCbs_ComercioExterior_SemSinal(string valor, double esperado)
        {
            var m = Ler(Xml("</vAjusteBCISSQN>", $"</vAjusteBCISSQN><vAjusteBCIBSCBSComExt>{valor}</vAjusteBCIBSCBSComExt>"));
            Assert.AreEqual(esperado, m.ExclusoesReducoesBaseCalculo.Value, 0.001);
        }

        [TestMethod]
        public void InformacoesComplementares_ObraEImovel()
        {
            var m = Ler(Xml(
                "</cServ>", "</cServ><obra><inscImobFisc>OBRA-1</inscImobFisc><end><CEP>20040003</CEP><xLgr>RUA A</xLgr><nro>1</nro><xBairro>CENTRO</xBairro></end></obra><atvEvento><idAtvEvt>EVT-9</idAtvEvt></atvEvento>"
                    + "<infoCompl><docRef>REF-1</docRef><xPed>PED-2</xPed><xInfComp>Texto do contribuinte</xInfComp></infoCompl>",
                "</imovel>", "<gUnidImob><inscImobFisc>IM-1</inscImobFisc><cCIB>12345678</cCIB></gUnidImob><gUnidImob><end><CEP>01310100</CEP><xLgr>AV P</xLgr><nro>2</nro></end></gUnidImob></imovel>"));

            Assert.AreEqual("Inf. Cont.: Texto do contribuinte | Doc. Ref.: REF-1 | Inf. Obra - CEP: 20.040-003 | Inf. Imóvel - CIB: 12345678"
                + " | Inf. Imóvel - CEP: 01.310-100 | Insc. Imob.: OBRA-1, IM-1 | Cod. Evt.: EVT-9 | Núm. Ped.: PED-2", m.InformacoesComplementares.Split('\n')[0]);
        }

        [TestMethod]
        public void InformacoesComplementares_AbreviamSoOTextoDoContribuinte()
        {
            var m = Ler(Xml("</cServ>", "</cServ><infoCompl><docRef>REF-FINAL</docRef><xPed>PEDIDO-77</xPed><xInfComp>" + String.Join(" ", Enumerable.Repeat("informação longa", 200)) + "</xInfComp></infoCompl>"));
            var linha = m.InformacoesComplementares.Split('\n')[0];

            Assert.IsTrue(linha.Length <= 2000, linha.Length.ToString());
            StringAssert.EndsWith(linha, "... | Doc. Ref.: REF-FINAL | Núm. Ped.: PEDIDO-77");
            Gerar(m, "v21_informacoes_longas.pdf");
        }

        [TestMethod]
        public void DestinatarioProprioTomador_IndDestNaRaizDaDps()
        {
            // XSD 1.02: indDest = 0 depois do tomador, sem o grupo dest
            var m = Ler(Xml("<indDest>1</indDest><dest>.*?</dest>", "<indDest>0</indDest>"));
            Assert.IsTrue(m.DestinatarioProprioTomador);
            Assert.IsNull(m.Destinatario);
            Gerar(m, "v21_destinatario_proprio_tomador.pdf");
        }

        [TestMethod]
        public void DestinatarioProprioTomador_IndDestNoGrupoIbsCbs()
        {
            var m = Ler(Xml("<indDest>1</indDest><dest>.*?</dest>", "", "<tpEnteGov>2</tpEnteGov>", "<tpEnteGov>2</tpEnteGov><indDest>0</indDest>"));
            Assert.IsTrue(m.DestinatarioProprioTomador);
        }

        [TestMethod]
        public void DestinatarioNoExterior_TelefoneSemMascaraBrasileira()
        {
            var m = Ler(Xml("<dest>.*?</dest>", "<dest><NIF>US-1</NIF><xNome>EMPRESA TESTE INC</xNome><end><endExt><cPais>US</cPais><cEndPost>62704</cEndPost>"
                + "<xCidade>Springfield</xCidade><xEstProvReg>Illinois</xEstProvReg></endExt><xLgr>STREET</xLgr><nro>1</nro><xBairro>DOWNTOWN</xBairro></end><fone>12175550104</fone></dest>"));
            Assert.AreEqual("12175550104", m.Destinatario.Telefone);
            Assert.AreEqual("(21) 3000-4004", m.Prestador.Telefone);
        }

        [TestMethod]
        public void TotaisAproximados_SemValores_SaemComTraco()
        {
            var m = Ler(Xml("<totTrib>.*?</totTrib>", "<totTrib><indTotTrib>0</indTotTrib></totTrib>"));
            StringAssert.EndsWith(m.InformacoesComplementares, "Totais Aproximados dos Tributos cfe. Lei nº 12.741/2012: Federais: -; Estaduais: -; Municipais: -");
        }

        [TestMethod]
        public void NotaCheia_CabeEmUmaPagina()
        {
            var m = Ler(XmlSimplesNacional());
            m.Intermediario = m.Tomador;
            m.DescricaoServico = String.Join("\n", Enumerable.Range(1, 14).Select(i => $"Linha {i} da descrição do serviço"));
            m.RegimeEspecialTributacao = "Estimativa";
            m.ExibirRegimeEspecial = true;
            m.InformacoesContribuinte = String.Join(" ", Enumerable.Repeat("observação", 150));
            m.InformacoesComplementares = "Inf. Cont.: " + m.InformacoesContribuinte + " | Doc. Ref.: REF-FINAL\nAlíquota no Simples Nacional: 8,50 %";
            Gerar(m, "v21_nota_cheia.pdf");
        }

        #endregion

        #region DANFSe Especial v1.0

        private const string Unidade = "<gUnidImob><inscImobFisc>5839201746185029374618502937{0}</inscImobFisc><cCIB>1234567{0}</cCIB></gUnidImob>";
        private const string UnidadeComEndereco = "<gUnidImob><end><CEP>12345578</CEP><xLgr>Avenida Erasmo Braga</xLgr><nro>11-{0}</nro><xBairro>Centro</xBairro></end></gUnidImob>";

        private static string Unidades() => String.Concat(Enumerable.Range(1, 2).Select(i => String.Format(Unidade, i)))
            + String.Concat(Enumerable.Range(3, 5).Select(i => String.Format(UnidadeComEndereco, i)));

        private static string XmlLocacao() => Xml(
            "<cTribNac>070201</cTribNac>", "<cTribNac>990301</cTribNac>",
            "<xTribNac>.*?</xTribNac>", "<xTribNac>Locação de Bens Imóveis</xTribNac><xNBS>Serviços de locação de imóveis próprios ou de terceiros</xNBS>",
            "<cIndOp>100301</cIndOp>", "<cIndOp>020101</cIndOp>",
            "<tribMun>.*?</tribMun>", "",
            "</imovel>", Unidades() + "</imovel>");

        private static string XmlCondominio()
        {
            var cobrancas = String.Concat(new[] { "01", "02", "03", "04", "05", "99" }.Select(c =>
                $"<gCobranca><tpCobranca>{c}</tpCobranca>{(c == "99" ? "<xTpCobranca>Outra</xTpCobranca>" : "")}<vCobranca>1000.00</vCobranca></gCobranca>"));
            var descontos = String.Concat(Enumerable.Range(1, 6).Select(i => $"<gDesconto><tpDesconto>{(i < 4 ? 1 : 2)}</tpDesconto><xTpDesconto>Exemplo {i}</xTpDesconto><vDesconto>100.00</vDesconto></gDesconto>"));
            return Trocar(XmlLocacao(),
                "<cTribNac>990301</cTribNac>", "<cTribNac>990501</cTribNac>",
                "<gLocacao>.*?</gLocacao>", "",
                "</imovel>", $"</imovel><condominios><dVencOrig>2026-11-10</dVencOrig>{cobrancas}{descontos}</condominios>");
        }

        [DataTestMethod]
        [DataRow("990101", false)]
        [DataRow("990201", true)]
        [DataRow("990305", true)]
        [DataRow("990401", true)]
        [DataRow("990501", true)]
        [DataRow("070201", false)]
        public void Especial_SoNosNovosFatosGeradores(string codigo, bool especial)
        {
            Assert.AreEqual(especial, Ler(Xml("<cTribNac>070201</cTribNac>", $"<cTribNac>{codigo}</cTribNac>")).Especial);
        }

        [TestMethod]
        public void Especial_Locacao()
        {
            var m = Ler(XmlLocacao());
            var i = m.Imoveis;

            Assert.IsTrue(m.Especial);
            Assert.AreEqual("99.03.01", m.CodigoTributacao);
            Assert.AreEqual("Serviços de locação de imóveis próprios ou de terceiros", m.DescricaoNbs);
            Assert.AreEqual("3550308 / São Paulo / SP", i.Municipio);
            Assert.AreEqual(new DateTime(2026, 12, 20), i.DataVencimentoOriginal);
            Assert.AreEqual(100.0, i.PercentualCopropriedade);
            Assert.AreEqual(120000.0, i.ValorTotalOperacao);
            Assert.AreEqual(7, i.Unidades.Count);
            Assert.AreEqual("12345671", i.Unidades[0].CibOuEndereco);
            Assert.AreEqual("Avenida Erasmo Braga, 11-3, Centro, CEP 12.345-578", i.Unidades[2].CibOuEndereco);
            // 500,00 + 1.000,00 (locação de imóveis) + 4.000,00 + 780,00 + 3.600,00
            Assert.AreEqual(9880.0, m.ExclusoesReducoesBaseCalculo);
            // Os imóveis têm quadro próprio
            Assert.IsFalse(m.InformacoesComplementares.Contains("Insc. Imob."));
            Gerar(m, "especial_locacao.pdf");
        }

        [TestMethod]
        public void Especial_BensMoveis()
        {
            var bens = String.Concat(Enumerable.Range(1, 12).Select(i => $"<bensMoveis><cNCMBemMovel>84713000</cNCMBemMovel><xNCMBemMovel>Plataforma móvel para apoio logístico temporário, fabricante x, modelo y, capacidade {i}</xNCMBemMovel><qtdNCMBemMovel>{i * 5}</qtdNCMBemMovel></bensMoveis>"));
            var m = Ler(Trocar(XmlLocacao(), "<cTribNac>990301</cTribNac>", "<cTribNac>990401</cTribNac>", "<imovel>.*?</imovel>", bens));

            Assert.IsNull(m.Imoveis);
            Assert.AreEqual(12, m.BensMoveis.Count);
            Assert.AreEqual("8471.30.00", m.BensMoveis[0].Ncm);
            Assert.AreEqual("60", m.BensMoveis[11].Quantidade);
            Gerar(m, "especial_bens_moveis.pdf");
        }

        [TestMethod]
        public void Especial_Condominio()
        {
            var m = Ler(XmlCondominio());

            Assert.AreEqual(new DateTime(2026, 11, 10), m.Condominio.DataVencimentoOriginal);
            Assert.IsNull(m.Imoveis.PercentualCopropriedade);
            Assert.AreEqual(6, m.Condominio.Cobrancas.Count);
            Assert.AreEqual("Condomínio Ordinário", m.Condominio.Cobrancas[0].Tipo);
            Assert.AreEqual("Outra", m.Condominio.Cobrancas[5].Descricao);
            Assert.AreEqual("Desconto Incondicionado", m.Condominio.Descontos[0].Tipo);
            Assert.AreEqual("Desconto Condicionado", m.Condominio.Descontos[5].Tipo);
            Gerar(m, "especial_condominio.pdf");
        }

        [TestMethod]
        public void Especial_CondominioCheio_CabeEmUmaPagina()
        {
            var m = Ler(XmlCondominio());
            m.Intermediario = m.Tomador;
            m.ReceitaBrutaSimplesNacional = 1;
            m.AliquotaCbsSimplesNacional = 1;
            m.AtividadeSimplesNacional = "Operações não tributadas";
            m.DescricaoServico = String.Join("\n", Enumerable.Range(1, 14).Select(i => $"Linha {i} da descrição da operação"));
            Gerar(m, "especial_condominio_cheio.pdf");
        }

        #endregion
    }
}
