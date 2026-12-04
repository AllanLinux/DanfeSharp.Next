using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using DanfeSharp.Next.Graphics;

namespace DanfeSharp.Next
{
    /// <summary>
    /// Desenha o Código de Barras Code 128C 
    /// </summary>
    internal class Barcode128C : ElementoBase
    {
        private static byte[][] Dic;

        public static readonly float MargemVertical = 2;

        /// <summary>
        /// Código a ser codificado em barras.
        /// </summary>
        public String Code { get; private set; }

        /// <summary>
        /// Largura do código de barras.
        /// </summary>
        public float Largura { get; set; }

        static Barcode128C()
        {

            Dic = new byte[][]
            {
                new byte[] { 2,1,2,2,2,2},
                new byte[] { 2,2,2,1,2,2},
                new byte[] { 2,2,2,2,2,1},
                new byte[] { 1,2,1,2,2,3},
                new byte[] { 1,2,1,3,2,2},
                new byte[] { 1,3,1,2,2,2},
                new byte[] { 1,2,2,2,1,3},
                new byte[] { 1,2,2,3,1,2},
                new byte[] { 1,3,2,2,1,2},
                new byte[] { 2,2,1,2,1,3},
                new byte[] { 2,2,1,3,1,2},
                new byte[] { 2,3,1,2,1,2},
                new byte[] { 1,1,2,2,3,2},
                new byte[] { 1,2,2,1,3,2},
                new byte[] { 1,2,2,2,3,1},
                new byte[] { 1,1,3,2,2,2},
                new byte[] { 1,2,3,1,2,2},
                new byte[] { 1,2,3,2,2,1},
                new byte[] { 2,2,3,2,1,1},
                new byte[] { 2,2,1,1,3,2},
                new byte[] { 2,2,1,2,3,1},
                new byte[] { 2,1,3,2,1,2},
                new byte[] { 2,2,3,1,1,2},
                new byte[] { 3,1,2,1,3,1},
                new byte[] { 3,1,1,2,2,2},
                new byte[] { 3,2,1,1,2,2},
                new byte[] { 3,2,1,2,2,1},
                new byte[] { 3,1,2,2,1,2},
                new byte[] { 3,2,2,1,1,2},
                new byte[] { 3,2,2,2,1,1},
                new byte[] { 2,1,2,1,2,3},
                new byte[] { 2,1,2,3,2,1},
                new byte[] { 2,3,2,1,2,1},
                new byte[] { 1,1,1,3,2,3},
                new byte[] { 1,3,1,1,2,3},
                new byte[] { 1,3,1,3,2,1},
                new byte[] { 1,1,2,3,1,3},
                new byte[] { 1,3,2,1,1,3},
                new byte[] { 1,3,2,3,1,1},
                new byte[] { 2,1,1,3,1,3},
                new byte[] { 2,3,1,1,1,3},
                new byte[] { 2,3,1,3,1,1},
                new byte[] { 1,1,2,1,3,3},
                new byte[] { 1,1,2,3,3,1},
                new byte[] { 1,3,2,1,3,1},
                new byte[] { 1,1,3,1,2,3},
                new byte[] { 1,1,3,3,2,1},
                new byte[] { 1,3,3,1,2,1},
                new byte[] { 3,1,3,1,2,1},
                new byte[] { 2,1,1,3,3,1},
                new byte[] { 2,3,1,1,3,1},
                new byte[] { 2,1,3,1,1,3},
                new byte[] { 2,1,3,3,1,1},
                new byte[] { 2,1,3,1,3,1},
                new byte[] { 3,1,1,1,2,3},
                new byte[] { 3,1,1,3,2,1},
                new byte[] { 3,3,1,1,2,1},
                new byte[] { 3,1,2,1,1,3},
                new byte[] { 3,1,2,3,1,1},
                new byte[] { 3,3,2,1,1,1},
                new byte[] { 3,1,4,1,1,1},
                new byte[] { 2,2,1,4,1,1},
                new byte[] { 4,3,1,1,1,1},
                new byte[] { 1,1,1,2,2,4},
                new byte[] { 1,1,1,4,2,2},
                new byte[] { 1,2,1,1,2,4},
                new byte[] { 1,2,1,4,2,1},
                new byte[] { 1,4,1,1,2,2},
                new byte[] { 1,4,1,2,2,1},
                new byte[] { 1,1,2,2,1,4},
                new byte[] { 1,1,2,4,1,2},
                new byte[] { 1,2,2,1,1,4},
                new byte[] { 1,2,2,4,1,1},
                new byte[] { 1,4,2,1,1,2},
                new byte[] { 1,4,2,2,1,1},
                new byte[] { 2,4,1,2,1,1},
                new byte[] { 2,2,1,1,1,4},
                new byte[] { 4,1,3,1,1,1},
                new byte[] { 2,4,1,1,1,2},
                new byte[] { 1,3,4,1,1,1},
                new byte[] { 1,1,1,2,4,2},
                new byte[] { 1,2,1,1,4,2},
                new byte[] { 1,2,1,2,4,1},
                new byte[] { 1,1,4,2,1,2},
                new byte[] { 1,2,4,1,1,2},
                new byte[] { 1,2,4,2,1,1},
                new byte[] { 4,1,1,2,1,2},
                new byte[] { 4,2,1,1,1,2},
                new byte[] { 4,2,1,2,1,1},
                new byte[] { 2,1,2,1,4,1},
                new byte[] { 2,1,4,1,2,1},
                new byte[] { 4,1,2,1,2,1},
                new byte[] { 1,1,1,1,4,3},
                new byte[] { 1,1,1,3,4,1},
                new byte[] { 1,3,1,1,4,1},
                new byte[] { 1,1,4,1,1,3},
                new byte[] { 1,1,4,3,1,1},
                new byte[] { 4,1,1,1,1,3},
                new byte[] { 4,1,1,3,1,1},
                new byte[] { 1,1,3,1,4,1},
                new byte[] { 1,1,4,1,3,1},
                new byte[] { 3,1,1,1,4,1},
                new byte[] { 4,1,1,1,3,1},
                new byte[] { 2,1,1,4,1,2},
                new byte[] { 2,1,1,2,1,4},
                new byte[] { 2,1,1,2,3,2},
                new byte[] { 2,3,3,1,1,1,2}

            };

        }

