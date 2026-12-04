using System;
using System.IO;
using System.Linq;
using DanfeSharp.Next.Blocos;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// DANFE em contingência (MOC 7.0 Anexo II, itens 3.9.2 e 3.9.3) e rótulos dos totais do leiaute anterior (item 3.7.3).
    /// </summary>
    [TestClass]
    public class DanfeContingenciaTests
    {
        private static readonly string XmlDir = Path.Combine("Xml", "NFe", "v4.00");
        private const string Chave = "52261011222333000181550010000011161480416747";

        private static string XmlEmContingencia(string tpEmis)
        {
            var xml = File.ReadAllText(Path.Combine(XmlDir, "v4_ComDesconto.xml"));
            xml = xml.Replace("<tpEmis>1</tpEmis>", $"<tpEmis>{tpEmis}</tpEmis>")
                     .Replace("<verProc>1.0.0.0</verProc>", "<verProc>1.0.0.0</verProc><dhCont>2026-10-30T10:00:00-03:00</dhCont><xJust>Falha de comunicacao com a SEFAZ autorizadora</xJust>");
            int inicio = xml.IndexOf("<protNFe", StringComparison.Ordinal);
            int fim = xml.IndexOf("</protNFe>", StringComparison.Ordinal) + "</protNFe>".Length;
            return xml.Remove(inicio, fim - inicio);
        }

        private static void Gerar(DanfeViewModel model, string nome)
        {
            Directory.CreateDirectory(Path.Combine("Output", "Contingencia"));
            using (var danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(Path.Combine("Output", "Contingencia", nome + ".pdf"));
            }
        }

        [TestMethod]
        public void FsDa_SemProtocolo_MontaDadosDaNFe()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(XmlEmContingencia("5"));

            // cUF 52 (cMun 5208707), tpEmis 5, CPF 12345678909, vNF 854,05, sem ICMS próprio (2), sem ICMS ST (2),
            // dia 30 e DV 3, calculado à parte pelo módulo 11 da chave de acesso.
            Assert.AreEqual("525000123456789090000000008540522303", model.DadosNFeContingencia);
            StringAssert.Contains(model.TextoAdicional(), "DANFE EM CONTINGÊNCIA FS-DA");
            StringAssert.Contains(model.TextoAdicional(), "Falha de comunicacao");
            Assert.IsTrue(model.TextoAdicional().StartsWith("DANFE EM CONTINGÊNCIA FS-DA"), "O aviso abre as informações complementares.");
            // MOC 7.0 Anexo II, item 3.1.9: o contribuinte não preenche o quadro "Reservado ao Fisco".
            Assert.AreEqual("", model.TextoAdicionalFisco());

            Gerar(model, "FS-DA");
        }

        [TestMethod]
        public void FsDa_Campo2ComDadosDaNFe()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(XmlEmContingencia("5"));
            var estilo = new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico());
            var bloco = new BlocoIdentificacaoEmitente(model, estilo);

            var campos = bloco.MainVerticalStack.Drawables.OfType<DanfeSharp.Next.Elementos.LinhaCampos>()
                .SelectMany(l => l.Elementos.OfType<Campo>()).ToList();
            var campo2 = campos.Single(c => c.Cabecalho == "Dados da NF-e");
            Assert.AreEqual("5250 0012 3456 7890 9000 0000 0085 4052 2303", campo2.Conteudo);
        }

        [TestMethod]
        public void Epec_SemProtocoloDoEvento_ErroClaro()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(XmlEmContingencia("4"));
            var e = Assert.ThrowsException<InvalidOperationException>(() => new Danfe(model));
            StringAssert.Contains(e.Message, "EPEC");
        }

        private static string XmlEventoEpec(string chave) =>
            "<procEventoNFe versao=\"1.00\" xmlns=\"http://www.portalfiscal.inf.br/nfe\"><evento versao=\"1.00\"><infEvento Id=\"ID110140" + chave + "01\">"
            + "<cOrgao>91</cOrgao><tpAmb>1</tpAmb><CNPJ>11222333000181</CNPJ><chNFe>" + chave + "</chNFe><dhEvento>2026-10-30T10:05:00-03:00</dhEvento>"
            + "<tpEvento>110140</tpEvento><nSeqEvento>1</nSeqEvento><verEvento>1.00</verEvento><detEvento versao=\"1.00\"><descEvento>EPEC</descEvento></detEvento></infEvento></evento>"
            + "<retEvento versao=\"1.00\"><infEvento><tpAmb>1</tpAmb><cStat>136</cStat><xMotivo>Evento registrado, mas nao vinculado a NF-e</xMotivo>"
            + "<dhRegEvento>2026-10-30T10:06:07-03:00</dhRegEvento><nProt>891260000000123</nProt></infEvento></retEvento></procEventoNFe>";

        [TestMethod]
        public void Epec_ComEvento_UsaProtocoloDoEpec()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(XmlEmContingencia("4"));
            DanfeViewModelCreator.DefinirProtocoloEpec(model, XmlEventoEpec(Chave));

            Assert.AreEqual("891260000000123 30/10/2026 10:06:07", model.ProtocoloEpec);
            StringAssert.Contains(model.TextoAdicional(), "DANFE EM CONTINGÊNCIA EPEC");
            Gerar(model, "EPEC");
        }

        [TestMethod]
        public void Epec_EventoDeOutraNota_Rejeitado()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(XmlEmContingencia("4"));
            Assert.ThrowsException<ArgumentException>(() => DanfeViewModelCreator.DefinirProtocoloEpec(model, XmlEventoEpec(Chave.Substring(0, 43) + "0")));
        }

        [TestMethod]
        public void Normal_SemProtocolo_ContinuaRejeitado()
        {
            var xml = XmlEmContingencia("1");
            Assert.ThrowsException<ArgumentException>(() => DanfeViewModelCreator.CriarDeStringXml(xml));
        }

        [TestMethod]
        public void LeiauteAnterior_TotaisComNoveCampos_DivididosEmLinhasDeAteSete()
        {
            // MOC 7.0 Anexo II, item 3.7.3: rótulos com no mínimo 6 pt; com 9 campos por linha eles não caberiam.
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(XmlDir, "v4_ComDesconto.xml"));
            model.ExibirLeiauteReformaTributaria = false;
            model.ExibirIcmsInterestadual = true;
            model.ExibirPisConfins = true;

            var estilo = new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico());
            var bloco = new BlocoCalculoImposto(model, estilo);
            var linhas = bloco.MainVerticalStack.Drawables.OfType<DanfeSharp.Next.Elementos.LinhaCampos>().ToList();

            Assert.AreEqual(4, linhas.Count);
            Assert.IsTrue(linhas.All(l => l.Elementos.Count <= BlocoCalculoImposto.MaximoCamposPorLinhaRetrato));
            Assert.AreEqual(18, linhas.Sum(l => l.Elementos.Count));
            Assert.AreEqual(6F, estilo.FonteCampoCabecalho.Tamanho);
        }
    }
}
