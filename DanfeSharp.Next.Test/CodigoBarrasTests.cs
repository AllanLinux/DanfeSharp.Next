using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DanfeSharp.Next.Modelo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DanfeSharp.Next.Test
{
    /// <summary>
    /// Código de barras da chave de acesso: CODE-128C (MOC 7.0 Anexo II, item 2) e modelo híbrido C/A para o CNPJ
    /// alfanumérico (NT Conjunta 2025.001, item 6).
    /// </summary>
    [TestClass]
    public class CodigoBarrasTests
    {
        /// <summary>
        /// Decodifica os símbolos de volta ao texto, para conferir que a codificação representa a chave inteira.
        /// </summary>
        private static string Decodificar(List<int> s)
        {
            Assert.AreEqual(105, s[0], "Começa no conjunto C.");
            Assert.AreEqual(106, s[s.Count - 1], "Termina com Stop.");

            int soma = s[0];
            for (int k = 1; k < s.Count - 2; k++) soma += k * s[k];
            Assert.AreEqual(soma % 103, s[s.Count - 2], "Dígito verificador módulo 103.");

            var sb = new StringBuilder();
            bool emC = true;
            for (int k = 1; k < s.Count - 2; k++)
            {
                int v = s[k];
                if (emC && v == 101) { emC = false; continue; }
                if (!emC && v == 99) { emC = true; continue; }
                if (emC) sb.Append(v.ToString("00"));
                else sb.Append((char)(v + 32));
            }
            return sb.ToString();
        }

        [TestMethod]
        public void ExemploDaNt2025001_DigitoVerificador30()
        {
            // NT Conjunta 2025.001, item 6: "5225AB83" = Start C, 52, 25, Code A, A, B, Code C, 83, DV 30, Stop.
            CollectionAssert.AreEqual(new[] { 105, 52, 25, 101, 33, 34, 99, 83, 30, 106 }, Barcode128C.Codificar("5225AB83"));
        }

        [TestMethod]
        public void ChaveNumerica_Code128CPuro()
        {
            const string chave = "52261011222333000181550010000011161480416747";
            var s = Barcode128C.Codificar(chave);

            Assert.AreEqual(1 + 22 + 2, s.Count, "Start, 22 pares e DV + Stop.");
            Assert.IsFalse(s.Skip(1).Take(22).Any(v => v == 101 || v == 99), "Sem troca de conjunto.");
            Assert.AreEqual(chave, Decodificar(s));
        }

        [TestMethod]
        public void ChaveComCnpjAlfanumerico_RepresentaTodosOsCaracteres()
        {
            foreach (var chave in new[] { "35261012ABC34501DE35570010000005551876543210", "23261012ABC34501DE3555002000000042187654321301".Substring(0, 44), "35A61012ABC34501DE35570010000005551876543211" })
                Assert.AreEqual(chave, Decodificar(Barcode128C.Codificar(chave)), chave);
        }

        [TestMethod]
        public void GrupoImparDeDigitosNoConjuntoA_PrimeiroDigitoFicaNoA()
        {
            // Item 6, orientação 3: grupo ímpar de 4 ou mais dígitos no conjunto A troca para o C depois do primeiro dígito.
            var s = Barcode128C.Codificar("12AB34567");
            CollectionAssert.AreEqual(new[] { 105, 12, 101, 33, 34, '3' - 32, 99, 45, 67 }, s.Take(9).ToArray());
            Assert.AreEqual("12AB34567", Decodificar(s));
        }

        [TestMethod]
        public void Danfe_ChaveComCnpjAlfanumerico_Gera()
        {
            const string antiga = "52261011222333000181550010000011161480416747";
            const string alfa = "522610AB222333000181550010000011161480416747";
            var xml = File.ReadAllText(Path.Combine("Xml", "NFe", "v4.00", "v4_ComDesconto.xml")).Replace(antiga, alfa);

            var model = DanfeViewModelCreator.CriarDeStringXml(xml);
            Assert.AreEqual(alfa, model.ChaveAcesso);

            Directory.CreateDirectory("Output");
            using (var danfe = new Danfe(model))
            {
                danfe.Gerar();
                danfe.Salvar(Path.Combine("Output", "Danfe_ChaveAlfanumerica.pdf"));
            }
        }

        [TestMethod]
        public void DadosNFeContingencia_ComCnpjAlfanumericoDoDestinatario_MantemAsLetras()
        {
            var xml = File.ReadAllText(Path.Combine("Xml", "NFe", "v4.00", "v4_ComDesconto.xml"))
                .Replace("<CPF>12345678909</CPF>", "<CNPJ>12ABC34501DE35</CNPJ>")
                .Replace("<tpEmis>1</tpEmis>", "<tpEmis>5</tpEmis>");

            var model = DanfeViewModelCreator.CriarDeStringXml(xml);
            Assert.AreEqual(36, model.DadosNFeContingencia.Length);
            Assert.AreEqual("12ABC34501DE35", model.DadosNFeContingencia.Substring(3, 14));
        }
    }
}
