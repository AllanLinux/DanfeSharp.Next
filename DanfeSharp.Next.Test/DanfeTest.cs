using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Drawing;
using System.IO;
using System.Linq;

namespace DanfeSharp.Next.Test
{
    [TestClass]
    public class DanfeTest
    {             

        [TestMethod]
        public void RetratoReformaTributariaComMonofasia()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Retrato;
            var m = model.CalculoImposto;
            m.ValorCbs = FabricaFake.v;
            m.ValorIbsUf = FabricaFake.v;
            m.ValorIbsMunicipio = FabricaFake.v;
            m.ValorImpostoSeletivo = FabricaFake.v;
            m.ValorIbsMonofasico = FabricaFake.v;
            m.ValorCbsMonofasica = FabricaFake.v;
            m.ValorIbsMonofasicoRetencao = FabricaFake.v;
            m.ValorCbsMonofasicaRetencao = FabricaFake.v;
            Assert.IsTrue(model.UsarLeiauteReformaTributaria);

            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void RetratoSemIcmsInterestadual()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Retrato;
            model.ExibirIcmsInterestadual = false;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void PaisagemSemIcmsInterestadual()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Paisagem;
            // No leiaute da NT 2026.010 os quadros deste modelo (10 duplicatas, ISSQN, transporte) não cabem em paisagem; ver Paisagem_LeiauteNt_QuadrosNaoCabem.
            model.ExibirLeiauteReformaTributaria = false;
            model.ExibirIcmsInterestadual = false;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }       

        [TestMethod]
        public void Paisagem_2Canhotos()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Paisagem;
            // No leiaute da NT 2026.010 os quadros deste modelo (10 duplicatas, ISSQN, transporte) não cabem em paisagem; ver Paisagem_LeiauteNt_QuadrosNaoCabem.
            model.ExibirLeiauteReformaTributaria = false;
            model.QuantidadeCanhotos = 2;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void Retrato_2Canhotos()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Retrato;
            model.QuantidadeCanhotos = 2;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void Paisagem_SemCanhoto()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Paisagem;
            // No leiaute da NT 2026.010 os quadros deste modelo (10 duplicatas, ISSQN, transporte) não cabem em paisagem; ver Paisagem_LeiauteNt_QuadrosNaoCabem.
            model.ExibirLeiauteReformaTributaria = false;
            model.QuantidadeCanhotos = 0;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void Retrato_SemCanhoto()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Retrato;
            model.QuantidadeCanhotos = 0;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void Contingencia_SVC_AN()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.TipoEmissao = Esquemas.NFe.FormaEmissao.ContingenciaSVCAN;
            model.ContingenciaDataHora = DateTime.Now;
            model.ContingenciaJustificativa = "Aqui vai o motivo da contingência";
            model.Orientacao = Orientacao.Retrato;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void Contingencia_SVC_RS()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.TipoEmissao = Esquemas.NFe.FormaEmissao.ContingenciaSVCRS;
            model.ContingenciaDataHora = DateTime.Now;
            model.ContingenciaJustificativa = "Aqui vai o motivo da contingência";
            model.Orientacao = Orientacao.Retrato;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void Retrato()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Retrato;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);       
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void OpcaoPreferirEmitenteNomeFantasia_False()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Retrato;
            model.PreferirEmitenteNomeFantasia = false;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void Paisagem_LeiauteNt_QuadrosNaoCabem()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Paisagem;
            var d = new DanfeSharp.Next.Danfe(model);
            var e = Assert.ThrowsException<InvalidOperationException>(() => d.Gerar());
            StringAssert.Contains(e.Message, "A NF-e tem 10 duplicatas");
        }

        [TestMethod]
        public void Paisagem()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.Orientacao = Orientacao.Paisagem;
            // No leiaute da NT 2026.010 os quadros deste modelo (10 duplicatas, ISSQN, transporte) não cabem em paisagem; ver Paisagem_LeiauteNt_QuadrosNaoCabem.
            model.ExibirLeiauteReformaTributaria = false;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void RetratoHomologacao()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.TipoAmbiente = 2;
            model.Orientacao = Orientacao.Retrato;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void PaisagemHomologacao()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.TipoAmbiente = 2;
            model.Orientacao = Orientacao.Paisagem;
            // No leiaute da NT 2026.010 os quadros deste modelo (10 duplicatas, ISSQN, transporte) não cabem em paisagem; ver Paisagem_LeiauteNt_QuadrosNaoCabem.
            model.ExibirLeiauteReformaTributaria = false;
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void ComBlocoLocalEntrega()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.LocalEntrega = FabricaFake.LocalEntregaRetiradaFake();
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

        [TestMethod]
        public void ComBlocoLocalRetirada()
        {
            var model = FabricaFake.DanfeViewModel_1();
            model.LocalRetirada = FabricaFake.LocalEntregaRetiradaFake();
            DanfeSharp.Next.Danfe d = new DanfeSharp.Next.Danfe(model);
            d.Gerar();
            d.SalvarTestPdf();
        }

    }
}
