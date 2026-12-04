using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using DanfeSharp.Next;
using DanfeSharp.Next.CTe;
using DanfeSharp.Next.Eventos;
using DanfeSharp.Next.Modelo;
using DanfeSharp.Next.NFCe;
using DanfeSharp.Next.NFSe;

/// <summary>
/// Teste aleatório (fuzz) dentro do leiaute: parte de um XML real válido, troca valores por outros aleatórios que
/// continuam válidos no schema (tamanho máximo, casas decimais, caracteres Latin-1 aceitos pelo TString), replica
/// itens, duplicatas, volumes e documentos, e sorteia orientação, leiaute e canhoto. Cada PDF é conferido contra o
/// MOC 7.0 Anexo II: texto presente, sem sobreposição, nada fora da folha, fontes mínimas, numeração de folhas.
/// Uso: Massivo aleatorio &lt;amostras&gt; &lt;resultado.csv do massivo&gt; &lt;saida&gt; &lt;poppler-bin&gt; &lt;casos&gt; &lt;semente&gt;
/// </summary>
static class Aleatorio
{
    // Tamanho máximo (schema) dos campos de texto mais comuns. Campo de texto fora da lista: no máximo o tamanho original.
    static readonly Dictionary<string, int> Max = new()
    {
        ["xNome"] = 60, ["xFant"] = 60, ["xLgr"] = 60, ["nro"] = 60, ["xCpl"] = 60, ["xBairro"] = 60, ["xMun"] = 60,
        ["xPais"] = 60, ["natOp"] = 60, ["xProd"] = 120, ["infAdProd"] = 500, ["infCpl"] = 5000, ["infAdFisco"] = 2000,
        ["cProd"] = 60, ["uCom"] = 6, ["uTrib"] = 6, ["nDup"] = 60, ["nFat"] = 60, ["esp"] = 60, ["marca"] = 60,
        ["nVol"] = 60, ["xEnder"] = 60, ["email"] = 60, ["xCorrecao"] = 1000, ["xJust"] = 256, ["xObs"] = 2000,
        ["proPred"] = 60, ["xOutCat"] = 30, ["xDescServ"] = 1000, ["xInfComp"] = 2000, ["xPed"] = 15, ["xCont"] = 60,
    };

    // Campos com letras que são códigos ou têm padrão próprio: não mudam.
    static readonly HashSet<string> Fixos = new()
    {
        "UF", "siglaUF", "cEAN", "cEANTrib", "IE", "IEST", "IM", "placa", "cBenef", "digVal", "DigestValue",
        "SignatureValue", "X509Certificate", "qrCode", "urlChave", "qrCodCTe", "qrCodNFe", "chNFe", "chCTe", "chave",
        "CNPJ", "CPF", "idEstrangeiro", "verProc", "verAplic", "xMotivo", "dhEmi", "dhRecbto", "dhSaiEnt", "dhCont",
        "dVenc", "dhEvento", "dEmi", "dPrev", "tpEvento", "descEvento", "xCondUso", "Id", "versao", "cClassTrib",
        "CST", "orig", "modBC", "xServ", "cTribNac", "cTribMun", "xTribNac", "xTribMun", "xLocEmi", "xLocPrestacao",
        "xLocIncid", "nDFSe", "nNFSe", "cLocIncid", "xNBS", "RNTRC", "tpUnid", "xMunIni", "xMunFim", "xMunEnv",
        "tpMed", "cUnid", "CRT", "fone", "CEP", "cMun", "cPais", "NCM", "CEST", "EXTIPI", "CFOP", "xLocalidade",
    };

    static readonly string Alnum = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789ÁÉÍÓÚÂÊÔÃÕÇáéíóúâêôãõçàÀüÜ";

