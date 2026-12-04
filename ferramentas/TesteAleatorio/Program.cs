using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using DanfeSharp.Next;
using DanfeSharp.Next.CTe;
using DanfeSharp.Next.Eventos;
using DanfeSharp.Next.Modelo;
using DanfeSharp.Next.NFCe;
using DanfeSharp.Next.NFSe;

// Uso: Massivo <pasta-amostras> <pasta-saida> <pdftotext.exe>
//      Massivo analisar <pasta-pdfs> <pasta-bin-poppler>
if (args[0] == "um") { Um.Executar(args[1]); return; }
if (args[0] == "autoteste") { Aleatorio.AutoTeste(); return; }
if (args[0] == "aleatorio") { Aleatorio.Executar(args[1], args[2], args[3], args[4], int.Parse(args[5]), int.Parse(args[6])); return; }
if (args[0] == "analisar") { Analise.Executar(args[1], args[2]); return; }
var raiz = args[0];
var saida = args[1];
var pdftotext = args[2];
Directory.CreateDirectory(saida);

var vistos = new HashSet<string>();
var controle = new List<(string tipo, string xml, string txt)>();
var linhas = new List<string> { "arquivo;tipo;variante;status;paginas;ms;detalhe" };

var arquivos = Directory.EnumerateFiles(raiz, "*.*", SearchOption.AllDirectories)
    .Where(f => f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
    .OrderBy(f => f, StringComparer.Ordinal).ToList();

int n = 0;
foreach (var arq in arquivos)
{
    string texto;
    try { texto = File.ReadAllText(arq); } catch { continue; }
    var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(texto)));
    if (!vistos.Add(hash)) continue;

    XDocument doc;
    try { doc = XDocument.Parse(texto); } catch { continue; }

    var rel = Path.GetRelativePath(raiz, arq);
    foreach (var (tipo, variante, xml) in Classificar(doc))
    {
        n++;
        var nomePdf = Path.Combine(saida, $"{n:0000}_{tipo}_{variante}_{Sanitizar(Path.GetFileNameWithoutExtension(arq))}.pdf");
        var sw = Stopwatch.StartNew();
        string status = "OK", detalhe = "";
        int paginas = 0;
        try
        {
            using (var d = Criar(tipo, variante, xml, arq))
            {
                d.Gerar();
                d.Salvar(nomePdf);
            }
            var txt = ExtrairTexto(nomePdf);
            paginas = txt.Count(c => c == '\f');
            var faltas = VerificarTexto(tipo, XDocument.Parse(xml), txt);
            if (faltas.Count > 0) { status = "TEXTO_AUSENTE"; detalhe = string.Join(" | ", faltas); }
            else controle.Add((tipo, xml, txt));
        }
        catch (Exception e)
        {
            status = "ERRO";
            var ex = e;
            var partes = new List<string>();
            while (ex != null) { partes.Add(ex.GetType().Name + ": " + ex.Message); ex = ex.InnerException; }
            var pilha = e.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("DanfeSharp"))?.Trim() ?? "";
            detalhe = string.Join(" <- ", partes) + " @ " + pilha;
        }
        linhas.Add(string.Join(";", rel, tipo, variante, status, paginas, sw.ElapsedMilliseconds, detalhe.Replace(";", ",").Replace("\r", " ").Replace("\n", " ")));
        Console.WriteLine($"{n:0000} {status,-13} {tipo,-6} {variante,-9} {rel}");
    }
}

File.WriteAllLines(Path.Combine(saida, "resultado.csv"), linhas, new UTF8Encoding(true));
Console.WriteLine("Total: " + n);

