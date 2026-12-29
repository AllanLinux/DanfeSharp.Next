using System;
using System.IO;
using System.Linq;
using DanfeSharp.Next.Modelo;
using DanfeSharp.Next.NFCe;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    [TestClass]
    public class DanfceTests
    {
        public readonly string OutputDirectory = Path.Combine("Output", "NFCe");
        public readonly string InputDirectory = Path.Combine("Xml", "NFCe");

        public DanfceTests()
        {
            if (!Directory.Exists(OutputDirectory))
                Directory.CreateDirectory(OutputDirectory);
        }

        private DanfceViewModel Ler(string arquivo) => DanfceViewModelCreator.CriarDeArquivoXml(Path.Combine(InputDirectory, arquivo));

        private void Gerar(DanfceViewModel model, string nomePdf, bool comLogo = false)
        {
            using (var danfce = new Danfce(model))
            {
                if (comLogo) danfce.AdicionarLogoImagem(Path.Combine("Logos", "JPG", "Horizontal.jpg"));
                danfce.Gerar();
                danfce.Salvar(Path.Combine(OutputDirectory, nomePdf));
            }
        }

        [TestMethod]
        public void Autorizada_80mm() => Gerar(Ler("nfce_autorizada.xml"), "nfce_autorizada_80mm.pdf");

        [TestMethod]
        public void Autorizada_58mm()
        {
            var model = Ler("nfce_autorizada.xml");
            model.LarguraBobina = LarguraBobina.Mm58;
            Gerar(model, "nfce_autorizada_58mm.pdf");
        }

        [TestMethod]
        public void Autorizada_ComLogo() => Gerar(Ler("nfce_autorizada.xml"), "nfce_autorizada_logo.pdf", true);

        [TestMethod]
        public void ContingenciaOffline_80mm() => Gerar(Ler("nfce_contingencia_offline.xml"), "nfce_contingencia_80mm.pdf");

        [TestMethod]
        public void Autorizada_Modelo()
        {
            var m = Ler("nfce_autorizada.xml");

            Assert.AreEqual(321, m.NfNumero);
            Assert.AreEqual("41261012345678000195650010000003211000003217", m.ChaveAcesso);
            Assert.AreEqual(4, m.Produtos.Count);
            Assert.AreEqual(125.11, m.CalculoImposto.ValorTotalProdutos.Value, 0.001);
            Assert.AreEqual(2.00, m.CalculoImposto.Desconto, 0.001);
            Assert.AreEqual(123.11, m.CalculoImposto.ValorTotalNota, 0.001);
            Assert.AreEqual("12345678909", m.Destinatario.CnpjCpf);
            Assert.AreEqual("141260000054321", m.ProtocoloAutorizacao);
            StringAssert.StartsWith(m.QrCode, "https://www.fazenda.pr.gov.br/nfce/qrcode?p=4126");
            Assert.AreEqual("http://www.fazenda.pr.gov.br/nfce/consulta", m.UrlConsulta);

            CollectionAssert.AreEqual(new[] { "Cartão de Crédito", "Dinheiro" }, m.Pagamentos.Select(p => p.Descricao).ToArray());
            Assert.AreEqual(20.00, m.Troco);
            Assert.IsTrue(m.CalculoImposto.PossuiIbsCbsIs);
            Assert.IsTrue(m.IsHomologacao);
            Assert.IsFalse(m.IsContingencia);
        }

        [TestMethod]
        public void ContingenciaOffline_Modelo()
        {
            var m = Ler("nfce_contingencia_offline.xml");

            Assert.IsTrue(m.IsContingencia);
            Assert.IsNull(m.ProtocoloAutorizacao);
            Assert.IsNull(m.Destinatario);
            Assert.AreEqual("Falha de comunicacao com a SEFAZ autorizadora", m.ContingenciaJustificativa);
            Assert.AreEqual("PIX Dinâmico", m.Pagamentos.Single().Descricao);
            Assert.IsFalse(m.CalculoImposto.PossuiIbsCbsIs);
        }

        #region Manual do DANFE NFC-e 6.1: valores finais e tributos informativos

        private DanfceViewModel LerAlterado(params string[] trocas)
        {
            var xml = File.ReadAllText(Path.Combine(InputDirectory, "nfce_autorizada.xml"));
            for (int i = 0; i < trocas.Length; i += 2)
            {
                Assert.IsTrue(xml.Contains(trocas[i]), trocas[i]);
                xml = xml.Replace(trocas[i], trocas[i + 1]);
            }
            return DanfceViewModelCreator.CriarDeStringXml(xml);
        }

        [TestMethod]
        public void ValorAPagar_VNFTot_QuandoInformado()
        {
            Assert.AreEqual(124.37, Ler("nfce_autorizada.xml").CalculoImposto.ValorFinalNota, 0.001);
            Assert.AreEqual(123.11, LerAlterado("<vNFTot>124.37</vNFTot>", "").CalculoImposto.ValorFinalNota, 0.001);
        }

        [TestMethod]
        public void ValoresFinais_SubstituemOsSemTributos()
        {
            var m = LerAlterado(
                "<vNF>123.11</vNF>", "<vNF>123.11</vNF><vProdFinalTot>140.00</vProdFinalTot><vDescFinalTot>2.50</vDescFinalTot><vFreteFinalTot>1.50</vFreteFinalTot><vOutroFinalTot>0.50</vOutroFinalTot>");

            Assert.AreEqual(140.00, m.ValorTotalItens.Value, 0.001);
            Assert.AreEqual(2.50, m.Desconto, 0.001);
            Assert.AreEqual(2.00, m.Acrescimos, 0.001);
            Assert.AreEqual(125.11, Ler("nfce_autorizada.xml").ValorTotalItens.Value, 0.001);
        }

        [TestMethod]
        public void ValorTotal_SomaDosItensFinais_SemOTotalFinal()
        {
            var m = Ler("nfce_autorizada.xml");
            double antes = m.ValorTotalItens.Value;
            m.Produtos[0].ValorUnitarioFinal = m.Produtos[0].ValorUnitario + 1;
            m.Produtos[0].ValorTotalFinal = m.Produtos[0].ValorTotal + 1;
            Assert.AreEqual(antes + 1, m.ValorTotalItens.Value, 0.001);
            Gerar(m, "nfce_valores_finais.pdf");
        }

        [TestMethod]
        public void TributosJaIncluidos_SoQuandoOTotalComprova()
        {
            Assert.IsTrue(Ler("nfce_autorizada.xml").TributosIncluidosNoValorAPagar);
            // Período de testes: tributos destacados, mas fora do total.
            Assert.IsFalse(LerAlterado("<vNFTot>124.37</vNFTot>", "<vNFTot>123.11</vNFTot>").TributosIncluidosNoValorAPagar);
            Assert.IsFalse(LerAlterado("<vNFTot>124.37</vNFTot>", "").TributosIncluidosNoValorAPagar);
        }

        [DataTestMethod]
        [DataRow(LarguraBobina.Mm80, "nfce_monofasia_is_80mm.pdf")]
        [DataRow(LarguraBobina.Mm58, "nfce_monofasia_is_58mm.pdf")]
        public void TributosInformativos_ComMonofasiaEIs(LarguraBobina bobina, string pdf)
        {
            var m = LerAlterado(
                "<IBSCBSTot>", "<ISTot><vIS>2.00</vIS></ISTot><IBSCBSTot>",
                "</IBSCBSTot>", "<gMono><vIBSMono>3.10</vIBSMono><vCBSMono>4.20</vCBSMono><vIBSMonoReten>0.50</vIBSMonoReten><vCBSMonoReten>0.70</vCBSMonoReten><vIBSMonoRet>0.00</vIBSMonoRet><vCBSMonoRet>0.00</vCBSMonoRet></gMono></IBSCBSTot>");
            m.LarguraBobina = bobina;

            Assert.AreEqual(2.00, m.CalculoImposto.ValorImpostoSeletivo);
            Assert.AreEqual(3.10, m.CalculoImposto.ValorIbsMonofasico);
            Gerar(m, pdf);
        }

        #endregion

        [TestMethod]
        public void NFe_Modelo55_NaoEhAceita()
        {
            Assert.ThrowsException<NotSupportedException>(() => DanfceViewModelCreator.CriarDeArquivoXml(Path.Combine("Xml", "NFe", "v4.00", "v4_ReformaTributaria.xml")));
        }

        [TestMethod]
        public void NFCe_NaoEhAceitaPeloDanfe()
        {
            Assert.ThrowsException<NotSupportedException>(() => DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputDirectory, "nfce_autorizada.xml")));
        }
    }
}