    static string Texto(Random r, int max)
    {
        int len = r.Next(10) switch { < 4 => r.Next(1, Math.Min(max, 12) + 1), < 7 => max, _ => r.Next(1, max + 1) };
        bool latin1 = r.Next(4) == 0;       // 25%: qualquer caractere de 0x21 a 0xFF, menos os de controle C1
        bool semEspaco = r.Next(5) == 0;    // 20%: uma palavra só, que tem de ser quebrada no meio
        bool quebras = false;               // TString não aceita quebra de linha (0x0A)
        var sb = new StringBuilder();
        while (sb.Length < len)
        {
            char c;
            int k = r.Next(100);
            if (!semEspaco && k < 15) c = ' ';
            else if (quebras && k < 18) c = '\n';
            else if (latin1) { do c = (char)r.Next(0x21, 0x100); while (c >= 0x7F && c <= 0xA0 || c == 0xAD); }
            else c = Alnum[r.Next(Alnum.Length)];
            sb.Append(c);
        }
        var s = sb.ToString().Trim(' ', '\n');
        return s.Length == 0 ? "X" : s;
    }

    static string Decimal(Random r, string tag, string original)
    {
        int casas = original.Length - original.IndexOf('.') - 1;
        int inteiros = tag switch
        {
            "qCom" or "qTrib" or "vUnCom" or "vUnTrib" => 11,
            "pesoL" or "pesoB" => 12,
            _ when tag.StartsWith("p") => 3,
            _ when tag.StartsWith("v") => 13,
            _ => Math.Max(1, original.IndexOf('.')),
        };
        int dig = r.Next(10) switch { < 5 => r.Next(1, 4), < 8 => inteiros, _ => r.Next(1, inteiros + 1) };
        var sb = new StringBuilder();
        sb.Append(dig == 1 ? (char)('0' + r.Next(10)) : (char)('1' + r.Next(9)));
        for (int i = 1; i < dig; i++) sb.Append((char)('0' + r.Next(10)));
        if (casas > 0) { sb.Append('.'); for (int i = 0; i < casas; i++) sb.Append((char)('0' + r.Next(10))); }
        return sb.ToString();
    }

    static void Replicar(Random r, XElement raiz, string nome, int max, string contador = null)
    {
        var e = raiz.Descendants().FirstOrDefault(x => x.Name.LocalName == nome && (nome != "infNFe" || x.Parent?.Name.LocalName == "infDoc"));
        if (e == null || r.Next(3) != 0) return;
        int total = r.Next(4) == 0 ? max : r.Next(1, Math.Max(2, max / 4));
        var irmaos = e.Parent.Elements(e.Name).Count();
        var ultimo = e.Parent.Elements(e.Name).Last();
        for (int i = irmaos; i < total; i++)
        {
            var copia = new XElement(e);
            if (contador != null) copia.SetAttributeValue(contador, i + 1);
            ultimo.AddAfterSelf(copia);
            ultimo = copia;
        }
    }

    // Leiaute 2026 (NT 2025.001): CNPJ alfanumérico do emitente, com a chave refeita (DV módulo 11 sobre ASCII-48).
    static string CnpjAlfanumerico(Random r, string xml)
    {
        var mChave = Regex.Match(xml, "Id=\"NFe(\\d{44})\"");
        var mCnpj = Regex.Match(xml, "<emit>\\s*<CNPJ>(\\d{14})</CNPJ>");
        if (!mChave.Success || !mCnpj.Success) return xml;
        const string a = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var raiz = new string(Enumerable.Range(0, 12).Select(_ => a[r.Next(a.Length)]).ToArray());
        string Dv(string s) { int soma = 0, peso = 2; for (int i = s.Length - 1; i >= 0; i--) { soma += (s[i] - 48) * peso; peso = peso == 9 ? 2 : peso + 1; } int d = 11 - soma % 11; return (d >= 10 ? 0 : d).ToString(); }
        var cnpj = raiz + Dv(raiz); cnpj += Dv(cnpj);
        var antiga = mChave.Groups[1].Value;
        var nova = antiga.Substring(0, 6) + cnpj + antiga.Substring(20, 23);
        nova += Dv(nova);
        return xml.Replace(antiga, nova).Replace("<CNPJ>" + mCnpj.Groups[1].Value + "</CNPJ>", "<CNPJ>" + cnpj + "</CNPJ>");
    }

