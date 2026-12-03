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
    /// Ajustes do DANFE aos modelos de referência da NT 2026.010 (DANFE Reforma Tributária).
    /// </summary>
    [TestClass]
    public class DanfeNt2026010Tests
    {
        private static readonly string OutputDirectory = Path.Combine("Output", "Nt2026010");
        private static readonly string XmlDir = Path.Combine("Xml", "NFe", "v4.00");

        private const string QrCodeExemplo = "https://www.fazenda.sp.gov.br/nfe/qrcode?p=35260200623904000335550010082342221918982925|2|1|1|ABCDEF";

        public DanfeNt2026010Tests()
        {
            Directory.CreateDirectory(OutputDirectory);
        }

        private static DanfeViewModel Ler(string arquivo) => DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine(XmlDir, arquivo));

        private static void Gerar(DanfeViewModel model, string nome)
        {
            using (var danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(Path.Combine(OutputDirectory, nome + ".pdf"));
            }
        }

        private static Estilo CriarEstilo() => new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico());

        [TestMethod]
        public void SemIbsCbs_NotaAntiga_UsaNovoLeiaute()
        {
            // Nota de 2018, sem IBS, CBS e IS: o novo leiaute é o padrão para qualquer nota.
            var model = Ler("v4_ComLocalEntrega.xml");

            Assert.IsTrue(model.UsarLeiauteReformaTributaria);
            Gerar(model, "SemIbsCbs_NotaAntiga");
        }

        [TestMethod]
        public void OpcaoForcaLeiauteAnterior()
        {
            var model = Ler("v4_ReformaTributaria.xml");
            model.ExibirLeiauteReformaTributaria = false;

            Assert.IsFalse(model.UsarLeiauteReformaTributaria);
            Gerar(model, "ComIbsCbs_LeiauteAnterior");
        }

        [TestMethod]
        public void TabelaProdutos_SemColunaCodigo_CodigoNaDescricao()
        {
            var model = Ler("v4_ReformaTributaria.xml");
            var tabela = new TabelaProdutosServicos(model, CriarEstilo()).Tabela;

            Assert.IsFalse(tabela.Colunas.Any(c => c.Cabecalho.Contains("CÓDIGO")), "A coluna do código não existe nos modelos da NT.");
            Assert.AreEqual("DESCRIÇÃO DO PRODUTO / SERVIÇO", tabela.Colunas[0].Cabecalho[0]);

            var produto = model.Produtos[0];
            StringAssert.Contains(tabela.Linhas[0][0], "Cód. " + produto.Codigo.Trim());
        }

        [TestMethod]
        public void QrCode_LidoDoXml_EDesenhado()
        {
            var xml = File.ReadAllText(Path.Combine(XmlDir, "v4_ReformaTributaria.xml"));
            xml = xml.Replace("</infNFe>", $"</infNFe><infNFeSupl><qrCode><![CDATA[{QrCodeExemplo}]]></qrCode><urlChave>www.fazenda.sp.gov.br/nfe/consulta</urlChave></infNFeSupl>");

            var model = DanfeViewModelCreator.CriarDeStringXml(xml);

            Assert.AreEqual(QrCodeExemplo, model.QrCode);
            Assert.IsTrue(model.UsarQrCode);
            Gerar(model, "QrCode_Retrato");

            var paisagem = DanfeViewModelCreator.CriarDeStringXml(xml);
            paisagem.Orientacao = Orientacao.Paisagem;
            Gerar(paisagem, "QrCode_Paisagem");
        }

        [TestMethod]
        public void QrCode_AusenteOuDesligado_NaoEDesenhado()
        {
            var model = Ler("v4_ReformaTributaria.xml");
            Assert.IsNull(model.QrCode);
            Assert.IsFalse(model.UsarQrCode);

            model.QrCode = QrCodeExemplo;
            model.ExibirQrCode = false;
            Assert.IsFalse(model.UsarQrCode);
        }

        [TestMethod]
        public void Transportador_SemOcorrenciaDeTransporte_SemDados()
        {
            var t = new TransportadoraViewModel { ModalidadeFrete = 9 };
            Assert.IsFalse(t.PossuiDadosTransporte);

            t.PesoBruto = 10;
            Assert.IsTrue(t.PossuiDadosTransporte);

            Assert.IsTrue(new TransportadoraViewModel { ModalidadeFrete = 0 }.PossuiDadosTransporte);
        }

        [TestMethod]
        public void FonteArial_RetratoEPaisagem()
        {
            var model = Ler("v4_ReformaTributaria.xml");
            model.UsarFonteArial = true;
            Gerar(model, "Arial_Retrato");

            var paisagem = Ler("v4_ReformaTributaria.xml");
            paisagem.UsarFonteArial = true;
            paisagem.Orientacao = Orientacao.Paisagem;
            Gerar(paisagem, "Arial_Paisagem");
        }

        [TestMethod]
        public void RotulosDosModelosDaNt()
        {
            var model = Ler("v4_ReformaTributaria.xml");

            StringAssert.StartsWith(model.TextoRecebimento, "RECEBEMOS DE ");
            StringAssert.EndsWith(model.TextoRecebimento, "INDICADA AO LADO");
            StringAssert.StartsWith(model.TextoNumeroNf, "Nº ");
            Assert.AreEqual("SÉRIE 001", model.TextoSerieNf);
            Assert.AreEqual("0 - Remetente", new TransportadoraViewModel { ModalidadeFrete = 0 }.ModalidadeFreteCurta);
        }

        [TestMethod]
        public void TabelaProdutos_TributosComRotuloEValor()
        {
            var model = Ler("v4_ReformaTributaria.xml");
            var tabela = new TabelaProdutosServicos(model, CriarEstilo()).Tabela;

            Assert.IsTrue(tabela.Colunas.Skip(tabela.Colunas.Count - 3).All(c => c.RotuloValor));

            // Item 1: sem IPI, a posição do IPI fica vazia, para os valores continuarem alinhados em colunas.
            var aliquotas = tabela.Linhas[0][tabela.Colunas.Count - 2].Split('\n');
            Assert.AreEqual("IBS UF\t0,10%" + CelulaRotuloValor.SeparadorPares, aliquotas[1]);

            // O rótulo "IBS / CBS" da base não se confunde com o separador dos pares.
            var bases = tabela.Linhas[0][tabela.Colunas.Count - 3].Split('\n');
            Assert.AreEqual("IBS / CBS\t1.000,00", bases[1]);
        }

        [TestMethod]
        public void Duplicatas_TresPorLinha_CamposLadoALado()
        {
            var model = Ler("v4_ReformaTributaria.xml");
            model.Duplicatas = Enumerable.Range(1, 7).Select(i => new DuplicataViewModel
            {
                Numero = i.ToString("000"),
                Vecimento = new DateTime(2027, i, 10),
                Valor = 100 * i
            }).ToList();

            var bloco = new BlocoDuplicataFatura(model, CriarEstilo());

            Assert.AreEqual("Fatura / Duplicatas", bloco.Cabecalho);
            // Título e 3 linhas (3 + 3 + 1 duplicatas).
            Assert.AreEqual(4, bloco.MainVerticalStack.Drawables.Count);

            Gerar(model, "Duplicatas_7");
        }

        [TestMethod]
        public void Transportador_SemDados_NovoLeiaute_GeraSemQuadro()
        {
            var model = Ler("v4_ReformaTributaria.xml");
            model.Transportadora = new TransportadoraViewModel { ModalidadeFrete = 9 };

            Gerar(model, "SemTransportador");
        }
    }
}