// Teste de mutação do verificador: em cada campo conferido, acrescenta ao XML uma palavra que não está no PDF.
// O verificador tem de acusar todas; se não acusar, ele não está conferindo aquele campo.
int testados = 0, detectados = 0;
var naoDetectados = new List<string>();
foreach (var c in controle)
{
    var docOriginal = XDocument.Parse(c.xml);
    foreach (var campo in Campos(c.tipo))
    {
        var p = campo.Split('/');
        var alvo = docOriginal.Descendants().FirstOrDefault(e => e.Name.LocalName == p[1] && e.Parent?.Name.LocalName == p[0]);
        if (alvo == null) continue;
        var mutado = new XDocument(docOriginal);
        var e2 = mutado.Descendants().First(e => e.Name.LocalName == p[1] && e.Parent?.Name.LocalName == p[0]);
        e2.Value = e2.Value + " ZQXJMUTACAO";
        testados++;
        if (VerificarTexto(c.tipo, mutado, c.txt).Any(f => f.Contains("ZQXJMUTACAO"))) detectados++;
        else naoDetectados.Add(c.tipo + " " + campo);
    }
}
Console.WriteLine($"Mutação: {detectados} de {testados} detectadas");
foreach (var x in naoDetectados.Distinct().Take(10)) Console.WriteLine("  não detectado: " + x);

static string Sanitizar(string s)
{
    var sb = new StringBuilder();
    foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
    var r = sb.ToString();
    return r.Length > 60 ? r.Substring(0, 60) : r;
}

static IEnumerable<(string tipo, string variante, string xml)> Classificar(XDocument doc)
{
    var r = doc.Root;
    var nome = r.Name.LocalName;
    XNamespace nfe = "http://www.portalfiscal.inf.br/nfe";
    XNamespace cte = "http://www.portalfiscal.inf.br/cte";

    string Mod(XElement e) => e.Descendants().FirstOrDefault(x => x.Name.LocalName == "mod")?.Value;

    if (nome == "nfeProc" || nome == "NFe")
    {
        var mod = Mod(r);
        var xml = doc.ToString();
        if (mod == "55")
        {
            if (nome == "NFe") xml = new XElement(nfe + "nfeProc", new XAttribute("versao", "4.00"), r).ToString();
            var v = nome == "NFe" ? "semprot" : "proc";
            yield return ("NFE", v + "-rtc", xml);
            yield return ("NFE", v + "-ant", xml);

            // Variante sintética em contingência FS-DA (tpEmis 5, sem protNFe), para exercitar o item 3.9.2 do MOC.
            var sint = XElement.Parse(xml);
            var ide = sint.Descendants().FirstOrDefault(e => e.Name.LocalName == "ide");
            var tp = ide?.Elements().FirstOrDefault(e => e.Name.LocalName == "tpEmis");
            if (tp != null && tp.Value == "1")
            {
                tp.Value = "5";
                ide.Add(new XElement(ide.Name.Namespace + "dhCont", "2026-12-01T10:00:00-03:00"),
                        new XElement(ide.Name.Namespace + "xJust", "Teste sintetico de contingencia FS-DA gerado pelo teste massivo"));
                sint.Elements().Where(e => e.Name.LocalName == "protNFe").Remove();
                yield return ("NFE", "fsda-sint", sint.ToString());
            }
        }
        else if (mod == "65") yield return ("NFCE", nome == "NFe" ? "semprot" : "proc", xml);
    }
    else if (nome == "cteProc" || nome == "CTe")
    {
        if (Mod(r) != "57") yield break;
        var xml = nome == "CTe" ? new XElement(cte + "cteProc", new XAttribute("versao", "4.00"), r).ToString() : doc.ToString();
        yield return ("CTE", nome == "CTe" ? "semprot" : "proc", xml);
    }
    else if (nome == "NFSe" && r.Name.NamespaceName.Contains("sped.fazenda.gov.br/nfse"))
        yield return ("NFSE", "nac", doc.ToString());
    else if (nome == "procEventoNFe")
        yield return ("EVENTO", "proc", doc.ToString());
}

