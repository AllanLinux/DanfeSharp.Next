using System;
using System.IO;
using System.Linq;
using DanfeSharp.Next.Blocos;
using DanfeSharp.Next.CTe;
using DanfeSharp.Next.Elementos;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// Campos no tamanho máximo do schema, achados pelo teste aleatório. MOC 7.0 Anexo II, item 3.1: "o conteúdo dos
    /// campos poderá ser impresso em mais de uma linha", e as fontes mínimas do item 3.7 são obrigatórias (3.7.6:
    /// emitente 12/8 pt; 3.7.9: demais campos 10 pt). Antes o texto era reduzido até 4 pt ou cortado com "...".
    /// </summary>
    [TestClass]
    public class DanfeCamposLongosTests
    {
        private static readonly string Largo = new string('W', 60);

        private static Estilo EstiloDanfe() =>
            new Estilo(FamiliaFonte.TimesRegular(), FamiliaFonte.TimesNegrito(), FamiliaFonte.TimesItalico()) { QuebrarConteudoCampos = true };

        private static string Xml(Func<string, string> alterar) =>
            alterar(File.ReadAllText(Path.Combine("Xml", "NFe", "v4.00", "v4_ComDesconto.xml")));

        [TestMethod]
        public void Campo_ConteudoQueNaoCabe_QuebraNoTamanhoNormal()
        {
            var estilo = EstiloDanfe();
            var campo = new Campo("Nome / Razão Social", Largo, estilo);

            Assert.AreEqual(0F, new Campo("Nome", "CLIENTE", estilo).AlturaNecessaria(100F), "O que cabe não muda a altura.");
            Assert.IsTrue(campo.AlturaNecessaria(100F) > Constantes.CampoAltura, "O que não cabe ocupa mais linhas.");

            var linha = new LinhaCampos(estilo, 100F).ComCampo("Nome / Razão Social", Largo).ComLarguras(100);
            Assert.AreEqual(campo.AlturaNecessaria(100F), linha.Height, 0.01F, "A linha de campos cresce junto.");
        }

        [TestMethod]
        public void Campo_LinhaUnica_NaoQuebra()
        {
            // Chave de acesso com CNPJ alfanumérico (NT 2025.001): o MOC 3.7.5 só exige negrito; continua numa linha.
            var campo = new Campo("Chave de acesso", "4212 079M UQ0O BMX3 XR14 5505 4000 0016 0510 0001 6050", EstiloDanfe()) { LinhaUnica = true };
            Assert.AreEqual(0F, campo.AlturaNecessaria(40F));
        }

        [TestMethod]
        public void Destinatario_NomeMaximo_BlocoCresce()
        {
            var normal = DanfeViewModelCreator.CriarDeStringXml(Xml(x => x));
            var longo = DanfeViewModelCreator.CriarDeStringXml(Xml(x => x.Replace("<xNome>CLIENTE EXEMPLO</xNome>", $"<xNome>{Largo}</xNome>")));

            float Altura(DanfeViewModel m)
            {
                using (var d = new Danfe(m))
                {
                    var b = d._Blocos.OfType<BlocoDestinatarioRemetente>().Single();
                    b.Width = 200F;
                    return b.Height;
                }
            }

            Assert.IsTrue(Altura(longo) > Altura(normal));

            using (var d = new Danfe(longo)) { d.Gerar(); Assert.AreEqual(1, d.Paginas.Count); }
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Emitente_DadosMaximos_QuadroCresceSemReduzirFonte(bool reformaTributaria)
        {
            var xml = Xml(x => x
                .Replace("<xNome>EMPRESA EXEMPLO LTDA</xNome><xFant>EMPRESA EXEMPLO</xFant>", $"<xNome>{Largo}</xNome>")
                .Replace("<xLgr>RUA EXEMPLO</xLgr><nro>100</nro><xBairro>CENTRO</xBairro>", $"<xLgr>{Largo}</xLgr><nro>{Largo}</nro><xCpl>{Largo}</xCpl><xBairro>{Largo}</xBairro>")
                .Replace("<xMun>GOIANIA</xMun><UF>GO</UF><CEP>74000000</CEP><cPais>1058</cPais><xPais>BRASIL</xPais><fone>", $"<xMun>{Largo}</xMun><UF>GO</UF><CEP>74000000</CEP><cPais>1058</cPais><xPais>BRASIL</xPais><fone>"));
            var m = DanfeViewModelCreator.CriarDeStringXml(xml);
            m.ExibirLeiauteReformaTributaria = reformaTributaria;

            using (var d = new Danfe(m))
            {
                var b = d._Blocos.OfType<BlocoIdentificacaoEmitente>().Single();
                b.Width = 200F;
                var linha = (FlexibleLine)b.MainVerticalStack.Drawables[0];
                Assert.IsTrue(linha.Height > BlocoIdentificacaoEmitente.AlturaLinha1, "O quadro do emitente cresce.");

                d.Gerar();
                Assert.AreEqual(1, d.Paginas.Count);
            }
        }

        [TestMethod]
        public void Emitente_QuebraSemReduzir_MantemTamanhos()
        {
            var estilo = EstiloDanfe();
            var linhas = new[]
            {
                Tuple.Create(Largo, estilo.CriarFonteNegrito(12)),
                Tuple.Create($"{Largo}, {Largo} - {Largo}", estilo.CriarFonteNegrito(8)),
            };

            var quebradas = IdentificacaoEmitente.AjustarLinhas(linhas, 70F, 10F, reduzir: false);

            Assert.IsTrue(quebradas.Where(l => l.Item1.StartsWith("W") && l.Item2.Tamanho == 12).Count() > 1, "Palavra sem espaço mais larga que o quadro é quebrada.");
            Assert.IsTrue(quebradas.All(l => l.Item2.Tamanho == 12 || l.Item2.Tamanho == 8), "Nenhuma fonte abaixo de 12/8 pt.");
            Assert.IsTrue(quebradas.All(l => l.Item2.MedirLarguraTexto(l.Item1) <= 70F));
            Assert.AreEqual(String.Join("", linhas.Select(l => l.Item1)).Replace(" ", ""), String.Join("", quebradas.Select(l => l.Item1)).Replace(" ", ""));
        }

        [TestMethod]
        public void Canhoto_RazaoSocialMaxima_TextoNaoInvadeCampos()
        {
            var m = DanfeViewModelCreator.CriarDeStringXml(Xml(x => x.Replace("<xNome>EMPRESA EXEMPLO LTDA</xNome>", $"<xNome>{Largo}</xNome>")));
            m.ExibirLeiauteReformaTributaria = false;

            using (var d = new Danfe(m))
            {
                var canhoto = d.Canhoto;
                canhoto.Width = 200F;
                float alto = canhoto.Height;

                m.Emitente.RazaoSocial = "EMPRESA";
                using (var d2 = new Danfe(m)) { d2.Canhoto.Width = 200F; Assert.IsTrue(alto > d2.Canhoto.Height); }
            }
        }

        [TestMethod]
        public void Dacte_ObservacoesMaximas_ContinuamNaFolhaSeguinte()
        {
            // xObs tem até 2000 caracteres; antes a tabela de documentos ficava com altura negativa e o DACTE dava erro.
            var obs = String.Join(" ", Enumerable.Range(1, 400).Select(i => "OBS" + i.ToString("000")));
            var xml = File.ReadAllText(Path.Combine("Xml", "CTe", "cte_rodoviario.xml"))
                .Replace("Documento ficticio para testes do DACTE. Entregar em horario comercial.", obs.Substring(0, 2000));

            using (var dacte = new Dacte(DacteViewModelCreator.CriarDeStringXml(xml)))
            {
                dacte.Gerar();
                Assert.IsTrue(dacte.PdfDocument.PageCount >= 1);
                Directory.CreateDirectory(Path.Combine("Output", "CTe"));
                dacte.Salvar(Path.Combine("Output", "CTe", "cte_obs_maximo.pdf"));
            }
        }

        [TestMethod]
        public void Dacte_QuadrosQueNaoCabem_ErroEmVezDeSobrepor()
        {
            // Todos os nomes, logradouros, complementos e bairros no tamanho máximo do schema, com a letra mais larga:
            // o topo e o rodapé passam da altura da folha. Antes o rodapé era desenhado por cima do topo.
            var xml = File.ReadAllText(Path.Combine("Xml", "CTe", "cte_rodoviario.xml"));
            foreach (var tag in new[] { "xNome", "xFant", "xLgr", "xCpl", "xBairro", "nro", "xMun" })
                xml = System.Text.RegularExpressions.Regex.Replace(xml, $"<{tag}>[^<]*</{tag}>", $"<{tag}>{Largo}</{tag}>");

            using (var dacte = new Dacte(DacteViewModelCreator.CriarDeStringXml(xml)))
            {
                var e = Assert.ThrowsException<InvalidOperationException>(() => dacte.Gerar());
                StringAssert.Contains(e.Message, "Os quadros do DACTE não cabem na primeira folha");
            }
        }
    }
}
