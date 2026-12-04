using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Verificações visuais automáticas sobre os PDFs: palavras sobrepostas (texto encavalado), texto fora da página
/// e fontes abaixo de 6 pt (MOC 7.0 Anexo II).
/// </summary>
static class Analise
{
    record Palavra(double X0, double Y0, double X1, double Y1, string T);

    static string Rodar(string exe, string argumentos)
    {
        var psi = new ProcessStartInfo(exe, argumentos) { RedirectStandardOutput = true, UseShellExecute = false, StandardOutputEncoding = Encoding.UTF8 };
        using var p = Process.Start(psi);
        var s = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return s;
    }

    static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    public static void Executar(string pasta, string bin)
    {
        var linhas = new List<string> { "pdf;problema;detalhe" };
        var rxPagina = new Regex("<page width=\"([\\d.]+)\" height=\"([\\d.]+)\">");
        var rxPalavra = new Regex("<word xMin=\"([\\d.\\-]+)\" yMin=\"([\\d.\\-]+)\" xMax=\"([\\d.\\-]+)\" yMax=\"([\\d.\\-]+)\">([^<]*)</word>");
        var rxFonte = new Regex("<fontspec id=\"\\d+\" size=\"(-?\\d+)\" family=\"([^\"]*)\"");

        foreach (var pdf in Directory.GetFiles(pasta, "*.pdf").OrderBy(f => f))
        {
            var nome = Path.GetFileName(pdf);
            var bbox = Rodar(Path.Combine(bin, "pdftotext.exe"), $"-bbox -enc UTF-8 \"{pdf}\" -");
            var paginas = bbox.Split("</page>");
            int np = 0;
            foreach (var pg in paginas)
            {
                var mp = rxPagina.Match(pg);
                if (!mp.Success) continue;
                np++;
                double w = D(mp.Groups[1].Value), h = D(mp.Groups[2].Value);
                var ps = rxPalavra.Matches(pg).Select(m => new Palavra(D(m.Groups[1].Value), D(m.Groups[2].Value), D(m.Groups[3].Value), D(m.Groups[4].Value), System.Net.WebUtility.HtmlDecode(m.Groups[5].Value))).ToList();

                foreach (var p in ps.Where(p => p.X0 < -0.5 || p.Y0 < -0.5 || p.X1 > w + 0.5 || p.Y1 > h + 0.5).Take(3))
                    linhas.Add($"{nome};FORA_DA_PAGINA;p{np} '{p.T}' ({p.X0:0.#},{p.Y0:0.#})-({p.X1:0.#},{p.Y1:0.#})");

                var ordenadas = ps.OrderBy(p => p.X0).ToList();
                int achados = 0;
                for (int i = 0; i < ordenadas.Count && achados < 5; i++)
                {
                    var a = ordenadas[i];
                    for (int j = i + 1; j < ordenadas.Count && ordenadas[j].X0 < a.X1; j++)
                    {
                        var b = ordenadas[j];
                        double ix = Math.Min(a.X1, b.X1) - Math.Max(a.X0, b.X0);
                        double iy = Math.Min(a.Y1, b.Y1) - Math.Max(a.Y0, b.Y0);
                        if (ix <= 0 || iy <= 0) continue;
                        double aa = (a.X1 - a.X0) * (a.Y1 - a.Y0), ab = (b.X1 - b.X0) * (b.Y1 - b.Y0);
                        if (ix * iy > 0.2 * Math.Min(aa, ab))
                        {
                            linhas.Add($"{nome};SOBREPOSICAO;p{np} '{a.T}' x '{b.T}' em ({Math.Max(a.X0, b.X0):0.#},{Math.Max(a.Y0, b.Y0):0.#})");
                            if (++achados >= 5) break;
                        }
                    }
                }
            }

            var xml = Rodar(Path.Combine(bin, "pdftohtml.exe"), $"-xml -i -stdout -zoom 1 -q \"{pdf}\"");
            var pequenas = rxFonte.Matches(xml).Select(m => (t: int.Parse(m.Groups[1].Value), f: m.Groups[2].Value)).Where(x => x.t < 6).Distinct().ToList();
            if (pequenas.Count > 0)
                linhas.Add($"{nome};FONTE_MENOR_6PT;{string.Join(" ", pequenas.Select(x => x.t + "pt " + x.f))}");
        }

        File.WriteAllLines(Path.Combine(pasta, "analise.csv"), linhas, new UTF8Encoding(true));
        Console.WriteLine($"Problemas: {linhas.Count - 1}");
    }
}
