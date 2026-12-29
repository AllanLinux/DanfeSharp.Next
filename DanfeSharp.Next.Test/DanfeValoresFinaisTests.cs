using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DanfeSharp.Next.Blocos;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// NT 2026.010 v1.10: preço comercial e total da nota (itens 4.8 a 4.11), monofasia por item (4.4) e Imposto Seletivo
    /// por unidade (4.5).
    /// </summary>
    [TestClass]
    public class DanfeValoresFinaisTests
    {
        private static readonly string OutputDirectory = Path.Combine("Output", "Nt2026010v110");

        public DanfeValoresFinaisTests()
        {
            Directory.CreateDirectory(OutputDirectory);
        }

        private static string Xml() => File.ReadAllText(Path.Combine("Xml", "NFe", "v4.00", "v4_ReformaTributaria.xml"));

        /// <summary>Troca só a primeira ocorrência, isto é, a do primeiro item.</summary>
        private static string Trocar(string xml, string padrao, string novo)
        {
            var r = new Regex(padrao, RegexOptions.Singleline);
            Assert.IsTrue(r.IsMatch(xml), padrao);
            return r.Replace(xml, novo.Replace("$", "$$"), 1);
        }

        private static string ComMonofasia(string mono) => Trocar(Xml(), "<gIBSCBS>.*?</gIBSCBS>", "<gIBSCBSMono>" + mono + "</gIBSCBSMono>");

        private static string ComIs(string grupoIs) => Trocar(Xml(), "<IBSCBS>", grupoIs + "<IBSCBS>");

        private static string[][] Item1(DanfeViewModel model)
        {
            var estilo = new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico());
            return new TabelaProdutosServicos(model, estilo).Tabela.Linhas[0].Select(c => c.Split('\n')).ToArray();
        }

        private static void Gerar(DanfeViewModel model, string nome)
        {
            foreach (var o in new[] { Orientacao.Retrato, Orientacao.Paisagem })
            {
                model.Orientacao = o;
                using (var danfe = new Danfe(model))
                {
                    danfe.Gerar();
                    danfe.Salvar(Path.Combine(OutputDirectory, $"{nome}_{o}.pdf"));
                }
            }
        }

        [TestMethod]
        public void TotalDaNota_VNFTot_QuandoInformado()
        {
            var c = DanfeViewModelCreator.CriarDeStringXml(Xml()).CalculoImposto;
            Assert.AreEqual(1720.00, c.ValorTotalNota, 0.001);
            Assert.AreEqual(1754.00, c.ValorFinalNota, 0.001);

            c = DanfeViewModelCreator.CriarDeStringXml(Trocar(Xml(), "<vNFTot>.*?</vNFTot>", "")).CalculoImposto;
            Assert.AreEqual(1720.00, c.ValorFinalNota, 0.001);
        }

        [TestMethod]
        public void ValoresFinais_DoXml()
        {
            var xml = Trocar(Xml(), "<vProd>1000.00</vProd>", "<vProd>1000.00</vProd><vUnComLiq>80.00</vUnComLiq><vProdLiq>800.00</vProdLiq><vUnComFinal>101.00</vUnComFinal><vProdFinal>1010.00</vProdFinal>");
            xml = Trocar(xml, "</vNF>", "</vNF><vProdFinalTot>1765.43</vProdFinalTot><vDescFinalTot>21.00</vDescFinalTot><vFreteFinalTot>22.00</vFreteFinalTot><vSegFinalTot>23.00</vSegFinalTot><vOutroFinalTot>24.00</vOutroFinalTot>");
            var model = DanfeViewModelCreator.CriarDeStringXml(xml);

            var item = Item1(model);
            Assert.AreEqual("101,00", item[3][0]);
            Assert.AreEqual("1.010,00", item[4][0]);

            var c = model.CalculoImposto;
            Assert.AreEqual(1765.43, c.ValorTotalProdutosFinal);
            Assert.AreEqual(21.00, c.DescontoFinal);
            Assert.AreEqual(22.00, c.ValorFreteFinal);
            Assert.AreEqual(23.00, c.ValorSeguroFinal);
            Assert.AreEqual(24.00, c.OutrasDespesasFinal);
            Gerar(model, "ValoresFinais");
        }

        [TestMethod]
        public void ValoresFinais_InformadosPorQuemGera()
        {
            // Enquanto o XML não tem os campos finais, quem gera o DANFE informa o preço praticado em cada item.
            var model = DanfeViewModelCreator.CriarDeStringXml(Xml());
            foreach (var p in model.Produtos)
            {
                p.ValorUnitarioFinal = p.ValorUnitario + 1;
                p.ValorTotalFinal = p.ValorUnitarioFinal * p.Quantidade;
            }

            Assert.AreEqual("101,00", Item1(model)[3][0]);
            Gerar(model, "InformadosPorQuemGera");
        }

        [TestMethod]
        public void SemValoresFinais_ImprimeOsValoresDoXml()
        {
            var item = Item1(DanfeViewModelCreator.CriarDeStringXml(Xml()));
            Assert.AreEqual("100,00", item[3][0]);
            Assert.AreEqual("1.000,00", item[4][0]);
        }

        [TestMethod]
        public void Monofasia_AdRem_SemPercentual()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComMonofasia(
                "<gIBSMonoAdRem><gMonoPadrao><qBCMono>1000.0000</qBCMono><adRemIBS>0.1234</adRemIBS><vIBSMono>123.40</vIBSMono></gMonoPadrao>" +
                "<gMonoReten><qBCMonoReten>300.0000</qBCMonoReten><adRemIBSReten>0.1000</adRemIBSReten><vIBSMonoReten>30.00</vIBSMonoReten></gMonoReten></gIBSMonoAdRem>" +
                "<gCBSMonoAdRem><gMonoPadrao><qBCMono>1000.0000</qBCMono><adRemCBS>0.4321</adRemCBS><vCBSMono>432.10</vCBSMono></gMonoPadrao>" +
                "<gMonoRet><vCBSMonoRet>7.00</vCBSMonoRet></gMonoRet></gCBSMonoAdRem><vTotIBSMonoItem>153.40</vTotIBSMonoItem><vTotCBSMonoItem>432.10</vTotCBSMonoItem>"));

            var item = Item1(model);
            CollectionAssert.AreEqual(new[] { "ICMS\t1.000,00", "IBS / CBS MONO\t1.000", "IBS MONO RETEN\t300" }, item[5]);
            CollectionAssert.AreEqual(new[] { "ICMS\t18,00%", "IBS MONO\tR$ 0,1234", "IBS MONO RETEN\tR$ 0,10", "CBS MONO\tR$ 0,4321" }, item[6]);
            CollectionAssert.AreEqual(new[] { "ICMS\t180,00", "IBS MONO\t123,40", "IBS MONO RETEN\t30,00", "CBS MONO\t432,10", "CBS MONO RET ANT\t7,00" }, item[7]);
            Gerar(model, "MonoAdRem");
        }

        [TestMethod]
        public void Monofasia_AdValorem_ComPercentual()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComMonofasia(
                "<gIBSMonoAdValorem><gMonoPadrao><vBCMono>1000.00</vBCMono><pAliqMonoUF>0.0500</pAliqMonoUF><vIBSMonoUF>0.50</vIBSMonoUF><pAliqMonoMun>0.0500</pAliqMonoMun><vIBSMonoMun>0.50</vIBSMonoMun><vIBSMono>1.00</vIBSMono></gMonoPadrao></gIBSMonoAdValorem>" +
                "<gCBSMonoAdValorem><gMonoPadrao><vBCMono>1000.00</vBCMono><pAliqMonoCBS>10.4000</pAliqMonoCBS><vCBSMono>104.00</vCBSMono></gMonoPadrao></gCBSMonoAdValorem>"));

            var item = Item1(model);
            CollectionAssert.AreEqual(new[] { "ICMS\t1.000,00", "IBS / CBS MONO\t1.000,00" }, item[5]);
            CollectionAssert.AreEqual(new[] { "ICMS\t18,00%", "IBS UF MONO\t0,05%", "IBS MUN MONO\t0,05%", "CBS MONO\t10,40%" }, item[6]);
            CollectionAssert.AreEqual(new[] { "ICMS\t180,00", "IBS UF MONO\t0,50", "IBS MUN MONO\t0,50", "CBS MONO\t104,00" }, item[7]);
            Gerar(model, "MonoAdValorem");
        }

        [TestMethod]
        public void Monofasia_LeiauteAnterior_EParcelasZeradas()
        {
            var item = Item1(DanfeViewModelCreator.CriarDeStringXml(ComMonofasia(
                "<gMonoPadrao><qBCMono>10.0000</qBCMono><adRemIBS>0.2000</adRemIBS><adRemCBS>0.3000</adRemCBS><vIBSMono>2.00</vIBSMono><vCBSMono>3.00</vCBSMono></gMonoPadrao>" +
                "<gMonoReten><qBCMonoReten>0.0000</qBCMonoReten><adRemIBSReten>0.0000</adRemIBSReten><vIBSMonoReten>0.00</vIBSMonoReten><adRemCBSReten>0.0000</adRemCBSReten><vCBSMonoReten>0.00</vCBSMonoReten></gMonoReten>")));

            CollectionAssert.AreEqual(new[] { "ICMS\t180,00", "IBS MONO\t2,00", "CBS MONO\t3,00" }, item[7]);
        }

        [TestMethod]
        public void ImpostoSeletivo_PercentualEPorUnidade()
        {
            var model = DanfeViewModelCreator.CriarDeStringXml(ComIs(
                "<IS><CSTIS>000</CSTIS><cClassTribIS>000001</cClassTribIS><gIS><vBCIS>1000.00</vBCIS><pIS>5.0000</pIS><adRemIS>1.5000</adRemIS><uTrib>20UN</uTrib><qTrib>20.0000</qTrib><vIS>80.00</vIS></gIS></IS>"));

            var item = Item1(model);
            CollectionAssert.Contains(item[5], "IS\t1.000,00");
            CollectionAssert.Contains(item[5], "IS (20UN)\t20");
            Assert.IsTrue(item[6].Any(l => l.EndsWith("IS\t5,00%")));
            CollectionAssert.Contains(item[6], "IS (20UN)\tR$ 1,50");
            Assert.AreEqual(1, item[7].Count(l => l.Contains("IS\t80,00")));
            Gerar(model, "IsPercentualEUnidade");
        }

        [TestMethod]
        public void ImpostoSeletivo_SoPorUnidade_LeiauteAnterior()
        {
            var item = Item1(DanfeViewModelCreator.CriarDeStringXml(ComIs(
                "<IS><CSTIS>000</CSTIS><cClassTribIS>000001</cClassTribIS><vBCIS>0.00</vBCIS><pIS>0.0000</pIS><pISEspec>1.5000</pISEspec><uTrib>LT</uTrib><qTrib>20.0000</qTrib><vIS>30.00</vIS></IS>")));

            Assert.IsFalse(item[5].Any(l => l.StartsWith("IS\t")));
            CollectionAssert.Contains(item[5], "IS (LT)\t20");
            Assert.IsFalse(item[6].Any(l => l.Contains("IS\t")));
            CollectionAssert.Contains(item[6], "IS (LT)\tR$ 1,50");
            Assert.IsTrue(item[7].Any(l => l.EndsWith("IS\t30,00")));
        }
    }
}
