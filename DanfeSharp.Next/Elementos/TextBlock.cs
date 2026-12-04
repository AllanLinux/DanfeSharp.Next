using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using DanfeSharp.Next.Graphics;

namespace DanfeSharp.Next
{
    /// <summary>
    /// Define um bloco de texto de largura fixa e altura dinâmica.
    /// </summary>
    internal class TextBlock : DrawableBase
    {
        private String _Text;
        public String Text { get => _Text; set { _Text = value; _Height = null; } }

        public List<String[]> Blocks { get; private set; }
        public List<float[]> BlocksW { get; private set; }

        public Fonte Fonte { get; private set; }

        public List<String> Lines { get; private set; }
        private float? _Height;

        private int? _MaximoLinhas;
        private readonly List<String> _LinhasExcedentes = new List<String>();

        /// <summary>
        /// Limite de linhas desenhadas. As que passam dele ficam em <see cref="LinhasExcedentes"/>, para continuar em
        /// outra folha (MOC 7.0 Anexo II, itens 3.1.8 e 3.5). Nulo: sem limite.
        /// </summary>
        public int? MaximoLinhas { get => _MaximoLinhas; set { _MaximoLinhas = value; _Height = null; } }

        /// <summary>
        /// Linhas, já quebradas na largura atual, que não couberam em <see cref="MaximoLinhas"/>.
        /// </summary>
        public List<String> LinhasExcedentes
        {
            get
            {
                if (!_Height.HasValue) CalculateLines();
                return _LinhasExcedentes;
            }
        }

        /// <summary>
        /// Marcador no início de uma linha do texto para alinhá-la à direita, independentemente de
        /// <see cref="AlinhamentoHorizontal"/> (ex.: a linha do NCM e do cClassTrib na descrição do item).
        /// </summary>
        public const char MarcadorAlinharDireita = '\u0002';

        /// <summary>
        /// Marcador no início de uma linha do texto para escrevê-la em cinza, como as informações secundárias do item
        /// nos modelos da NT 2026.010 (unidade, informações adicionais, NCM e cClassTrib). Pode ser combinado com
        /// <see cref="MarcadorAlinharDireita"/>.
        /// </summary>
        public const char MarcadorCinza = '\u0003';

        /// <summary>
        /// Tom de cinza (0 a 1) das linhas com <see cref="MarcadorCinza"/>: #797979, o mesmo dos rótulos.
        /// </summary>
        public const double Cinza = 0x79 / 255.0;

        /// <summary>
        /// Texto sem os marcadores de linha, para medir a largura.
        /// </summary>
        public static String RemoverMarcadores(String texto) =>
            texto?.Replace(MarcadorAlinharDireita.ToString(), String.Empty).Replace(MarcadorCinza.ToString(), String.Empty);

        private readonly HashSet<int> _ParagrafosDireita = new HashSet<int>();
        private readonly List<bool> _LinhasDireita = new List<bool>();
        private readonly HashSet<int> _ParagrafosCinza = new HashSet<int>();
        private readonly List<bool> _LinhasCinza = new List<bool>();

        public override float Width { get => base.Width; set { base.Width = value; _Height = null; } }
        public AlinhamentoHorizontal AlinhamentoHorizontal { get; set; }

        public override float Height
        {
            get
            {
                if (!_Height.HasValue) CalculateLines();
                return _Height.Value;
            }
            set => throw new NotSupportedException();
        }

       

        public override void Draw(Gfx gfx)
        {
            if (String.IsNullOrEmpty(_Text)) return;

            base.Draw(gfx);
            if (!_Height.HasValue) CalculateLines();

            float y = Y;

            for (int i = 0; i < Lines.Count; i++)
            {
                var ah = i < _LinhasDireita.Count && _LinhasDireita[i] ? AlinhamentoHorizontal.Direita : AlinhamentoHorizontal;
                bool cinza = i < _LinhasCinza.Count && _LinhasCinza[i];

                if (cinza)
                {
                    gfx.BeginLocalState();
                    gfx.SetFillColor(Cinza, Cinza, Cinza);
                }

                gfx.DrawString(Lines[i], new RectangleF(X, y, Width, _Height.Value), Fonte, ah, AlinhamentoVertical.Topo);

                if (cinza) gfx.EndLocalState();
                y += Fonte.AlturaLinha;
            }
        }