        public Barcode128C(String code, Estilo estilo, float largura = 75F) : base(estilo)
        {
            if (String.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("O código não pode ser vazio.", "code");
            }

            // NT Conjunta 2025.001, item 6: a chave pode ter letras maiúsculas nas posições do CNPJ alfanumérico.
            if (!Regex.IsMatch(code, @"^[0-9A-Z]+$"))
            {
                throw new ArgumentException("O código deve conter apenas dígitos e letras maiúsculas.", "code");
            }

            Code = code;
            Largura = largura;
        }

        private const int StartC = 105, CodeA = 101, CodeC = 99, Stop = 106;

        /// <summary>
        /// Largura mínima do módulo (barra mais fina), em mm: 0,02 cm (MOC 7.0 Anexo II, item 2; NT Conjunta 2025.001, item 6).
        /// </summary>
        public const float LarguraMinimaModulo = 0.2F;

        private static bool Digito(char c) => c >= '0' && c <= '9';

        private static int ContarDigitos(String s, int inicio)
        {
            int n = 0;
            while (inicio + n < s.Length && Digito(s[inicio + n])) n++;
            return n;
        }

        /// <summary>
        /// Símbolos do CODE-128 (início, dados, dígito verificador e parada). Só dígitos: CODE-128C puro. Com letras:
        /// modelo híbrido da NT Conjunta 2025.001, item 6, começando em C e alternando para o conjunto A (código 101)
        /// nas letras e de volta ao C (código 99) em grupos de quatro ou mais dígitos, ou num grupo par que encerra os dados.
        /// </summary>
        internal static List<int> Codificar(String code)
        {
            var s = new List<int> { StartC };
            bool emC = true;
            int i = 0;

            while (i < code.Length)
            {
                int digitos = ContarDigitos(code, i);

                if (emC)
                {
                    // Pares de dígitos no conjunto C; um dígito ímpar que sobra antes de letra (ou no fim) vai no A.
                    int pares = digitos / 2;
                    for (int p = 0; p < pares; p++, i += 2)
                        s.Add((code[i] - '0') * 10 + (code[i + 1] - '0'));

                    if (i < code.Length)
                    {
                        s.Add(CodeA);
                        emC = false;
                    }
                    continue;
                }

                bool grupoFinalPar = i + digitos == code.Length && digitos >= 2 && digitos % 2 == 0;
                if (digitos >= 4 || grupoFinalPar)
                {
                    // Grupo ímpar: o primeiro dígito fica no A e a troca para o C vem logo depois dele.
                    if (digitos % 2 != 0)
                    {
                        s.Add(code[i] - 32);
                        i++;
                    }

                    s.Add(CodeC);
                    emC = true;
                    continue;
                }

                // Conjunto A: valor = código ASCII - 32 (dígitos e letras maiúsculas).
                s.Add(code[i] - 32);
                i++;
            }

            int soma = s[0];
            for (int k = 1; k < s.Count; k++) soma += k * s[k];

            s.Add(soma % 103);
            s.Add(Stop);
            return s;
        }

        private void DrawBarcode(RectangleF rect, Gfx gfx)
        {
            var codeBytes = Codificar(Code);

            float n = codeBytes.Count * 11 + 2;
            float w = rect.Width / n;

            float x = 0;

            for (int i = 0; i < codeBytes.Count; i++)
            {
                byte[] pt = Barcode128C.Dic[codeBytes[i]];

                for (int i2 = 0; i2 < pt.Length; i2++)
                {
                    if (i2 % 2 == 0)
                    {
                        gfx.DrawRectangle(rect.X + x, rect.Y, w * pt[i2], rect.Height);
                    }

                    x += w * pt[i2];
                }
            }

            gfx.Fill();
        }

        public override void Draw(Gfx gfx)
        {
            base.Draw(gfx);

            // Com letras o código tem mais símbolos: alarga, dentro da área, para manter o módulo mínimo de 0,2 mm.
            float largura = Math.Min(Width, Math.Max(Largura, (Codificar(Code).Count * 11 + 2) * LarguraMinimaModulo));
            float w2 = (Width - largura) / 2F;
            DrawBarcode(new RectangleF( X + w2 , Y + MargemVertical, largura, Height - 2* MargemVertical), gfx);


        }

    }
}