    public static string Mutar(Random r, string tipo, string xml)
    {
        if (tipo == "NFE" && r.Next(5) == 0) xml = CnpjAlfanumerico(r, xml);
        var doc = XElement.Parse(xml);

        Replicar(r, doc, "det", r.Next(10) == 0 ? 990 : 120, "nItem");
        Replicar(r, doc, "dup", 120);
        Replicar(r, doc, "vol", 30);
        Replicar(r, doc, "infNFe", 200);   // CT-e: documentos originários
        Replicar(r, doc, "Comp", 30);      // CT-e: componentes do valor
        Replicar(r, doc, "infQ", 30);
        Replicar(r, doc, "pag", 1);
        Replicar(r, doc, "detPag", 100);

        // 10%: todos os campos de texto no tamanho máximo; nos demais, cada campo muda com 40% de chance.
        bool tudoMaximo = r.Next(10) == 0;
        foreach (var e in doc.Descendants().Where(x => !x.HasElements).ToList())
        {
            var tag = e.Name.LocalName;
            if (Fixos.Contains(tag) || e.Ancestors().Any(a => a.Name.LocalName is "Signature" or "infNFeSupl" or "infCTeSupl" or "protNFe" or "protCTe")) continue;
            var v = e.Value;
            if (Regex.IsMatch(v, "^\\d+\\.\\d+$")) { if (r.Next(10) < 4) e.Value = Decimal(r, tag, v); continue; }
            if (!v.Any(char.IsLetter) || v.Length <= 3 || Regex.IsMatch(v, "^\\d{4}-\\d{2}-\\d{2}")) continue;
            if (!tudoMaximo && r.Next(10) >= 4) continue;
            int max = Max.TryGetValue(tag, out var m) ? m : v.Length;
            // Limites do schema do CT-e que diferem dos da NF-e.
            var pai = e.Parent?.Name.LocalName;
            if (pai == "Comp" && tag == "xNome") max = 15;
            if (tag == "tpMed") max = 20;
            if (tag == "xCampo") max = 20;
            if (pai is "ObsCont" or "ObsFisco" && tag == "xTexto") max = 160;
            e.Value = tudoMaximo ? Texto(new Random(r.Next()), max).PadRight(max, 'W').Substring(0, max).TrimEnd() : Texto(r, max);
        }
        return doc.ToString(SaveOptions.DisableFormatting);
    }

    static string Rodar(string exe, string argumentos)
    {
        var psi = new ProcessStartInfo(exe, argumentos) { RedirectStandardOutput = true, UseShellExecute = false, StandardOutputEncoding = Encoding.UTF8 };
        using var p = Process.Start(psi);
        var s = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return s;
    }

