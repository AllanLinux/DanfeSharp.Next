# DanfeSharp.Next

Biblioteca em C# que gera em PDF os documentos auxiliares dos documentos fiscais eletrônicos brasileiros a partir
do XML autorizado: DANFE da NF-e, DANFE NFC-e, documentos de eventos (carta de correção, cancelamento e outros),
DACTE do CT-e e DANFSe da NFS-e Nacional. Já traz o leiaute da Reforma Tributária, com IBS, CBS e Imposto Seletivo
(NT 2025.002 e NT 2026.010).

A biblioteca só gera o PDF: ela não emite, assina nem transmite documentos. Use-a junto com o sistema que emite as notas.

Este projeto é um fork do [DanfeSharp](https://github.com/SilverCard/DanfeSharp), criado por Ricardo Brito, e é
distribuído como o pacote `DanfeSharp.Next`. Os PDFs são escritos com a biblioteca [PDFsharp](https://www.pdfsharp.net/).

## Documentos suportados

| Documento | Classe | Observações |
|---|---|---|
| DANFE da NF-e (modelo 55) | `DanfeSharp.Next.Danfe` | Retrato e paisagem. Leiaute da Reforma Tributária (NT 2026.010) em todas as notas, com QR Code quando informado; o leiaute anterior fica disponível por opção |
| DANFE NFC-e (modelo 65) | `DanfeSharp.Next.NFCe.Danfce` | Bobina de 80 mm ou 58 mm, com QR Code e o bloco de tributos informativos do Manual 6.1. Aceita NFC-e em contingência offline, ainda sem protocolo |
| Eventos da NF-e e da NFC-e | `DanfeSharp.Next.Eventos.DocumentoEvento` | Carta de correção (CC-e), cancelamento, cancelamento por substituição e demais eventos |
| DACTE do CT-e 4.00 (modelo 57) | `DanfeSharp.Next.CTe.Dacte` | Com QR Code, IBS e CBS quando informados e documentos originários em várias folhas |
| DANFSe da NFS-e Nacional | `DanfeSharp.Next.NFSe.Danfse` | DANFSe v2.1 e DANFSe Especial v1.0 (NT 008 v1.03.01), com QR Code e os quadros de ISSQN, tributos federais, IBS/CBS e Simples Nacional |

## Instalação

O pacote está no [nuget.org](https://www.nuget.org/packages/DanfeSharp.Next):

```
dotnet add package DanfeSharp.Next
```

Ou, no Visual Studio, procure por `DanfeSharp.Next` no Gerenciador de Pacotes NuGet.

Para atualizar um projeto que já usa o pacote, rode o mesmo comando (ele instala a versão mais recente) ou use a aba
**Atualizações** do Gerenciador de Pacotes NuGet. As mudanças de cada versão estão nas
[Releases](https://github.com/AllanLinux/DanfeSharp.Next/releases).

> Atenção: o pacote `DanfeSharp`, sem o `.Next`, é o projeto original de 2017. Ele não tem a Reforma Tributária, a
> DANFSe nem os demais documentos.

### Migração da versão 3.x para a 4.0

A partir da 4.0, a DLL e os namespaces passaram a se chamar `DanfeSharp.Next`, para não entrar em conflito com o
DanfeSharp original quando os dois estão no mesmo sistema. Basta trocar os `using`:

| Até a 3.x | A partir da 4.0 |
|---|---|
| `using DanfeSharp;` | `using DanfeSharp.Next;` |
| `using DanfeSharp.Modelo;` | `using DanfeSharp.Next.Modelo;` |
| `DanfeSharp.dll` | `DanfeSharp.Next.dll` |

O mesmo vale para os demais namespaces (`CTe`, `NFCe`, `NFSe`, `Eventos` etc.). As classes e os métodos não mudaram.

### Alternativas pelo GitHub

Cada versão também é publicada no GitHub Packages e anexada às
[Releases](https://github.com/AllanLinux/DanfeSharp.Next/releases) do repositório.

**GitHub Packages:** o GitHub exige autenticação até para pacotes públicos. Crie um token clássico em
*Settings → Developer settings → Personal access tokens* com a permissão `read:packages` e registre a fonte uma vez:

```
dotnet nuget add source https://nuget.pkg.github.com/AllanLinux/index.json -n github-allanlinux -u SEU_USUARIO_GITHUB -p SEU_TOKEN
dotnet add package DanfeSharp.Next
```

No Linux e no macOS, acrescente `--store-password-in-clear-text` ao primeiro comando.

**Release, sem token:** baixe o `.nupkg` da página de Releases para uma pasta e use-a como fonte:

```
dotnet nuget add source C:\pacotes -n pacotes-locais
dotnet add package DanfeSharp.Next
```

## Plataformas

| Plataforma | Versão do PDFsharp | Fontes |
|---|---|---|
| .NET Framework 4.5.2 a 4.6.1 | 1.50 | Times New Roman instalada no Windows |
| .NET Framework 4.6.2 ou superior | 6.2.4 ou superior (veja abaixo) | Times New Roman instalada no Windows |
| .NET 8 ou superior (Windows, Linux e macOS) | 6.2.4 ou superior (veja abaixo) | Times New Roman ou Liberation Serif instaladas |

No .NET Framework 4.6.2 ou superior, o pacote usa o PDFsharp 6, o mesmo das aplicações que já o referenciam. Assim não
há conflito entre o PDFsharp 1.50 e o 6 na pasta `bin`, que antes causava `MissingMethodException`.

### Versão do PDFsharp 6

O pacote instala o PDFsharp 6.2.4. A partir da versão 6.5.0, o PDFsharp passou a ser distribuído sob a **AGPL-3.0** e
a verificar a licença ao gerar o PDF.

| PDFsharp | Licença | Funciona com o DanfeSharp.Next |
|---|---|---|
| 6.0 a 6.2.3 | MIT | Não: o pacote exige no mínimo a 6.2.4. Atualize para a 6.2.4 |
| **6.2.4** (recomendada) | **MIT** | Sim |
| 6.5.0 ou superior | **AGPL-3.0** ou licença comercial da empira | Sim, desde que a licença seja declarada antes de gerar o primeiro documento |

Os testes geram os mesmos PDFs com o PDFsharp 6.2.0, 6.2.4 e 6.5.0. A diferença da 6.5.0 é só de licença: sem a
declaração, a geração falha com `PdfSharpLicenseException`.

```csharp
// Somente com o PDFsharp 6.5.0 ou superior, uma vez no início do programa:
PdfSharp.PdfSharpLicense.SetAgplLicense();          // uso sob a AGPL (exige abrir o código do sistema)
// ou
PdfSharp.PdfSharpLicense.LoadLicense("sua-chave");  // licença comercial comprada da empira
```

Em sistemas comerciais de código fechado, fixe a versão MIT no seu projeto, para que nenhuma atualização leve à 6.5.0
sem você perceber:

```xml
<PackageReference Include="PDFsharp" Version="[6.2.4]" />
```

O .NET Framework 4.5.2 a 4.6.1 usa o PDFsharp 1.50 (MIT) e não é afetado.

No Linux, instale a Liberation Serif, que tem as mesmas métricas da Times New Roman (pacote `fonts-liberation` no
Debian/Ubuntu). Também é possível informar os arquivos da fonte antes de gerar o primeiro documento, o que é útil em
contêineres sem fontes instaladas:

```csharp
DanfeSharp.Next.Fontes.Registrar("serif-regular.ttf", "serif-negrito.ttf", "serif-italico.ttf");
```

A DANFSe segue a NT 008 (item 2.4): Arial negrito nos títulos e rótulos e Microsoft Sans Serif nos conteúdos. Sem a
Microsoft Sans Serif, usa a Arial; no Linux, a Liberation Sans (pacote `fonts-liberation`), de mesmas métricas da Arial.
Sem nenhuma delas, usa a Times New Roman.

## Como usar

Todos os documentos seguem o mesmo padrão:

1. criar o modelo a partir do XML, com o leitor (`...ViewModelCreator`) do documento;
2. ajustar as opções do modelo, se quiser;
3. criar o documento, adicionar o logotipo (opcional), chamar `Gerar()` e `Salvar(...)`.

O modelo pode ser criado de um arquivo (`CriarDeArquivoXml(caminho)`), de um `Stream` (`CriarDeArquivoXml(stream)`)
ou de uma string (`CriarDeStringXml(xml)`). Para os eventos, só há as versões com caminho e com string. O documento
implementa `IDisposable`, então use-o dentro de um `using`.

### Qual classe usar para cada XML

Cada documento tem o seu leitor e o seu gerador. Os nomes do DANFE e da DANFSe diferem só por um "s"; usar o leitor
de um com o gerador do outro causa o erro de compilação "cannot convert from `DanfeViewModel` to `DanfseViewModel`".

| XML (elemento raiz) | Leitor | Gerador | Namespace |
|---|---|---|---|
| NF-e autorizada (`nfeProc`, modelo 55) | `DanfeViewModelCreator` | `Danfe` | `DanfeSharp.Next.Modelo` e `DanfeSharp.Next` |
| NFC-e (`nfeProc` ou `NFe`, modelo 65) | `DanfceViewModelCreator` | `Danfce` | `DanfeSharp.Next.NFCe` |
| Evento processado (`procEventoNFe`) | `EventoViewModelCreator` | `DocumentoEvento` | `DanfeSharp.Next.Eventos` |
| CT-e autorizado (`cteProc`) | `DacteViewModelCreator` | `Dacte` | `DanfeSharp.Next.CTe` |
| NFS-e Nacional (`NFSe`) | `DanfseViewModelCreator` | `Danfse` | `DanfeSharp.Next.NFSe` |

### Identificar o tipo de XML automaticamente

Quando o sistema recebe XMLs de vários tipos, o namespace e o elemento raiz indicam qual documento gerar:

```csharp
using System.Xml;
using DanfeSharp.Next;
using DanfeSharp.Next.CTe;
using DanfeSharp.Next.Modelo;
using DanfeSharp.Next.NFCe;
using DanfeSharp.Next.NFSe;

static void GerarPdf(string xmlPath, string pdfPath)
{
    var xml = new XmlDocument();
    xml.Load(xmlPath);

    var raiz = xml.DocumentElement;
    string ns = raiz?.NamespaceURI ?? "";
    string modelo = xml.GetElementsByTagName("mod", "http://www.portalfiscal.inf.br/nfe").Item(0)?.InnerText;

    DocumentoAuxiliar documento;

    if (ns == "http://www.sped.fazenda.gov.br/nfse")
        documento = new Danfse(DanfseViewModelCreator.CriarDeArquivoXml(xmlPath));
    else if (ns == "http://www.portalfiscal.inf.br/cte")
        documento = new Dacte(DacteViewModelCreator.CriarDeArquivoXml(xmlPath));
    else if (ns == "http://www.portalfiscal.inf.br/nfe" && modelo == "65")
        documento = new Danfce(DanfceViewModelCreator.CriarDeArquivoXml(xmlPath));
    else if (ns == "http://www.portalfiscal.inf.br/nfe" && raiz.LocalName != "procEventoNFe")
        documento = new Danfe(DanfeViewModelCreator.CriarDeArquivoXml(xmlPath));
    else
        throw new NotSupportedException($"XML não suportado: {raiz?.LocalName} ({ns})");

    using (documento)
    {
        documento.Gerar();
        documento.Salvar(pdfPath);
    }
}
```

Para eventos (`procEventoNFe`), use o `EventoViewModelCreator`, que pode receber também o XML da NF-e.

### DANFE da NF-e

```csharp
using DanfeSharp.Next;
using DanfeSharp.Next.Modelo;

var modelo = DanfeViewModelCreator.CriarDeArquivoXml("nfe.xml");

using (var danfe = new Danfe(modelo))
{
    danfe.AdicionarLogoImagem("logo.jpg");
    danfe.Gerar();
    danfe.Salvar("danfe.pdf");
}
```

O XML deve ser a NF-e autorizada (`nfeProc`). A orientação (retrato ou paisagem) vem do campo `tpImp` do XML e pode
ser trocada em `modelo.Orientacao`.

#### Opções do DANFE

| Propriedade de `DanfeViewModel` | Padrão | Efeito |
|---|---|---|
| `Orientacao` | do XML | `Orientacao.Retrato` ou `Orientacao.Paisagem` |
| `ExibirLeiauteReformaTributaria` | `null` (novo leiaute) | `null` ou `true` usa o leiaute da NT 2026.010 em todas as notas, com ou sem IBS, CBS e IS; `false` gera no leiaute anterior |
| `UsarFonteArial` | `false` | Usa a fonte Arial, como nos modelos da NT 2026.010, no lugar da Times New Roman |
| `ExibirQrCode` | `true` | Exibe o QR Code (`infNFeSupl/qrCode`) ao lado dos dados adicionais, quando a nota o possuir |
| `PreferirEmitenteNomeFantasia` | `true` | Mostra o nome fantasia do emitente no lugar da razão social |
| `ExibirPisConfins` | `true` | Exibe os valores de PIS e COFINS |
| `ExibirIcmsInterestadual` | `true` | Exibe os valores de ICMS interestadual (DIFAL) |
| `ExibirBlocoLocalEntrega` | `true` | Exibe o quadro do local de entrega, quando houver |
| `ExibirBlocoLocalRetirada` | `true` | Exibe o quadro do local de retirada, quando houver |

#### Preço comercial no DANFE (NT 2026.010 v1.10)

O DANFE deve mostrar o preço comercial, já com IBS, CBS e IS, nos valores dos itens e nos totais. Os campos do XML para
isso são os da NT 2026.012 (`vUnComFinal`, `vProdFinal` e os totais), com produção prevista para 15/03/2027. Quando o
XML os traz, a biblioteca os imprime. Antes disso, ela não calcula o preço: imprime `vUnCom`, `vProd`, `vFrete`, `vSeg`,
`vDesc` e `vOutro`, a não ser que quem gera o DANFE informe os valores praticados:

```csharp
modelo.Produtos[0].ValorUnitarioFinal = 11.05;
modelo.Produtos[0].ValorTotalFinal = 110.50;
modelo.CalculoImposto.ValorFreteFinal = 22.10; // também ValorSeguroFinal, DescontoFinal e OutrasDespesasFinal
```

O total dos produtos passa a ser a soma dos itens, ou `ValorTotalProdutosFinal` quando informado. O valor total da nota é
o `vNFTot` (`ValorTotalNotaComIbsCbsIs`) quando informado, senão o `vNF`. O leiaute anterior continua com os valores do
XML.

O modelo também pode ser montado sem XML, preenchendo `DanfeViewModel`, `EmpresaViewModel`, `ProdutoViewModel` e as
demais classes do namespace `DanfeSharp.Next.Modelo`.

#### Quantidade de duplicatas e orientação paisagem

O quadro Fatura/Duplicatas só aparece na primeira folha (MOC 7.0, Anexo II, item 3.5) e precisa trazer todas as
duplicatas (item 3.3.2). Por isso a primeira folha comporta um número limitado delas. No leiaute da NT 2026.010 em
paisagem a folha é apertada: até no modelo horizontal da própria NT, com uma linha de duplicatas, ISSQN e
transportador, sobra espaço para cerca de 2 itens na tabela de produtos.

Capacidade aproximada numa nota comum (destinatário, totais, transportador e dados adicionais de uma linha). Ela
diminui com mais quadros (ISSQN, local de entrega ou retirada), com dois canhotos e com campos longos:

| Leiaute | Retrato | Paisagem |
|---|---|---|
| NT 2026.010 | 48 | 21 |
| Anterior | 84 | 49 |

Quando os quadros não cabem na primeira folha, `Gerar()` lança `InvalidOperationException` com a quantidade de
duplicatas que cabe naquela nota, em vez de gerar quadros sobrepostos. A orientação vem do `tpImp` do XML e a
biblioteca não a troca sozinha; quem chama pode tratar o erro e gerar de novo em retrato:

```csharp
try
{
    using (var danfe = new Danfe(modelo))
    {
        danfe.Gerar();
        danfe.Salvar("danfe.pdf");
    }
}
catch (InvalidOperationException) when (modelo.Orientacao == Orientacao.Paisagem)
{
    modelo.Orientacao = Orientacao.Retrato;

    using (var danfe = new Danfe(modelo))
    {
        danfe.Gerar();
        danfe.Salvar("danfe.pdf");
    }
}
```

Quando os quadros cabem mas não sobra altura para a tabela de produtos, a tabela começa na folha 2.

### DANFE NFC-e

```csharp
using DanfeSharp.Next.NFCe;

var modelo = DanfceViewModelCreator.CriarDeArquivoXml("nfce.xml");
modelo.LarguraBobina = LarguraBobina.Mm58; // padrão: Mm80

using (var danfce = new Danfce(modelo))
{
    danfce.AdicionarLogoImagem("logo.png");
    danfce.Gerar();
    danfce.Salvar("danfce.pdf");
}
```

O documento sai em uma única página contínua, na largura da bobina, pronta para impressoras térmicas. O XML pode ser a
NFC-e autorizada (`nfeProc`) ou a NFC-e emitida em contingência offline (`NFe`, ainda sem protocolo).

Com a Reforma Tributária (Manual de Especificações Técnicas do DANFE NFC-e 6.1):

- O **Valor a Pagar** é o `vNFTot` quando informado; senão, o `vNF`.
- Os preços dos itens, o desconto e os acréscimos usam os valores finais, com IBS, CBS e IS (`vUnComFinal`, `vProdFinal` e
  demais campos da NT 2026.012). Enquanto o XML não os trouxer, informe o preço de gôndola no modelo, em
  `ValorUnitarioFinal` e `ValorTotalFinal` de cada produto. A biblioteca não estima esses valores.
- O bloco **Tributos meramente informativos** vem depois das formas de pagamento, com os totais de CBS, IBS, IS e da
  monofasia que estiverem no XML. A frase "Já incluídos no valor a pagar" só sai quando o `vNFTot` comprova isso.

### Carta de correção, cancelamento e outros eventos

```csharp
using DanfeSharp.Next.Eventos;

// O XML da NF-e é opcional e serve para exibir emitente, destinatário e data de emissão.
var modelo = EventoViewModelCreator.CriarDeArquivoXml("procEventoNFe.xml", "nfe.xml");

using (var evento = new DocumentoEvento(modelo))
{
    evento.Gerar();
    evento.Salvar("cce.pdf");
}
```

O XML deve ser o evento processado (`procEventoNFe`). Eventos sem leiaute próprio mostram os campos do evento como
"campo: valor".

### DACTE

```csharp
using DanfeSharp.Next.CTe;

var modelo = DacteViewModelCreator.CriarDeArquivoXml("cte.xml");

using (var dacte = new Dacte(modelo))
{
    dacte.AdicionarLogoImagem("logo.jpg");
    dacte.Gerar();
    dacte.Salvar("dacte.pdf");
}
```

O XML deve ser o CT-e autorizado (`cteProc`). Quando os documentos originários não cabem na primeira folha, eles
continuam nas folhas seguintes.

### DANFSe (NFS-e Nacional)

```csharp
using DanfeSharp.Next.NFSe;

var modelo = DanfseViewModelCreator.CriarDeArquivoXml("nfse.xml");

using (var danfse = new Danfse(modelo))
{
    danfse.Gerar();
    danfse.Salvar("danfse.pdf");
}
```

O XML deve ser a NFS-e gerada pelo Sistema Nacional NFS-e (`NFSe`, com a DPS dentro). O leiaute segue a NT 008
v1.03.01: grade de 4 colunas, QR Code de consulta pública e os quadros de prestador, tomador, destinatário, intermediário,
serviço, ISSQN, tributos federais, IBS/CBS, Simples Nacional e valor total. Os nomes dos municípios vêm da tabela do IBGE
embutida na biblioteca, pois a NFS-e informa só o código. NFS-e de padrões municipais (ABRASF e outros) não são suportadas.

O modelo é escolhido pelo código de tributação nacional (`cTribNac`):

| Código | Modelo |
| --- | --- |
| Lista de serviços e 99.01 | DANFSe v2.1 |
| 99.02 (bens imateriais), 99.03 (bens imóveis), 99.04 (bens móveis) e 99.05 (condomínios) | DANFSe Especial v1.0, sem o quadro do ISSQN e com os quadros de imóveis, bens móveis e condomínios |

Para forçar um deles, altere `modelo.Especial` antes de gerar.

Como a DANFSe é preenchida:

- Todos os valores, alíquotas e bases vêm do XML: os da DPS, informados pelo emitente, e os da NFS-e, calculados pelo
  Sistema Nacional. A biblioteca não tem alíquotas no código, então um XML antigo é impresso exatamente como foi
  emitido, mesmo que as alíquotas mudem depois.
- Só alguns totais são calculados, para exibição, pelas fórmulas da NT 008: **Total de Ajustes (Deduções/Reduções)** do
  ISSQN (`vAjusteBCISSQN` + `vCalcAjusteBCISSQN`), **Ajustes da Base de Cálculo** do IBS/CBS (desconto incondicionado +
  ajustes calculados + ISSQN + PIS + COFINS + ajuste de comércio exterior, sem o sinal), **Contribuições Sociais -
  Retidas** (com PIS e COFINS quando `tpRetPisCofins` = 1) e **Total do IBS/CBS** (IBS mais CBS).
- O quadro **Simples Nacional** e o código da atividade só aparecem quando a nota traz esses dados.
- A DANFSe tem sempre uma página. Quando o conteúdo não cabe, a biblioteca retira o canhoto, aproxima as linhas, reduz a
  descrição do serviço e, por último, suprime as linhas de endereço e e-mail, como a NT 008 permite. Nas informações
  complementares, só o texto do contribuinte é abreviado.
- A linha do **Benefício Municipal** no quadro do ISSQN só aparece quando a nota tem benefício municipal (`tpBM` ou o
  grupo `BM` da DPS) ou deduções da base, como na DANFSe oficial.
- Valores longos, como endereços, continuam nas linhas de baixo (até 3) e empurram o restante da página, como na
  DANFSe oficial. A descrição do código de tributação nacional mostra só a primeira linha, também como na oficial.

### Logotipo

Todos os documentos aceitam o logotipo em imagem (`AdicionarLogoImagem`, JPG ou PNG) ou em PDF (`AdicionarLogoPdf`,
que mantém o desenho vetorial), por caminho de arquivo ou por `Stream`.

### Assinatura no rodapé

Os documentos em A4 (DANFE, eventos, DACTE e DANFSe) imprimem "Impresso com DanfeSharp.Next" no rodapé. Para não
imprimir, desligue antes de gerar:

```csharp
using (var danfe = new Danfe(modelo))
{
    danfe.ExibirAssinatura = false; // padrão: true
    danfe.Gerar();
    danfe.Salvar("danfe.pdf");
}
```

A opção vale para todos os documentos (`Danfe`, `DocumentoEvento`, `Dacte` e `Danfse`). O DANFE NFC-e não tem essa
assinatura.

### Gerar em memória (APIs web)

`Salvar(Stream)` grava o PDF sem fechar o stream, o que permite devolvê-lo direto em uma API:

```csharp
// ASP.NET Core
app.MapPost("/danfe", (HttpRequest request) =>
{
    var modelo = DanfeViewModelCreator.CriarDeArquivoXml(request.Body);
    var pdf = new MemoryStream();

    using (var danfe = new Danfe(modelo))
    {
        danfe.Gerar();
        danfe.Salvar(pdf);
    }

    pdf.Position = 0;
    return Results.File(pdf, "application/pdf", "danfe.pdf");
});
```

### Erros

- XML malformado ou de outro tipo de documento: `XmlException` ou `Exception` com a linha e a posição do erro.
- NFC-e passada ao `DanfeViewModelCreator`: `NotSupportedException`, indicando o uso do `Danfce`.
- XML que não é da NFS-e Nacional passado ao `DanfseViewModelCreator` (por exemplo, só a DPS ou um XML de padrão
  municipal): `XmlException`.
- Forma de emissão não suportada pelo DANFE: `NotSupportedException`.
- Quadros do DANFE que não cabem na primeira folha (por exemplo, muitas duplicatas em paisagem):
  `InvalidOperationException` em `Gerar()`, com a quantidade de duplicatas que cabe. Ver
  [Quantidade de duplicatas e orientação paisagem](#quantidade-de-duplicatas-e-orientação-paisagem).
- Quadros do DACTE que não cabem na primeira folha (campos de identificação e participantes muito longos):
  `InvalidOperationException` em `Gerar()`, em vez de gerar quadros sobrepostos.

## Compilar a partir do código

```
dotnet build DanfeSharp.Next.sln
dotnet test DanfeSharp.Next.Test/DanfeSharp.Next.Test.csproj
dotnet pack DanfeSharp.Next/DanfeSharp.Next.csproj -c Release -o nupkgs
```

Os testes geram os PDFs de exemplo na pasta `Output` dentro de `DanfeSharp.Next.Test/bin`, a partir dos XMLs fictícios em
`DanfeSharp.Next.Test/Xml`.

### Publicar uma nova versão

A publicação é feita pelo workflow `.github/workflows/publicar.yml` a cada tag `v*`:

1. aumente a `<Version>` em `DanfeSharp.Next/DanfeSharp.Next.csproj` e faça o merge na `dev`;
2. crie e envie a tag com o mesmo número, por exemplo `git tag -a v3.2.4 -m "DanfeSharp.Next 3.2.4"` e
   `git push origin v3.2.4`.

O workflow compila, roda os testes e publica no nuget.org (Trusted Publishing, sem API key guardada), no GitHub
Packages e em uma Release. Um número de versão publicado no nuget.org não pode ser reutilizado.

## Licença

MIT. Veja [LICENSE.txt](LICENSE.txt), que mantém o aviso de copyright do projeto original.

Dependências e suas licenças, nas versões instaladas pelo pacote:

| Dependência | Versão | Licença |
|---|---|---|
| PDFsharp (.NET 8+) | 6.2.4 | MIT (a partir da 6.5.0, AGPL-3.0; veja "Versão do PDFsharp no .NET 8+") |
| PDFsharp (.NET Framework) | 1.50.5147 | MIT |
| QRCoder | 1.6.0 | MIT |
| System.Security.Cryptography.Pkcs (.NET 8+) | 8.0.2 | MIT |
