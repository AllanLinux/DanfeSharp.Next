using System.IO;
using System.Linq;
using DanfeSharp.Next.Blocos;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// NF-e com vários grupos vol (até 5000 no schema). Cada grupo é impresso como está no XML, sem somar nem resumir
    /// (NT 2026.010, item 4.4: não imprimir informação inexistente no XML): um por linha no quadro do transportador,
    /// até <see cref="TransportadoraViewModel.LinhasVolumesNoQuadro"/>, e os demais nas informações complementares.
    /// </summary>
    [TestClass]
    public class DanfeVolumesTests
    {
        private static DanfeViewModel Ler() =>
            DanfeViewModelCreator.CriarDeArquivoXml(Path.Combine("Xml", "NFe", "v4.00", "v4_VariosVolumes.xml"));

        [TestMethod]
        public void Creator_TodosOsGruposVol()
        {
            var t = Ler().Transportadora;

            Assert.AreEqual(10, t.QuantidadeVolumes);
            Assert.AreEqual("CAIXA", t.Especie);
            Assert.AreEqual(7, t.VolumesAdicionais.Count);
            Assert.AreEqual("FARDO", t.VolumesAdicionais[0].Especie);
            Assert.AreEqual("11-15", t.VolumesAdicionais[0].Numeracao);
            Assert.AreEqual(42.8, t.VolumesAdicionais[0].PesoBruto);
            Assert.AreEqual("ENGRADADO", t.VolumesAdicionais[6].Especie);
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Quadro_UmaLinhaPorVolume_AteOLimite(bool leiauteNt)
        {
            var model = Ler();
            model.ExibirLeiauteReformaTributaria = leiauteNt;
            var bloco = new BlocoTransportador(model, EstiloTeste());

            var linhas = bloco.MainVerticalStack.Drawables.OfType<Elementos.LinhaCampos>().ToList();
            // Razão social, endereço e 5 linhas de volumes.
            Assert.AreEqual(2 + TransportadoraViewModel.LinhasVolumesNoQuadro, linhas.Count);

            var especies = linhas.Skip(2).Select(l => ((Campo)l.Elementos[1]).Conteudo).ToArray();
            CollectionAssert.AreEqual(new[] { "CAIXA", "FARDO", "PALETE", "ENVELOPE", "SACO" }, especies);

            // Só a primeira linha de volumes tem rótulos; as demais ficam mais baixas.
            Assert.AreEqual("Espécie", ((Campo)linhas[2].Elementos[1]).Cabecalho);
            Assert.IsNull(((Campo)linhas[3].Elementos[1]).Cabecalho);
            Assert.IsTrue(linhas[3].Height < linhas[2].Height);
        }

        [TestMethod]
        public void Excedentes_NasInformacoesComplementares_ComoNoXml()
        {
            var texto = Ler().TextoAdicional();

            StringAssert.Contains(texto, "Volume 6: Quantidade 4, Espécie TAMBOR, Marca QUIMEX, Numeração T1-T4, Peso Bruto 840,000 kg, Peso Líquido 800,000 kg");
            StringAssert.Contains(texto, "Volume 8: Quantidade 1, Espécie ENGRADADO");
            Assert.IsFalse(texto.Contains("Volume 5"), "Os 5 primeiros ficam no quadro.");
            Assert.IsFalse(texto.Contains("VARIAS"), "Nada é resumido.");
        }

        [TestMethod]
        public void UmVolume_SemLinhasExtrasNemTexto()
        {
            var model = Ler();
            model.Transportadora.VolumesAdicionais.Clear();

            var bloco = new BlocoTransportador(model, EstiloTeste());
            Assert.AreEqual(3, bloco.MainVerticalStack.Drawables.OfType<Elementos.LinhaCampos>().Count());
            Assert.IsFalse(model.TextoAdicional().Contains("Volume "));
        }

        [TestMethod]
        public void SoVolumesAdicionais_ContaComoDadosDeTransporte()
        {
            var t = new TransportadoraViewModel { ModalidadeFrete = 9 };
            Assert.IsFalse(t.PossuiDadosTransporte);

            t.VolumesAdicionais.Add(new VolumeViewModel { Especie = "CAIXA" });
            Assert.IsTrue(t.PossuiDadosTransporte);
        }

        [DataTestMethod]
        [DataRow(true, Orientacao.Retrato)]
        [DataRow(true, Orientacao.Paisagem)]
        [DataRow(false, Orientacao.Retrato)]
        [DataRow(false, Orientacao.Paisagem)]
        public void Gerar_TodosOsLeiautes(bool leiauteNt, Orientacao orientacao)
        {
            var model = Ler();
            model.ExibirLeiauteReformaTributaria = leiauteNt;
            model.Orientacao = orientacao;

            using (var d = new Danfe(model))
            using (var ms = new MemoryStream())
            {
                d.Gerar();
                d.Salvar(ms);
                Assert.IsTrue(ms.Length > 0);
            }
        }

        private static Estilo EstiloTeste() =>
            new Estilo(Graphics.FamiliaFonte.TimesRegular(), Graphics.FamiliaFonte.TimesNegrito(), Graphics.FamiliaFonte.TimesItalico()) { QuebrarConteudoCampos = true };
    }
}
