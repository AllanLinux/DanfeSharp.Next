using System;
using System.IO;
using System.Xml;
using DanfeSharp.Next.NFSe;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    [TestClass]
    public class DanfseTests
    {
        public readonly string OutputDirectory = Path.Combine("Output", "NFSe");
        public readonly string InputDirectory = Path.Combine("Xml", "NFSe");

        public DanfseTests()
        {
            if (!Directory.Exists(OutputDirectory))
                Directory.CreateDirectory(OutputDirectory);
        }

        private DanfseViewModel Ler(string arquivo) => DanfseViewModelCreator.CriarDeArquivoXml(Path.Combine(InputDirectory, arquivo));

        private int Gerar(DanfseViewModel model, string nomePdf, bool comLogo = false)
        {
            using (var danfse = new Danfse(model))
            {
                if (comLogo) danfse.AdicionarLogoImagem(Path.Combine("Logos", "JPG", "Horizontal.jpg"));
                danfse.Gerar();
                int folhas = danfse.PdfDocument.PageCount;
                danfse.Salvar(Path.Combine(OutputDirectory, nomePdf));
                return folhas;
            }
        }

        [TestMethod]
        public void IbsCbs() => Assert.AreEqual(1, Gerar(Ler("nfse_ibscbs.xml"), "nfse_ibscbs.pdf"));

        [TestMethod]
        public void Imune() => Assert.AreEqual(1, Gerar(Ler("nfse_imune.xml"), "nfse_imune.pdf", true));

        [TestMethod]
        public void Homologacao() => Assert.AreEqual(1, Gerar(Ler("nfse_homologacao.xml"), "nfse_homologacao.pdf"));

        [TestMethod]
        public void LogotipoNfsePadrao()
        {
            using (var danfse = new Danfse(Ler("nfse_ibscbs.xml")))
            {
                Assert.IsNotNull(danfse.Logo);
                Assert.AreEqual(540, danfse.Logo.PixelWidth);
                Assert.AreEqual(107, danfse.Logo.PixelHeight);
            }
        }

        [TestMethod]
        public void IbsCbs_Modelo()
        {
            var m = Ler("nfse_ibscbs.xml");

            Assert.AreEqual("33045572212345678000195000000001238226091234567890", m.ChaveAcesso);
            Assert.AreEqual("12382", m.Numero);
            Assert.AreEqual(new DateTime(2026, 9, 1), m.Competencia);
            Assert.AreEqual(new DateTime(2026, 9, 1, 16, 28, 48), m.DataHoraEmissao);
            Assert.AreEqual("201702", m.NumeroDps);
            Assert.AreEqual("Prestador", m.Emitente);
            Assert.AreEqual("NFS-e Gerada", m.Situacao);
            Assert.AreEqual("NFS-e regular", m.Finalidade);
            Assert.AreEqual("Rio de Janeiro - RJ", m.MunicipioEmissor);
            Assert.AreEqual("https://www.nfse.gov.br/ConsultaPublica/?tpc=1&chave=" + m.ChaveAcesso, m.QrCode);

            Assert.AreEqual("12.345.678/0001-95", m.Prestador.Documento);
            Assert.AreEqual("ENERGIA EXEMPLO S A", m.Prestador.Nome);
            Assert.AreEqual("Rio de Janeiro / RJ", m.Prestador.Municipio);
            Assert.AreEqual("3304557 / 20.080-002", m.Prestador.CodigoIbgeCep);
            Assert.AreEqual("AVENIDA EXEMPLO, 168, CENTRO", m.Prestador.Endereco);
            Assert.AreEqual("Não optante", m.Prestador.SimplesNacional);
            Assert.IsNull(m.Prestador.Telefone);

            Assert.AreEqual("Rio de Janeiro / RJ", m.Tomador.Municipio);
            Assert.AreEqual("3304557 / 23.075-570", m.Tomador.CodigoIbgeCep);
            Assert.IsNull(m.Destinatario);
            Assert.IsNull(m.Intermediario);

            Assert.AreEqual("03.04.03 / -", m.CodigoTributacao);
            Assert.AreEqual("1.1001.12.10", m.CodigoNbs);
            Assert.AreEqual("Volta Redonda / RJ / -", m.LocalPrestacao);

            Assert.AreEqual("Operação Tributável", m.TipoTributacaoIssqn);
            Assert.AreEqual("Volta Redonda / RJ / -", m.MunicipioIncidenciaIssqn);
            Assert.AreEqual(185.40, m.BaseCalculoIssqn);
            Assert.AreEqual(5.00, m.AliquotaIssqn);
            Assert.AreEqual("Não Retido", m.RetencaoIssqn);
            Assert.AreEqual(9.27, m.ValorIssqn);

            Assert.AreEqual(3.06, m.Pis);
            Assert.AreEqual(14.09, m.Cofins);
            Assert.AreEqual("0 - PIS/COFINS/CSLL Não Retidos", m.DescricaoContribuicoesSociaisRetidas);

            Assert.AreEqual("200 / 200027", m.CstClassificacaoTributaria);
            Assert.AreEqual("020201 / 3306305 / Volta Redonda / RJ", m.IndicadorOperacaoIncidencia);
            Assert.AreEqual(26.42, m.ExclusoesReducoesBaseCalculo);
            Assert.AreEqual(158.98, m.BaseCalculoIbsCbs);
            Assert.AreEqual(70.00, m.ReducaoAliquotaCbs);
            Assert.AreEqual(0.03, m.AliquotaEfetivaIbsUf);
            Assert.AreEqual(0.05, m.ValorIbsUf);
            Assert.AreEqual(0.27, m.AliquotaEfetivaCbs);
            Assert.AreEqual(0.43, m.ValorCbs);
            Assert.AreEqual(0.48, m.TotalIbsCbs);

            Assert.AreEqual(185.40, m.ValorServico);
            Assert.AreEqual(185.40, m.ValorLiquido);
            Assert.AreEqual(185.40, m.ValorLiquidoComIbsCbs);
            StringAssert.Contains(m.InformacoesComplementares, "Federais: R$ 17,15; Estaduais: R$ 0,00; Municipais: R$ 9,27");
        }

        [TestMethod]
        public void Imune_Modelo()
        {
            var m = Ler("nfse_imune.xml");

            Assert.AreEqual("Não Incidência", m.TipoTributacaoIssqn);
            Assert.IsNull(m.MunicipioIncidenciaIssqn);
            Assert.IsNull(m.BaseCalculoIssqn);
            Assert.AreEqual("(21) 4000-4000", m.Prestador.Telefone);
            Assert.AreEqual("São Paulo / SP", m.Tomador.Municipio);
            Assert.AreEqual("12345678", m.Tomador.InscricaoMunicipal);
            Assert.AreEqual("17.25.01 / -", m.CodigoTributacao);
            Assert.AreEqual("410 / 410008", m.CstClassificacaoTributaria);
            Assert.AreEqual("100301 / 3550308 / São Paulo / SP", m.IndicadorOperacaoIncidencia);
            Assert.IsNull(m.AliquotaCbs);
            Assert.AreEqual(0.0, m.ValorCbs);
            Assert.AreEqual(0.0, m.ExclusoesReducoesBaseCalculo);
            Assert.AreEqual(2288.00, m.ValorLiquidoComIbsCbs);
        }

        [TestMethod]
        public void Homologacao_Modelo()
        {
            var m = Ler("nfse_homologacao.xml");

            Assert.IsTrue(m.IsHomologacao);
            Assert.AreEqual("Tomador", m.Emitente);
            Assert.AreEqual("NFS-e de Decisão Judicial ou Administrativa", m.Situacao);
            Assert.AreEqual("900", m.SerieDps);

            Assert.AreEqual("123.456.789-09", m.Prestador.Documento);
            Assert.AreEqual("DESENVOLVEDOR AUTONOMO EXEMPLO", m.Prestador.Nome);
            Assert.AreEqual("RUA DO PRESTADOR, 200, SALA 3, CENTRO", m.Prestador.Endereco);
            Assert.AreEqual("Curitiba / PR", m.Prestador.Municipio);
            Assert.AreEqual("(41) 99999-8888", m.Prestador.Telefone);
            Assert.AreEqual("Optante - Microempreendedor Individual (MEI)", m.Prestador.SimplesNacional);
            Assert.AreEqual("Regime de apuração dos tributos federais e municipal pelo SN", m.Prestador.RegimeApuracaoSimplesNacional);

            Assert.IsNull(m.Tomador);
            Assert.AreEqual("São Paulo / SP", m.Intermediario.Municipio);
            Assert.AreEqual("DE123456789", m.Destinatario.Documento);
            Assert.AreEqual("Berlin / Berlin / DE", m.Destinatario.Municipio);

            Assert.AreEqual("01.01.01 / 001", m.CodigoTributacao);
            Assert.AreEqual("Retido pelo Tomador", m.RetencaoIssqn);
            Assert.AreEqual(20.00, m.TotalRetencoes);
            Assert.AreEqual(50.00, m.DescontoCondicionado);
            Assert.AreEqual("030101 / - / - / -", m.IndicadorOperacaoIncidencia);
            Assert.IsNull(m.BaseCalculoIbsCbs);
            Assert.IsNull(m.TotalIbsCbs);

            // Ordem e rótulos da NT 008, separados por " | ".
            StringAssert.StartsWith(m.InformacoesComplementares, "Inf. Cont.: Pedido 2026-0077. Pagamento em 30 dias. | NFS-e Subst.: 41069021");
            StringAssert.Contains(m.InformacoesComplementares, " | Núm. Ped.: PED-2026-0077 | Item Ped.: 10, 20");
            StringAssert.Contains(m.InformacoesComplementares, "Simples Nacional: 6,00 %");

            // Regime especial e suspensão da exigibilidade (NT 008, nota 5).
            Assert.IsTrue(m.ExibirRegimeEspecial);
            Assert.AreEqual("Estimativa", m.RegimeEspecialTributacao);
            Assert.AreEqual("Exigibilidade Suspensa por Decisão Judicial", m.SuspensaoExigibilidade);
            Assert.AreEqual("0001234-56.2026.8.16.0001", m.NumeroProcessoSuspensao);
            Assert.IsNull(m.TipoImunidade);
        }

        [TestMethod]
        public void BeneficioMunicipal() => Assert.AreEqual(1, Gerar(Ler("nfse_beneficio_municipal.xml"), "nfse_beneficio_municipal.pdf"));

        [TestMethod]
        public void BeneficioMunicipal_Modelo()
        {
            var m = Ler("nfse_beneficio_municipal.xml");

            Assert.IsTrue(m.ExibirBeneficioMunicipal);
            Assert.AreEqual("Alíquota diferenciada", m.BeneficioMunicipal);
            Assert.IsNull(m.CalculoBeneficioMunicipal);
            Assert.IsNull(m.TotalDeducoesReducoes);
            Assert.AreEqual("3 - PIS/COFINS/CSLL Retidos", m.DescricaoContribuicoesSociaisRetidas);
            StringAssert.EndsWith(m.Prestador.Endereco, "ANEXO DO PREDIO PRINCIPAL, CENTRO");
        }

        [TestMethod]
        public void SemBeneficioMunicipal_NaoExibeALinha()
        {
            Assert.IsFalse(Ler("nfse_ibscbs.xml").ExibirBeneficioMunicipal);
            Assert.IsFalse(Ler("nfse_imune.xml").ExibirBeneficioMunicipal);
        }

        #region Regras da NT 008 (DANFSe)

        private DanfseViewModel LerAlterado(string arquivo, params string[] trocas)
        {
            var xml = File.ReadAllText(Path.Combine(InputDirectory, arquivo));
            for (int i = 0; i < trocas.Length; i += 2)
            {
                Assert.IsTrue(xml.Contains(trocas[i]), trocas[i]);
                xml = xml.Replace(trocas[i], trocas[i + 1]);
            }
            return DanfseViewModelCreator.CriarDeStringXml(xml);
        }

        [DataTestMethod]
        [DataRow("0", "0 - PIS/COFINS/CSLL Não Retidos")]
        [DataRow("1", "1 - PIS/COFINS Retido")]
        [DataRow("2", "2 - PIS/COFINS Não Retido")]
        [DataRow("3", "3 - PIS/COFINS/CSLL Retidos")]
        [DataRow("4", "4 - PIS/COFINS Retidos, CSLL Não Retido")]
        [DataRow("5", "5 - PIS Retido, COFINS/CSLL Não Retido")]
        [DataRow("6", "6 - COFINS Retido, PIS/CSLL Não Retido")]
        [DataRow("7", "7 - PIS Não Retido, COFINS/CSLL Retidos")]
        [DataRow("8", "8 - PIS/COFINS Não Retidos, CSLL Retido")]
        [DataRow("9", "9 - COFINS Não Retido, PIS/CSLL Retidos")]
        public void RetencaoPisCofins_TodosOsCodigos(string codigo, string esperado)
        {
            var m = LerAlterado("nfse_ibscbs.xml", "<tpRetPisCofins>0</tpRetPisCofins>", $"<tpRetPisCofins>{codigo}</tpRetPisCofins>");
            Assert.AreEqual(esperado, m.DescricaoContribuicoesSociaisRetidas);
        }

        [TestMethod]
        public void RetencaoPisCofins_Codigo1_SomaRetencoesEZeraApuracaoPropria()
        {
            var m = LerAlterado("nfse_ibscbs.xml",
                "<tpRetPisCofins>0</tpRetPisCofins>", "<tpRetPisCofins>1</tpRetPisCofins>",
                "</piscofins>", "</piscofins><vRetCSLL>1.85</vRetCSLL>");

            Assert.AreEqual(1.85 + 3.06 + 14.09, m.ContribuicoesSociaisRetidas.Value, 0.001);
            Assert.AreEqual(0.0, m.Pis);
            Assert.AreEqual(0.0, m.Cofins);
        }

        [DataTestMethod]
        [DataRow("1", "Não optante")]
        [DataRow("2", "Optante - Microempreendedor Individual (MEI)")]
        [DataRow("3", "Optante - Microempresa ou Empresa de Pequeno Porte (ME/EPP)")]
        [DataRow("4", "Optante Pendente")]
        public void SimplesNacional_TodosOsCodigos(string codigo, string esperado)
        {
            var m = LerAlterado("nfse_ibscbs.xml", "<opSimpNac>1</opSimpNac>", $"<opSimpNac>{codigo}</opSimpNac>");
            Assert.AreEqual(esperado, m.Prestador.SimplesNacional);
        }

        [DataTestMethod]
        [DataRow("100", "NFS-e Gerada")]
        [DataRow("102", "NFS-e de Decisão Judicial ou Administrativa")]
        [DataRow("103", "NFS-e Avulsa")]
        [DataRow("107", "NFS-e MEI")]
        public void Situacao_TodosOsCodigos(string codigo, string esperado)
        {
            var m = LerAlterado("nfse_ibscbs.xml", "<cStat>100</cStat>", $"<cStat>{codigo}</cStat>");
            Assert.AreEqual(esperado, m.Situacao);
        }

        [DataTestMethod]
        [DataRow("0", "NFS-e regular")]
        [DataRow("1", "NFS-e de crédito")]
        [DataRow("2", "NFS-e de débito")]
        public void Finalidade_TodosOsCodigos(string codigo, string esperado)
        {
            var m = LerAlterado("nfse_ibscbs.xml", "<finNFSe>0</finNFSe>", $"<finNFSe>{codigo}</finNFSe>");
            Assert.AreEqual(esperado, m.Finalidade);
        }

        [DataTestMethod]
        [DataRow("1", "Isenção")]
        [DataRow("2", "Redução da BC")]
        [DataRow("3", "Redução da BC")]
        [DataRow("4", "Alíquota diferenciada")]
        public void BeneficioMunicipal_TodosOsCodigos(string codigo, string esperado)
        {
            var m = LerAlterado("nfse_beneficio_municipal.xml", "<tpBM>4</tpBM>", $"<tpBM>{codigo}</tpBM>");
            Assert.AreEqual(esperado, m.BeneficioMunicipal);
        }

        [TestMethod]
        public void CompetenciaApos2026_OcultaLinhaDePisCofins()
        {
            Assert.IsTrue(Ler("nfse_ibscbs.xml").ExibirPisCofins);
            var m = LerAlterado("nfse_ibscbs.xml", "<dCompet>2026-09-01</dCompet>", "<dCompet>2027-01-01</dCompet>");
            Assert.IsFalse(m.ExibirPisCofins);
            Assert.AreEqual(1, Gerar(m, "nfse_competencia_2027.pdf"));
        }

        [TestMethod]
        public void NaoIncidenciaDoIssqn_ExibeAvisoDeOperacaoNaoSujeita()
        {
            // tribISSQN = 4 (Não Incidência), como na DANFSe do site.
            Assert.IsFalse(Ler("nfse_imune.xml").ExibirTributacaoMunicipal);
            Assert.IsTrue(Ler("nfse_ibscbs.xml").ExibirTributacaoMunicipal);
        }

        [TestMethod]
        public void TelefoneEEmailDoPrestador_SoDaDps()
        {
            // nfse_ibscbs: o emitente tem e-mail, mas a DPS não; nfse_imune: emitente e DPS com telefones diferentes.
            Assert.IsNull(Ler("nfse_ibscbs.xml").Prestador.Email);
            Assert.AreEqual("(21) 4000-4000", Ler("nfse_imune.xml").Prestador.Telefone);
        }

        [TestMethod]
        public void TextosLivres_JuntamEspacosRepetidos()
        {
            var m = LerAlterado("nfse_ibscbs.xml", "Federais R$17,15", "Federais R$        17,15");
            StringAssert.Contains(m.DescricaoServico, "Federais R$ 17,15");
        }

        [TestMethod]
        public void SemTributacaoMunicipal_ExibeAvisoDeOperacaoNaoSujeita()
        {
            var xml = File.ReadAllText(Path.Combine(InputDirectory, "nfse_imune.xml"));
            int inicio = xml.IndexOf("<tribMun>");
            int fim = xml.IndexOf("</tribMun>") + "</tribMun>".Length;
            var m = DanfseViewModelCreator.CriarDeStringXml(xml.Remove(inicio, fim - inicio));

            Assert.IsFalse(m.ExibirTributacaoMunicipal);
            Assert.AreEqual(1, Gerar(m, "nfse_sem_issqn.pdf"));
        }

        [TestMethod]
        public void CodigoTributacaoItem99_OcultaMunicipioDoCabecalho()
        {
            Assert.IsTrue(Ler("nfse_ibscbs.xml").ExibirMunicipioEmissor);
            Assert.IsFalse(LerAlterado("nfse_ibscbs.xml", "<cTribNac>030403</cTribNac>", "<cTribNac>990101</cTribNac>").ExibirMunicipioEmissor);
        }

        [TestMethod]
        public void DescricaoDaTributacao_PrefereAMunicipal()
        {
            var m = LerAlterado("nfse_ibscbs.xml", "<xNBS>", "<xTribMun>Descrição municipal do serviço</xTribMun><xNBS>");
            Assert.AreEqual("Descrição municipal do serviço", m.DescricaoTributacaoNacional);
        }

        [TestMethod]
        public void ExclusoesDaBase_SomamIssPisCofins()
        {
            // 9,27 (ISSQN) + 3,06 (PIS) + 14,09 (COFINS) = 26,42 (NT 008, item 2.4.5).
            Assert.AreEqual(26.42, Ler("nfse_ibscbs.xml").ExclusoesReducoesBaseCalculo);
        }

        [DataTestMethod]
        [DataRow(true, false, "nfse_cancelada.pdf")]
        [DataRow(false, true, "nfse_substituida.pdf")]
        public void MarcaDagua(bool cancelada, bool substituida, string pdf)
        {
            var m = Ler("nfse_ibscbs.xml");
            m.Cancelada = cancelada;
            m.Substituida = substituida;
            Assert.AreEqual(1, Gerar(m, pdf));
        }

        #endregion

        [TestMethod]
        public void XmlDeOutroDocumento_Recusado()
        {
            Assert.ThrowsException<XmlException>(() => DanfseViewModelCreator.CriarDeArquivoXml(Path.Combine("Xml", "CTe", "cte_rodoviario.xml")));
        }

        [TestMethod]
        public void DescricaoDoServico_MantemQuebrasDeLinha()
        {
            // Como na DANFSe do site (nota de Fortaleza): quebras mantidas, linhas vazias e espaços repetidos removidos.
            var m = LerAlterado("nfse_ibscbs.xml", "USO MUTUO- REF", "USO MUTUO-\n\n   REF");
            StringAssert.StartsWith(m.DescricaoServico, "USO MUTUO-\nREF-SET26");
        }

        [TestMethod]
        public void SemGrupoIbsCbs_ValorComIbsCbsEhOLiquido()
        {
            // Nota sem o grupo IBS/CBS: ajustes somados, barras mantidas, total com traço e valor final igual ao líquido
            // (NT 008 v1.03.01, item 2.4.5 e nota 14).
            var m = LerAlterado("nfse_ibscbs.xml", "<IBSCBS>", "<IBSCBSAusente>", "</IBSCBS>", "</IBSCBSAusente>");

            Assert.IsTrue(m.ExclusoesReducoesBaseCalculo > 0);
            Assert.IsNull(m.BaseCalculoIbsCbs);
            Assert.AreEqual("- / -", m.CstClassificacaoTributaria);
            Assert.AreEqual("- / - / - / -", m.IndicadorOperacaoIncidencia);
            Assert.IsNull(m.TotalIbsCbs);
            Assert.AreEqual(185.40, m.ValorLiquidoComIbsCbs);
        }

        [TestMethod]
        public void InformacoesComplementares_SoComTotais_PrimeiraLinhaEmBranco()
        {
            StringAssert.StartsWith(Ler("nfse_ibscbs.xml").InformacoesComplementares, "\nTotais Aproximados dos Tributos cfe. Lei nº 12.741/2012: ");
        }

        [TestMethod]
        public void Fontes_Nt008_ArialEMicrosoftSansSerif()
        {
            // NT 008, item 2.4: Arial nos títulos e rótulos e Microsoft Sans Serif nos conteúdos.
            String pasta = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            if (!File.Exists(Path.Combine(pasta, "arialbd.ttf")) || !File.Exists(Path.Combine(pasta, "micross.ttf")))
                Assert.Inconclusive("Arial ou Microsoft Sans Serif não estão instaladas.");

            using (var danfse = new Danfse(Ler("nfse_ibscbs.xml")))
            using (var ms = new MemoryStream())
            {
                danfse.Gerar();
                danfse.Salvar(ms);
                String pdf = System.Text.Encoding.ASCII.GetString(ms.ToArray());

                StringAssert.Contains(pdf, "Arial,Bold");
                StringAssert.Contains(pdf, "Microsoft");
            }
        }
    }
}
