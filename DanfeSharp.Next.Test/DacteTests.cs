using System.IO;
using System.Linq;
using DanfeSharp.Next.CTe;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    [TestClass]
    public class DacteTests
    {
        public readonly string OutputDirectory = Path.Combine("Output", "CTe");
        public readonly string InputDirectory = Path.Combine("Xml", "CTe");

        public DacteTests()
        {
            if (!Directory.Exists(OutputDirectory))
                Directory.CreateDirectory(OutputDirectory);
        }

        private DacteViewModel Ler(string arquivo) => DacteViewModelCreator.CriarDeArquivoXml(Path.Combine(InputDirectory, arquivo));

        private int Gerar(DacteViewModel model, string nomePdf, bool comLogo = false)
        {
            using (var dacte = new Dacte(model))
            {
                if (comLogo) dacte.AdicionarLogoImagem(Path.Combine("Logos", "JPG", "Horizontal.jpg"));
                dacte.Gerar();
                int folhas = dacte.PdfDocument.PageCount;
                dacte.Salvar(Path.Combine(OutputDirectory, nomePdf));
                return folhas;
            }
        }

        [TestMethod]
        public void Rodoviario() => Assert.AreEqual(1, Gerar(Ler("cte_rodoviario.xml"), "cte_rodoviario.pdf", true));

        [TestMethod]
        public void MuitosDocumentos_ContinuaEmOutrasFolhas() => Assert.IsTrue(Gerar(Ler("cte_muitos_documentos.xml"), "cte_muitos_documentos.pdf") > 1);

        [TestMethod]
        public void Rodoviario_Modelo()
        {
            var m = Ler("cte_rodoviario.xml");

            Assert.AreEqual(4567, m.Numero);
            Assert.AreEqual("RODOVIÁRIO", m.DescricaoModal);
            Assert.AreEqual("12345678", m.Rntrc);
            Assert.AreEqual("Curitiba - PR", m.InicioPrestacao);
            Assert.AreEqual("Sao Paulo - SP", m.TerminoPrestacao);
            Assert.AreEqual("Empresa Exemplo Ltda", m.Remetente.RazaoSocial);
            Assert.AreEqual("Cliente Exemplo S/A", m.Destinatario.RazaoSocial);
            Assert.AreEqual("REMETENTE", m.TomadorPapel);
            Assert.AreSame(m.Remetente, m.Tomador);
            Assert.IsNull(m.Expedidor);

            Assert.AreEqual(1500.00, m.ValorTotalServico);
            Assert.AreEqual(5, m.Componentes.Count);
            Assert.AreEqual(48500.00, m.ValorCarga);
            Assert.AreEqual(4, m.Quantidades.Count);
            Assert.AreEqual("KG", m.Quantidades[0].Unidade);

            Assert.AreEqual("00 - TRIBUTAÇÃO NORMAL", m.IcmsSituacaoTributaria);
            Assert.AreEqual(180.00, m.IcmsValor);
            Assert.IsTrue(m.PossuiIbsCbs);
            Assert.AreEqual(13.50, m.CbsValor);
            Assert.AreEqual(0.90, m.CbsAliquota);

            Assert.AreEqual(3, m.Documentos.Count);
            Assert.AreEqual("NF-e", m.Documentos[0].Tipo);
            Assert.AreEqual("001/000001234", m.Documentos[0].SerieNumero);
            StringAssert.StartsWith(m.ProtocoloAutorizacao, "141260000077001");
            StringAssert.Contains(m.QrCode, "chCTe=");
            // Manual do DACTE, item 3: ObsCont vai para "Uso exclusivo do emissor", não para as observações.
            Assert.AreEqual("Pedido: PED-2026-0042", m.UsoExclusivoEmissor);
            StringAssert.DoesNotMatch(m.Observacoes, new System.Text.RegularExpressions.Regex("PED-2026-0042"));
            StringAssert.Contains(m.Observacoes, "Documento ficticio");
        }

        [TestMethod]
        public void Leiaute104_DocumentosNoRemetente()
        {
            // No CT-e 1.04 os documentos ficavam em rem (não havia infDoc); antes a tabela saía vazia.
            var xml = File.ReadAllText(Path.Combine(InputDirectory, "cte_rodoviario.xml"));
            var infDoc = System.Text.RegularExpressions.Regex.Match(xml, @"<infDoc>(.*?)</infDoc>", System.Text.RegularExpressions.RegexOptions.Singleline);
            xml = xml.Replace(infDoc.Value, "").Replace("</rem>", infDoc.Groups[1].Value + "</rem>");

            var m = DacteViewModelCreator.CriarDeStringXml(xml);

            Assert.AreEqual(3, m.Documentos.Count);
            Assert.AreEqual("NF-e", m.Documentos[0].Tipo);
            Assert.AreEqual("001/000001234", m.Documentos[0].SerieNumero);
            Assert.IsTrue(Gerar(m, "cte_leiaute104.pdf") >= 1);
        }

        [TestMethod]
        public void ReservadoAoFisco_SoObsFisco_SemTextoDaBiblioteca()
        {
            // Item 2.8: quadro reservado ao fisco; item 2.2: nada que não conste do XML. Antes ia ali "EMITIDO EM
            // CONTINGÊNCIA (tpEmis 5)", texto da biblioteca, e o infAdFisco.
            var xml = File.ReadAllText(Path.Combine(InputDirectory, "cte_rodoviario.xml"))
                .Replace("<tpEmis>1</tpEmis>", "<tpEmis>5</tpEmis>")
                .Replace("</ObsCont>", "</ObsCont><ObsFisco xCampo=\"Regime\"><xTexto>ESPECIAL 123</xTexto></ObsFisco>");

            var m = DacteViewModelCreator.CriarDeStringXml(xml);
            Assert.AreEqual("Regime: ESPECIAL 123", m.InformacoesFisco);

            using (var dacte = new Dacte(m))
            {
                dacte.Gerar();
                dacte.Salvar(Path.Combine(OutputDirectory, "cte_obsfisco.pdf"));
            }
        }

        [TestMethod]
        public void FolhasAdicionais_NaturezaIeCnpjDoEmitente()
        {
            // Item 2.11: toda folha adicional traz natureza da operação, IE e CNPJ do emitente.
            var m = Ler("cte_muitos_documentos.xml");
            using (var dacte = new Dacte(m))
            {
                dacte.Gerar();
                Assert.IsTrue(dacte.PdfDocument.PageCount > 1);
            }

            using (var dacte = new Dacte(m))
            {
                var campos = dacte.MontarCabecalho(out _).Drawables.OfType<FlexibleLine>().SelectMany(l => l.Elementos).OfType<Campo>().ToList();
                var natureza = campos.Single(c => c.Cabecalho == "CFOP - Natureza da operação");
                StringAssert.Contains(natureza.Conteudo, m.NaturezaOperacao);
                Assert.AreEqual(Formatador.FormatarCpfCnpj(m.Emitente.CnpjCpf), campos.Single(c => c.Cabecalho == "CNPJ/CPF do emitente").Conteudo);
                Assert.AreEqual(m.Emitente.Ie, campos.Single(c => c.Cabecalho == "Inscrição estadual do emitente").Conteudo);
            }
        }

        [TestMethod]
        public void MuitosDocumentos_Modelo()
        {
            var m = Ler("cte_muitos_documentos.xml");

            Assert.AreEqual(80, m.Documentos.Count);
            Assert.AreEqual("AÉREO", m.DescricaoModal);
            Assert.AreEqual("OUTROS", m.TomadorPapel);
            Assert.AreEqual("Operador Logistico Exemplo S/A", m.Tomador.RazaoSocial);
            Assert.AreEqual("Sao Paulo", m.Tomador.Municipio);
            Assert.AreEqual("Armazem Expedidor Ltda", m.Expedidor.RazaoSocial);
            Assert.AreEqual("Centro de Distribuicao Recebedor Ltda", m.Recebedor.RazaoSocial);
            Assert.IsFalse(m.PossuiIbsCbs);
            CollectionAssert.Contains(m.InformacoesModal.Select(c => c.Key).ToList(), "aereo/tarifa/vTarifa");
        }
    }
}