        private void BreakLongText(String str)
        {
            char[] c = str.ToCharArray();
            float w1 = 0;
            StringBuilder sb1 = new StringBuilder();

            for (int i2 = 0; i2 < c.Length; i2++)
            {
                float cw = Fonte.MedirLarguraChar(c[i2]);
                if (cw + w1 > Width)
                {
                    Lines.Add(sb1.ToString());
                    sb1.Clear();
                    w1 = 0;
                }

                w1 += cw;              
                sb1.Append(c[i2]);
            }

            Lines.Add(sb1.ToString());
        }

        private void CalculateBlocks(String[] blocks, float[] blocksW)
        {
            float x = 0;
            StringBuilder sb = new StringBuilder();

            int i = 0;

            while (i < blocks.Length)
            {
                var w = blocks[i];
                var wl = blocksW[i];

                if (wl > Width)
                {                 

                    if (sb.Length > 0)
                    {
                        Lines.Add(sb.ToString());
                        sb.Clear();
                    }

                    BreakLongText(w);
                    i++;
                    x = 0;
                }
                else if (x + wl <= Width)
                {
                    x += wl;
                    sb.Append(w);
                    i++;
                }
                else
                {
                    if (w == " ") i++;

                    x = 0;
                    Lines.Add(sb.ToString().TrimEnd());
                    sb.Clear();
                }
            }

            if (sb.Length > 0) Lines.Add(sb.ToString());
        }

        private void CalculateLines()
        {
            Lines.Clear();
            _LinhasDireita.Clear();
            _LinhasCinza.Clear();

            for (int i = 0; i < Blocks.Count; i++)
            {
                CalculateBlocks(Blocks[i], BlocksW[i]);
                while (_LinhasDireita.Count < Lines.Count) _LinhasDireita.Add(_ParagrafosDireita.Contains(i));
                while (_LinhasCinza.Count < Lines.Count) _LinhasCinza.Add(_ParagrafosCinza.Contains(i));
            }

            _LinhasExcedentes.Clear();
            if (_MaximoLinhas.HasValue && Lines.Count > _MaximoLinhas.Value)
            {
                int n = Math.Max(0, _MaximoLinhas.Value);
                _LinhasExcedentes.AddRange(Lines.GetRange(n, Lines.Count - n));
                Lines.RemoveRange(n, Lines.Count - n);
                _LinhasDireita.RemoveRange(n, _LinhasDireita.Count - n);
                _LinhasCinza.RemoveRange(n, _LinhasCinza.Count - n);
            }

            _Height = Lines.Count * Fonte.AlturaLinha;
        }

        private void SplitText()
        {
            var lines = Text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                while (line.Length > 0 && (line[0] == MarcadorAlinharDireita || line[0] == MarcadorCinza))
                {
                    if (line[0] == MarcadorAlinharDireita) _ParagrafosDireita.Add(i);
                    else _ParagrafosCinza.Add(i);
                    line = line.Substring(1);
                }

                line = line.Trim();
                var blocks = Regex.Split(line, @"(\s)");
                var blocksW = new float[blocks.Length];

                for (int i2 = 0; i2 < blocks.Length; i2++)
                {
                    blocksW[i2] = Fonte.MedirLarguraTexto(blocks[i2]);
                }

                Blocks.Add(blocks);
                BlocksW.Add(blocksW);
            }
        }

        public TextBlock(String text, Fonte f)
        {
            Text = text;
            Fonte = f;
            Blocks = new List<String[]>();
            BlocksW = new List<float[]>();
            SplitText();
            AlinhamentoHorizontal = AlinhamentoHorizontal.Esquerda;
            Lines = new List<String>();
        }
    }
}