static DocumentoAuxiliar Criar(string tipo, string variante, string xml, string arq)
{
    switch (tipo)
    {
        case "NFE":
            var m = DanfeViewModelCreator.CriarDeStringXml(xml);
            m.ExibirLeiauteReformaTributaria = !variante.EndsWith("-ant");

            // EPEC: o protocolo vem do XML do evento 110140, procurado na mesma pasta da NF-e.
            if (m.IsContingenciaEpec && string.IsNullOrWhiteSpace(m.ProtocoloAutorizacao))
            {
                var evento = Directory.GetFiles(Path.GetDirectoryName(arq), "*.xml")
                    .Select(f => File.ReadAllText(f))
                    .FirstOrDefault(t => t.Contains("procEventoNFe") && t.Contains("<tpEvento>110140</tpEvento>") && t.Contains(m.ChaveAcesso));
                if (evento != null) DanfeViewModelCreator.DefinirProtocoloEpec(m, evento);
            }

            return new Danfe(m);
        case "NFCE": return new Danfce(DanfceViewModelCreator.CriarDeStringXml(xml));
        case "CTE": return new Dacte(DacteViewModelCreator.CriarDeStringXml(xml));
        case "NFSE": return new Danfse(DanfseViewModelCreator.CriarDeStringXml(xml));
        case "EVENTO": return new DocumentoEvento(EventoViewModelCreator.CriarDeStringXml(xml));
    }
    throw new NotSupportedException(tipo);
}

string ExtrairTexto(string pdf)
{
    var psi = new ProcessStartInfo(pdftotext, $"-raw -enc UTF-8 \"{pdf}\" -") { RedirectStandardOutput = true, UseShellExecute = false, StandardOutputEncoding = Encoding.UTF8 };
    using var p = Process.Start(psi);
    var s = p.StandardOutput.ReadToEnd();
    p.WaitForExit();
    return s;
}

static string Norm(string s)
{
    var d = s.Normalize(NormalizationForm.FormD);
    var sb = new StringBuilder();
    foreach (var c in d)
    {
        if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
        if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
    }
    return sb.ToString();
}

static string[] Campos(string tipo) => tipo switch
{
    "NFE" => new[] { "emit/xNome", "dest/xNome", "prod/xProd", "infAdic/infCpl", "infAdic/infAdFisco", "det/infAdProd", "transporta/xNome", "entrega/xLgr" },
    "NFCE" => new[] { "emit/xNome", "prod/xProd", "infAdic/infCpl" },
    "CTE" => new[] { "emit/xNome", "rem/xNome", "dest/xNome", "exped/xNome", "receb/xNome", "compl/xObs", "infCarga/proPred" },
    "NFSE" => new[] { "emit/xNome", "toma/xNome", "cServ/xDescServ", "infCompl/xInfComp" },
    "EVENTO" => new[] { "detEvento/xCorrecao", "detEvento/xJust" },
    _ => Array.Empty<string>()
};

static List<string> VerificarTexto(string tipo, XDocument doc, string pdfTexto)
{
    var campos = Campos(tipo);
    var palavras = new HashSet<string>(pdfTexto.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Select(Norm));
    var tudo = Norm(pdfTexto);
    var faltas = new List<string>();

    // Contingência (MOC 7.0 Anexo II, itens 3.9.2 e 3.9.3): rótulo do campo 2 e aviso em destaque.
    var tpEmis = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "tpEmis")?.Value;
    if (tipo == "NFE" && (tpEmis == "2" || tpEmis == "5"))
    {
        if (!tudo.Contains("DADOSDANFE")) faltas.Add("contingencia: rótulo DADOS DA NF-E");
        if (!tudo.Contains("DANFEEMCONTINGENCIAFS")) faltas.Add("contingencia: aviso DANFE EM CONTINGÊNCIA");
    }
    if (tipo == "NFE" && tpEmis == "4" && !tudo.Contains("CONTINGENCIAEPEC")) faltas.Add("contingencia: aviso EPEC");
    foreach (var c in campos)
    {
        var p = c.Split('/');
        var elems = doc.Descendants().Where(e => e.Name.LocalName == p[1] && e.Parent?.Name.LocalName == p[0]);
        foreach (var e in elems)
        {
            var tokens = e.Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Select(Norm).Where(t => t.Length >= 4).Distinct().ToList();
            var ausentes = tokens.Where(t => !palavras.Contains(t) && !tudo.Contains(t)).ToList();
            if (ausentes.Count > 0)
                faltas.Add($"{c}: {ausentes.Count}/{tokens.Count} ({string.Join(" ", ausentes.Take(4))})");
        }
    }
    return faltas;
}
