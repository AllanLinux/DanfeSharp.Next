using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DanfeSharp.Next.Test
{
    [TestClass]
    public class DanfeXmlTests
    {
        public readonly string OutputDirectory = Path.Combine("Output", "DeXml");
        public readonly string InputXmlDirectoryPrefix = Path.Combine("Xml", "NFe");

        public DanfeXmlTests()
        {
            if (!Directory.Exists(OutputDirectory))
                Directory.CreateDirectory(OutputDirectory);
        }

        public void TestXml(String xmlPath)
        {
            var outPdfFilePath = Path.Combine(OutputDirectory, Path.GetFileNameWithoutExtension(xmlPath) + ".pdf");
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, xmlPath));
            using (Danfe danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(outPdfFilePath);
            }
        }

        [TestMethod]
        public void v1() => TestXml("v1.00/v1.xml");

        [TestMethod]
        public void v2_Retrato() => TestXml("v2.00/v2_Retrato.xml");

        [TestMethod]
        public void v3_10_Retrato() => TestXml("v3.10/v3.10_Retrato.xml");

        [TestMethod]
        public void v4_ComLocalEntrega() => TestXml("v4.00/v4_ComLocalEntrega.xml");

        [TestMethod]
        public void v4_ComLocalRetirada() => TestXml("v4.00/v4_ComLocalRetirada.xml");

        [TestMethod]
        public void v4_ComDesconto() => TestXml("v4.00/v4_ComDesconto.xml");

        [TestMethod]
        public void v4_ComDesconto_Paisagem()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComDesconto.xml"));
            model.Orientacao = Orientacao.Paisagem;
            using (Danfe danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(Path.Combine(OutputDirectory, "v4_ComDesconto_Paisagem.pdf"));
            }
        }

        [TestMethod]
        public void v4_ComDesconto_LeValoresDoItem()
        {
            var produto = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComDesconto.xml")).Produtos[0];

            Assert.AreEqual(44.95, produto.ValorDesconto);
            Assert.IsNull(produto.BaseIcmsSt, "Sem a tag no XML, o campo fica vazio, não 0,00.");
            Assert.IsNull(produto.ValorIcmsSt, "Sem a tag no XML, o campo fica vazio, não 0,00.");
        }

        [TestMethod]
        public void v4_ComIcmsSt_ExibeAsColunas()
        {
            var xml = File.ReadAllText(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComDesconto.xml"))
                .Replace("</orig>", "</orig><vBCST>500.00</vBCST><vICMSST>90.00</vICMSST>");

            foreach (var orientacao in new[] { Orientacao.Retrato, Orientacao.Paisagem })
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml)))
                {
                    var model = DanfeViewModelCreator.CriarDeArquivoXml(stream);
                    model.Orientacao = orientacao;

                    Assert.AreEqual(500, model.Produtos[0].BaseIcmsSt);
                    Assert.AreEqual(90, model.Produtos[0].ValorIcmsSt);

                    using (Danfe danfe = new Danfe(model))
                    {
                        danfe.Gerar();
                        danfe.Salvar(Path.Combine(OutputDirectory, $"v4_ComIcmsSt_{orientacao}.pdf"));
                    }
                }
            }
        }

        [TestMethod]
        public void v4_ComCreditosPersonalizados()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComDesconto.xml"));
            using (Danfe danfe = new Danfe(model))
            {
                danfe.DefinirCreditos("Impresso com MeuSistema");
                danfe.Gerar();
                danfe.Salvar(Path.Combine(OutputDirectory, "v4_ComCreditos.pdf"));
            }
        }

        [TestMethod]
        public void v4_ReformaTributaria() => TestXml("v4.00/v4_ReformaTributaria.xml");

        [TestMethod]
        public void v4_ReformaTributaria_Paisagem()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ReformaTributaria.xml"));
            model.Orientacao = Orientacao.Paisagem;

            using (Danfe danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(Path.Combine(OutputDirectory, "v4_ReformaTributaria_Paisagem.pdf"));
            }
        }

        [TestMethod]
        public void v4_ReformaTributaria_Totais()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ReformaTributaria.xml"));
            var m = model.CalculoImposto;

            Assert.IsTrue(model.UsarLeiauteReformaTributaria);
            Assert.AreEqual(1700.00, m.BaseCalculoIbsCbs);
            Assert.AreEqual(12.60, m.ValorCbs);
            Assert.AreEqual(1.40, m.ValorIbsUf);
            Assert.AreEqual(0.00, m.ValorIbsMunicipio);
            Assert.AreEqual(1.40, m.ValorIbs);
            Assert.AreEqual(20.00, m.ValorImpostoSeletivo);
            Assert.AreEqual(1754.00, m.ValorTotalNotaComIbsCbsIs);
            Assert.IsFalse(m.PossuiMonofasiaIbsCbs);
        }

        [TestMethod]
        public void v4_ReformaTributaria_Itens()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ReformaTributaria.xml"));

            var p1 = model.Produtos[0];
            Assert.AreEqual("000", p1.CstIbsCbs);
            Assert.AreEqual("000001", p1.ClassificacaoTributaria);
            Assert.AreEqual(1000.00, p1.BaseIbsCbs);
            Assert.AreEqual(0.10, p1.AliquotaIbsUf);
            Assert.AreEqual(1.00, p1.ValorIbsUf);
            Assert.AreEqual(0.90, p1.AliquotaCbs);
            Assert.AreEqual(9.00, p1.ValorCbs);
            Assert.IsNull(p1.ValorIs);

            // Com gRed informado, a alíquota impressa é a efetiva (NT 2026.010 item 4.3).
            var p2 = model.Produtos[1];
            Assert.AreEqual(0.04, p2.AliquotaIbsUf);
            Assert.AreEqual(0.00, p2.AliquotaIbsMunicipio);
            Assert.AreEqual(0.36, p2.AliquotaCbs);

            var p3 = model.Produtos[2];
            Assert.AreEqual(200.00, p3.BaseIs);
            Assert.AreEqual(10.00, p3.AliquotaIs);
            Assert.AreEqual(20.00, p3.ValorIs);
            Assert.AreEqual(200.00, p3.BaseIpi);
        }

        [TestMethod]
        public void v4_ReformaTributaria_IcmsCompleto() => TestXml("v4.00/v4_ReformaTributaria_IcmsCompleto.xml");

        [TestMethod]
        public void v4_ReformaTributaria_IcmsCompleto_Totais()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ReformaTributaria_IcmsCompleto.xml"));
            var m = model.CalculoImposto;

            Assert.AreEqual(34.00, m.ValorFcp);
            Assert.AreEqual(6.00, m.ValorFcpSt);
            Assert.AreEqual(150.00, m.QuantidadeBaseIcmsMonofasico);
            Assert.AreEqual(187.50, m.ValorIcmsMonofasico);
            Assert.AreEqual(80.00, m.QuantidadeBaseIcmsMonofasicoRetencao);
            Assert.AreEqual(100.00, m.ValorIcmsMonofasicoRetencao);
            Assert.IsTrue(m.ExibirFcpDifal);
            Assert.IsTrue(m.ExibirIcmsMonofasico);

            // gMono informado, mas zerado: não se aplica à operação e não é exibido.
            Assert.IsTrue(m.PossuiMonofasiaIbsCbs);
            Assert.IsFalse(m.ExibirMonofasiaIbsCbs);

            // PIS, COFINS e II não têm campo nos quadros da NT 2026.010 e vão para Dados Adicionais.
            var texto = model.TextoAdicional();
            StringAssert.Contains(texto, "Valor do PIS");
            StringAssert.Contains(texto, "Valor da COFINS");
            StringAssert.Contains(texto, "Valor do II");
        }

        [TestMethod]
        public void v4_ReformaTributaria_SemFcpEMonofasico_OcultaLinhasFacultativas()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ReformaTributaria.xml"));

            Assert.IsFalse(model.CalculoImposto.ExibirFcpDifal);
            Assert.IsFalse(model.CalculoImposto.ExibirIcmsMonofasico);
        }

        [TestMethod]
        public void v4_SemReformaTributaria_LeiauteAnteriorPorOpcao()
        {
            var model = DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComLocalEntrega.xml"));
            Assert.IsTrue(model.UsarLeiauteReformaTributaria, "O novo leiaute é o padrão, mesmo sem IBS, CBS e IS.");

            model.ExibirLeiauteReformaTributaria = false;
            Assert.IsFalse(model.UsarLeiauteReformaTributaria);

            using (Danfe danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(Path.Combine(OutputDirectory, "v4_ComLocalEntrega_LeiauteAnterior.pdf"));
            }
        }

        private String XmlSemProtocolo()
        {
            var xml = File.ReadAllText(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComDesconto.xml"));
            var inicio = xml.IndexOf("<protNFe", StringComparison.Ordinal);
            var fim = xml.IndexOf("</protNFe>", StringComparison.Ordinal) + "</protNFe>".Length;
            return xml.Remove(inicio, fim - inicio);
        }

        [TestMethod]
        public void SemProtocolo_ErroClaroEmVezDeNullReference()
        {
            // MOC 7.0 Anexo II, item 3.9.1: na emissão normal o DANFE só é impresso após a autorização de uso.
            var e = Assert.ThrowsException<ArgumentException>(() => DanfeViewModelCreator.CriarDeStringXml(XmlSemProtocolo()));
            StringAssert.Contains(e.Message, "protNFe");
        }

        [TestMethod]
        public void SemNamespaceDaNFe_ErroClaroEmVezDeNullReference()
        {
            var xml = "<nfeProc xmlns=\"http://www.portalfiscal.inf.br/nfe\" versao=\"4.00\"><NFe xmlns=\"\"><infNFe Id=\"NFe1\" versao=\"4.00\" /></NFe></nfeProc>";
            var e = Assert.ThrowsException<ArgumentException>(() => DanfeViewModelCreator.CriarDeStringXml(xml));
            StringAssert.Contains(e.Message, "infNFe");
        }

        [TestMethod]
        public void IdSemPrefixoNFe_ChaveInteira()
        {
            // Antes a leitura cortava 3 caracteres do Id mesmo sem o prefixo "NFe", gerando uma chave errada.
            const string chave = "52261011222333000181550010000011161480416747";
            var xml = File.ReadAllText(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComDesconto.xml")).Replace("Id=\"NFe" + chave + "\"", "Id=\"" + chave + "\"");
            Assert.AreEqual(chave, DanfeViewModelCreator.CriarDeStringXml(xml).ChaveAcesso);
        }

        [TestMethod]
        public void IdInvalido_ErroClaro()
        {
            const string chave = "52261011222333000181550010000011161480416747";
            var xml = File.ReadAllText(Path.Combine(InputXmlDirectoryPrefix, "v4.00/v4_ComDesconto.xml")).Replace("Id=\"NFe" + chave + "\"", "Id=\"\"");
            var e = Assert.ThrowsException<ArgumentException>(() => DanfeViewModelCreator.CriarDeStringXml(xml));
            StringAssert.Contains(e.Message, "Id");
        }

        [TestMethod]
        public void IdentificacaoEmitente_NomeLongoQuebraSemReduzirFonte()
        {
            // MOC 7.0 Anexo II, item 3.7.6: razão social com no mínimo 12 pt; a linha longa quebra em vez de encolher.
            var estilo = new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico());
            var fonte = estilo.CriarFonteNegrito(12);
            const float largura = 70F;

            var linhas = IdentificacaoEmitente.QuebrarLinha("GARRA IND. MOV. E ACES. EM METAL EIRELI - ME", fonte, largura);

            Assert.IsTrue(linhas.Count > 1);
            Assert.AreEqual("GARRA IND. MOV. E ACES. EM METAL EIRELI - ME", String.Join(" ", linhas));
            Assert.IsTrue(linhas.All(l => fonte.MedirLarguraTexto(l) <= largura));
        }

        [TestMethod]
        public void IdentificacaoEmitente_TextoQueNaoCabe_ReduzComQuebraSemSobrepor()
        {
            // Campos no tamanho máximo: antes, as linhas iam para o TextStack sem quebra, saíam do quadro e se sobrepunham.
            var estilo = new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico());
            var x = new string('X', 20);
            var linhas = new[]
            {
                Tuple.Create($"RAZAO SOCIAL {x} {x} {x}", estilo.CriarFonteNegrito(12)),
                Tuple.Create($"RUA {x} {x}, 999 {x} {x} - BAIRRO {x}", estilo.CriarFonteNegrito(8)),
                Tuple.Create($"MUNICIPIO {x} {x} - SC Fone: 47999999999", estilo.CriarFonteNegrito(8)),
                Tuple.Create("CEP: 89801-000", estilo.CriarFonteNegrito(8))
            };
            const float largura = 70F, altura = 22F;

            var ajustadas = IdentificacaoEmitente.AjustarLinhas(linhas, largura, altura);

            Assert.IsTrue(ajustadas.Sum(l => l.Item2.AlturaLinha) <= altura, "Cabe na altura do quadro.");
            Assert.IsTrue(ajustadas.All(l => l.Item2.MedirLarguraTexto(l.Item1) <= largura), "Cada linha cabe na largura.");
            Assert.AreEqual(1.5F, ajustadas[0].Item2.Tamanho / ajustadas.Last().Item2.Tamanho, 0.01F, "Mantém a proporção 12:8.");
            Assert.AreEqual(String.Join(" ", linhas.Select(l => l.Item1)), String.Join(" ", ajustadas.Select(l => l.Item1)));
        }
    }
}