    public static string Norm(string s)
    {
        var sb = new StringBuilder();
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
        }
        return sb.ToString();
    }

    static readonly Dictionary<string, string[]> Campos = new()
    {
        ["NFE"] = new[] { "emit/xNome", "emit/xFant", "dest/xNome", "prod/xProd", "prod/cProd", "infAdic/infCpl", "infAdic/infAdFisco", "det/infAdProd", "transporta/xNome", "enderEmit/xLgr", "enderDest/xLgr", "enderDest/xBairro", "dup/nDup", "vol/esp", "vol/marca", "ide/natOp" },
        ["NFCE"] = new[] { "emit/xNome", "prod/xProd", "infAdic/infCpl" },
        ["CTE"] = new[] { "emit/xNome", "rem/xNome", "dest/xNome", "exped/xNome", "receb/xNome", "compl/xObs", "infCarga/proPred" },
        ["NFSE"] = new[] { "emit/xNome", "prest/xNome", "toma/xNome", "cServ/xDescServ", "infCompl/xInfComp" },
        ["EVENTO"] = new[] { "detEvento/xCorrecao", "detEvento/xJust" },
    };

    // Rótulos que o DANFE acrescenta a uma linha de endereço; não vêm de campo do XML.
    static readonly HashSet<string> Rotulos = new() { "CEP", "FONE", "FAX", "TEL", "CNPJ", "CPF", "IE", "UF" };

    static readonly (string, int)[] MinimosNfe =
    {
        ("emit/xNome", 12), ("emit/xFant", 12),                                                   // 3.7.6
        ("enderEmit/xLgr", 8), ("enderEmit/xBairro", 8), ("enderEmit/xMun", 8), ("enderEmit/xCpl", 8),
        ("prod/xProd", 6), ("prod/cProd", 6), ("det/infAdProd", 6),                              // 3.7.7
        ("infAdic/infCpl", 6), ("infAdic/infAdFisco", 6),                                        // 3.7.8
        ("dest/xNome", 10), ("enderDest/xLgr", 10), ("enderDest/xBairro", 10), ("enderDest/xMun", 10), // 3.7.9
        ("ide/natOp", 10), ("transporta/xNome", 10), ("transporta/xEnder", 10), ("vol/esp", 10), ("vol/marca", 10),
        ("dup/nDup", 10),
    };

    /// <summary>
    /// Texto longo que o PDF interrompe: palavra quebrada entre linhas, continuação na folha seguinte (com rodapé e
    /// cabeçalho no meio) ou outro quadro intercalado na extração ("RESERVADO AO FISCO"). O token está presente quando
    /// pode ser dividido, em ordem, em trechos que aparecem no texto, todos com 8 ou mais caracteres (um trecho
    /// aleatório desse tamanho não aparece por acaso). Só o primeiro e o último podem ser curtos: são as pontas que
    /// sobram numa troca de linha ou de folha. Um pedaço que falta no meio gera trechos curtos no meio e reprova.
    /// </summary>
    static bool EmTrechos(string token, string tudo)
    {
        var trechos = new List<int>();
        int i = 0;
        while (i < token.Length)
        {
            int lo = 0, hi = token.Length - i;
            while (lo < hi)
            {
                int m = (lo + hi + 1) / 2;
                if (tudo.Contains(token.Substring(i, m))) lo = m; else hi = m - 1;
            }
            if (lo == 0) return false;
            trechos.Add(lo);
            i += lo;
        }
        for (int k = 1; k < trechos.Count - 1; k++)
            if (trechos[k] < 8) return false;
        return trechos.Count == 1 || (trechos[0] >= 8 || trechos[^1] >= 8);
    }

    /// <summary>
    /// Mínimo do campo para este elemento. Os grupos vol depois do 5º vão para as informações complementares
    /// (TransportadoraViewModel.LinhasVolumesNoQuadro), onde o mínimo é 6 pt (MOC 3.7.8).
    /// </summary>
    static int MinimoDoElemento(string campo, int minimo, XElement e)
    {
        if (campo.StartsWith("vol/"))
        {
            var vol = e.Parent;
            int indice = vol.ElementsBeforeSelf().Count(x => x.Name.LocalName == "vol");
            if (indice >= DanfeSharp.Next.Modelo.TransportadoraViewModel.LinhasVolumesNoQuadro) return 6;
        }
        return minimo;
    }

    /// <summary>
    /// Controle negativo das tolerâncias do verificador: o que está partido passa, o que falta continua falhando.
    /// </summary>
    public static void AutoTeste()
    {
        var r = new Random(1);
        string Aleat(int n) => new string(Enumerable.Range(0, n).Select(_ => "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[r.Next(36)]).ToArray());
        int falhas = 0;
        void Conferir(string nome, bool esperado, bool obtido) { if (esperado != obtido) falhas++; Console.WriteLine($"{(esperado == obtido ? "ok   " : "FALHA")} {nome}: esperado {esperado}, obtido {obtido}"); }

        var token = Aleat(400);
        var ruido = Aleat(3000);
        Conferir("inteiro", true, EmTrechos(token, ruido + token + ruido));
        Conferir("partido entre folhas", true, EmTrechos(token, ruido + token[..250] + "RESERVADOAOFISCOFOLHA23" + ruido + token[250..]));
        Conferir("partido em linhas com quadro intercalado", true, EmTrechos(token, string.Concat(Enumerable.Range(0, 8).Select(i => token.Substring(i * 50, 50) + "RESERVADOAOFISCO"))));
        Conferir("faltando 20 caracteres no meio", false, EmTrechos(token, ruido + token[..190] + token[210..] + ruido));
        Conferir("faltando o fim", false, EmTrechos(token, ruido + token[..360]));
        Conferir("ausente", false, EmTrechos(token, ruido + Aleat(3000)));
        Console.WriteLine(falhas == 0 ? "autoteste ok" : $"autoteste com {falhas} falha(s)");
    }

    static List<string> ConferirTexto(string tipo, XElement doc, string pdfTexto)
    {
        var palavras = new HashSet<string>(pdfTexto.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Select(Norm));
        var tudo = Norm(pdfTexto);
        var faltas = new List<string>();
        foreach (var c in Campos[tipo])
        {
            var p = c.Split('/');
            foreach (var e in doc.Descendants().Where(e => e.Name.LocalName == p[1] && e.Parent?.Name.LocalName == p[0]))
            {
                // MOC 3.7.6: "razão social e/ou nome fantasia" — o DANFE pode mostrar só o nome fantasia.
                var fant = e.Parent.Elements().FirstOrDefault(x => x.Name.LocalName == "xFant")?.Value;
                if (c == "emit/xNome" && !string.IsNullOrWhiteSpace(fant)) continue;
                // NT 008 da DANFSe: o quadro "Emitente da NFS-e" vem de /infDPS/prest; o emit só quando a DPS não traz o nome.
                if (tipo == "NFSE" && c == "emit/xNome" && doc.Descendants().Any(x => x.Name.LocalName == "xNome" && x.Parent?.Name.LocalName == "prest")) continue;
                // ";" vira quebra de linha nas informações complementares (MOC 3.1.8): também separa palavras.
                var tokens = e.Value.Split(new[] { ' ', '\t', '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(Norm).Where(t => t.Length >= 4).Distinct().ToList();
                var ausentes = tokens.Where(t => !palavras.Contains(t) && !tudo.Contains(t) && !EmTrechos(t, tudo)).ToList();
                if (ausentes.Count > 0) faltas.Add($"{c}: {ausentes.Count}/{tokens.Count} ({string.Join(" ", ausentes.Take(3))})");
            }
        }

        if (tipo == "NFE")
        {
            // MOC 3.1.2: chave de acesso impressa (em grupos de 4).
            var chave = Regex.Match(doc.ToString(), "Id=\"NFe([0-9A-Z]{44})\"").Groups[1].Value;
            if (chave.Length == 44 && !pdfTexto.Contains(string.Join(" ", Enumerable.Range(0, 11).Select(i => chave.Substring(i * 4, 4)))))
                faltas.Add("chave de acesso em grupos de 4");
            // Itens: todos os códigos de produto aparecem (nenhum item perdido entre folhas).
            int itens = doc.Descendants().Count(e => e.Name.LocalName == "det");
            var folhas = Regex.Matches(pdfTexto, "Folha (\\d+)/(\\d+)").Select(m => (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value))).ToList();
            int paginas = pdfTexto.Count(ch => ch == '\f');
            if (folhas.Count != paginas || folhas.Select((f, i) => f.Item1 != i + 1 || f.Item2 != paginas).Any(x => x))
                faltas.Add($"numeração de folhas ({folhas.Count} 'Folha n/m' em {paginas} folhas)");
        }
        return faltas;
    }

    // Sobreposição, texto fora da folha, fontes pequenas e tamanho do nome do emitente (MOC 3.7.2, 3.7.3 e 3.7.6).
    static List<string> ConferirVisual(string pdf, string bin, string tipo, XElement doc)
    {
        var r = new List<string>();
        var bbox = Rodar(Path.Combine(bin, "pdftotext.exe"), $"-bbox -enc UTF-8 \"{pdf}\" -");
        var rxPagina = new Regex("<page width=\"([\\d.]+)\" height=\"([\\d.]+)\">");
        var rxPalavra = new Regex("<word xMin=\"([\\d.\\-]+)\" yMin=\"([\\d.\\-]+)\" xMax=\"([\\d.\\-]+)\" yMax=\"([\\d.\\-]+)\">([^<]*)</word>");
        double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
        int np = 0;
        foreach (var pg in bbox.Split("</page>"))
        {
            var mp = rxPagina.Match(pg);
            if (!mp.Success) continue;
            np++;
            double w = D(mp.Groups[1].Value), h = D(mp.Groups[2].Value);
            if (tipo is "NFE" or "CTE" or "EVENTO" && !(Math.Abs(Math.Min(w, h) - 595.3) < 2 && Math.Abs(Math.Max(w, h) - 841.9) < 2))
                r.Add($"FOLHA_NAO_A4 p{np} {w:0}x{h:0}");
            var ps = rxPalavra.Matches(pg).Select(m => (x0: D(m.Groups[1].Value), y0: D(m.Groups[2].Value), x1: D(m.Groups[3].Value), y1: D(m.Groups[4].Value), t: System.Net.WebUtility.HtmlDecode(m.Groups[5].Value))).OrderBy(p => p.x0).ToList();
            foreach (var p in ps.Where(p => p.x0 < -0.5 || p.y0 < -0.5 || p.x1 > w + 0.5 || p.y1 > h + 0.5).Take(2))
                r.Add($"FORA_DA_PAGINA p{np} '{p.t}'");
            int achados = 0;
            for (int i = 0; i < ps.Count && achados < 3; i++)
                for (int j = i + 1; j < ps.Count && ps[j].x0 < ps[i].x1 && achados < 3; j++)
                {
                    var (a, b) = (ps[i], ps[j]);
                    double ix = Math.Min(a.x1, b.x1) - Math.Max(a.x0, b.x0), iy = Math.Min(a.y1, b.y1) - Math.Max(a.y0, b.y0);
                    if (ix <= 0 || iy <= 0) continue;
                    if (ix * iy > 0.2 * Math.Min((a.x1 - a.x0) * (a.y1 - a.y0), (b.x1 - b.x0) * (b.y1 - b.y0)))
                    {
                        // A marca d'água de homologação fica por cima de propósito.
                        if (new[] { a.t, b.t }.Any(t => t is "SEM" or "VALOR" or "FISCAL" or "AMBIENTE" or "DE" or "HOMOLOGAÇÃO")) continue;
                        r.Add($"SOBREPOSICAO p{np} '{a.t}' x '{b.t}'");
                        achados++;
                    }
                }
        }

        var x = Rodar(Path.Combine(bin, "pdftohtml.exe"), $"-xml -i -stdout -zoom 1 -q \"{pdf}\"");
        var fontes = Regex.Matches(x, "<fontspec id=\"(\\d+)\" size=\"(-?\\d+)\"").ToDictionary(m => m.Groups[1].Value, m => int.Parse(m.Groups[2].Value));
        var textos = Regex.Matches(x, "<text top=\"(\\d+)\" left=\"(\\d+)\"[^>]*font=\"(\\d+)\"[^>]*>(.*?)</text>").Select(m => (t: fontes.GetValueOrDefault(m.Groups[3].Value), s: Regex.Replace(m.Groups[4].Value, "<[^>]+>", ""), pos: m.Groups[2].Value + "," + m.Groups[1].Value)).ToList();
        var pequenos = textos.Where(t => t.t < 5).Select(t => t.s).Distinct().Take(3).ToList();
        if (pequenos.Count > 0) r.Add("FONTE_MENOR_5PT " + string.Join(" | ", pequenos));

        if (tipo == "NFE")
        {
            // MOC 3.7.6 a 3.7.9: tamanho mínimo do conteúdo, campo a campo (pdftohtml arredonda para inteiro).
            // O mesmo texto pode estar em mais de um campo (transporte próprio: o emitente também é o transportador;
            // emitente e destinatário iguais); o trecho impresso vale pelo menor mínimo entre os campos que o contêm.
            var valores = new List<(string valor, int minimo)>();
            // Só campos de dados (8 pt ou mais): textos livres de 6 pt (infCpl, xProd...) podem repetir qualquer coisa e
            // mascarariam um nome impresso pequeno.
            foreach (var (campo, minimo) in MinimosNfe.Where(m => m.Item2 >= 8))
            {
                var p = campo.Split('/');
                foreach (var e in doc.Descendants().Where(e => e.Name.LocalName == p[1] && e.Parent?.Name.LocalName == p[0]))
                    if (MinimoDoElemento(campo, minimo, e) >= 8) valores.Add((Norm(e.Value), minimo));
            }
            // Endereço do emitente impresso numa linha só (logradouro, número, complemento, bairro...): 8 pt (3.7.6).
            foreach (var end in doc.Descendants().Where(e => e.Name.LocalName == "enderEmit"))
                valores.Add((Norm(string.Concat(end.Elements().Select(x => x.Value))), 8));
            // Locais de retirada e de entrega: quadros próprios, demais campos (3.7.9).
            foreach (var e in doc.Descendants().Where(e => e.Name.LocalName == "xNome" && (e.Parent?.Name.LocalName == "retirada" || e.Parent?.Name.LocalName == "entrega")))
                valores.Add((Norm(e.Value), 10));

            foreach (var (campo, minimo) in MinimosNfe)
            {
                var p = campo.Split('/');
                foreach (var e in doc.Descendants().Where(e => e.Name.LocalName == p[1] && e.Parent?.Name.LocalName == p[0]).Take(40))
                {
                    var valor = Norm(e.Value);
                    if (valor.Contains("HOMOLOGACAO")) continue;
                    int minimoCampo = MinimoDoElemento(campo, minimo, e);
                    var trechos = textos.Where(t => { var n = Norm(t.s); return int.Parse(t.pos.Split(',')[1]) >= 75 && n.Length >= System.Math.Min(10, valor.Length) && n.Length >= 6 && !t.s.StartsWith("RECEBEMOS", StringComparison.OrdinalIgnoreCase) && !t.s.StartsWith("Recebemos") && n.Any(char.IsLetter) && n.Distinct().Count() >= 4 && valor.Contains(n); }).ToList();
                    // Por palavra: uma linha impressa pode juntar partes de campos diferentes (bairro e CEP do emitente);
                    // cada palavra vale pelo menor mínimo entre os campos que a contêm, e a linha pela palavra mais exigente.
                    int Efetivo((int t, string s, string pos) tr)
                    {
                        var n = Norm(tr.s);
                        var inteiro = valores.Where(v => v.valor.Contains(n)).Select(v => v.minimo).ToList();
                        var porPalavra = tr.s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Select(Norm)
                            .Where(w => w.Length >= 3 && !Rotulos.Contains(w))
                            .Select(w => valores.Where(v => v.valor.Contains(w)).Select(v => v.minimo).DefaultIfEmpty(-1).Min())
                            .Where(m => m >= 0).ToList();
                        // A linha pode vir inteira de um campo ou montada de vários: vale a leitura de menor mínimo.
                        var candidatos = new List<int>();
                        if (inteiro.Count > 0) candidatos.Add(inteiro.Min());
                        if (porPalavra.Count > 0) candidatos.Add(porPalavra.Max());
                        return candidatos.Count > 0 ? candidatos.Min() : minimoCampo;
                    }
                    var abaixo = trechos.Where(tr => tr.t < System.Math.Min(minimoCampo, Efetivo(tr))).ToList();
                    if (abaixo.Count > 0)
                    {
                        var menor = abaixo.OrderBy(t => t.t).First(); r.Add($"FONTE {campo} {menor.t}pt (mín. {System.Math.Min(minimoCampo, Efetivo(menor))}) em ({menor.pos}) '{menor.s}'");
                        break;
                    }
                }
            }
        }
        return r;
    }

    static DocumentoAuxiliar Criar(Random r, string tipo, string xml)
    {
        switch (tipo)
        {
            case "NFE":
                var m = DanfeViewModelCreator.CriarDeStringXml(xml);
                m.ExibirLeiauteReformaTributaria = r.Next(2) == 0;
                m.Orientacao = r.Next(4) == 0 ? Orientacao.Paisagem : Orientacao.Retrato;
                m.QuantidadeCanhotos = r.Next(6) == 0 ? 0 : 1;
                return new Danfe(m);
            case "NFCE": return new Danfce(DanfceViewModelCreator.CriarDeStringXml(xml));
            case "CTE": return new Dacte(DacteViewModelCreator.CriarDeStringXml(xml));
            case "NFSE": return new Danfse(DanfseViewModelCreator.CriarDeStringXml(xml));
            default: return new DocumentoEvento(EventoViewModelCreator.CriarDeStringXml(xml));
        }
    }

    public static void Executar(string amostras, string resultadoCsv, string saida, string bin, int casos, int semente)
    {
        Directory.CreateDirectory(saida);
        // Bases: as amostras que geraram sem erro no teste massivo (uma por arquivo e tipo).
        var bases = File.ReadAllLines(resultadoCsv).Skip(1).Select(l => l.Split(';')).Where(c => c[3] == "OK" && c[2] != "fsda-sint")
            .Select(c => (arq: Path.Combine(amostras, c[0]), tipo: c[1])).Distinct().ToList();
        Console.WriteLine($"Bases: {bases.Count}");
        var linhas = new List<string> { "caso;semente;base;tipo;status;paginas;detalhe" };

        for (int i = 0; i < casos; i++)
        {
            int s = semente + i;
            var r = new Random(s);
            var (arq, tipo) = bases[r.Next(bases.Count)];
            string status = "OK", detalhe = "";
            int paginas = 0;
            var pdf = Path.Combine(saida, $"{s:000000}_{tipo}.pdf");
            string xml = null;
            try
            {
                xml = Mutar(r, tipo, File.ReadAllText(arq));
                var raizNome = XElement.Parse(xml).Name.LocalName;
                if (tipo == "NFE" && raizNome == "NFe") xml = new XElement(XName.Get("nfeProc", "http://www.portalfiscal.inf.br/nfe"), new XAttribute("versao", "4.00"), XElement.Parse(xml)).ToString();
                if (tipo == "CTE" && raizNome == "CTe") xml = new XElement(XName.Get("cteProc", "http://www.portalfiscal.inf.br/cte"), new XAttribute("versao", "4.00"), XElement.Parse(xml)).ToString();
                using (var d = Criar(r, tipo, xml)) { d.Gerar(); d.Salvar(pdf); }
                var txt = Rodar(Path.Combine(bin, "pdftotext.exe"), $"-raw -enc UTF-8 \"{pdf}\" -");
                paginas = txt.Count(c => c == '\f');
                var doc = XElement.Parse(xml);
                var problemas = ConferirTexto(tipo, doc, txt).Select(p => "TEXTO: " + p).Concat(ConferirVisual(pdf, bin, tipo, doc)).ToList();
                if (problemas.Count > 0) { status = "FALHA"; detalhe = string.Join(" | ", problemas); }
            }
            catch (Exception e)
            {
                status = "ERRO";
                var pilha = e.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("DanfeSharp"))?.Trim() ?? "";
                detalhe = e.GetType().Name + ": " + e.Message + (e.InnerException != null ? " <- " + e.InnerException.Message : "") + " @ " + pilha;
            }
            if (status != "OK" && xml != null) File.WriteAllText(Path.ChangeExtension(pdf, ".xml"), xml);
            else if (status == "OK" && File.Exists(pdf) && r.Next(20) != 0) File.Delete(pdf);   // guarda 5% dos que passaram
            linhas.Add(string.Join(";", i, s, Path.GetFileName(arq), tipo, status, paginas, detalhe.Replace(";", ",").Replace("\r", " ").Replace("\n", " ")));
            Console.WriteLine($"{s} {status,-6} {tipo,-6} {paginas,3}p {Path.GetFileName(arq)} {(detalhe.Length > 150 ? detalhe.Substring(0, 150) : detalhe)}");
        }
        File.WriteAllLines(Path.Combine(saida, $"aleatorio_{semente}.csv"), linhas, new UTF8Encoding(true));
    }
}
