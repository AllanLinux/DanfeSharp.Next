# Teste aleatório e massivo (ferramenta interna)

Ferramenta usada para estressar a biblioteca e conferir os PDFs contra o MOC 7.0, Anexo II (DANFE) e o manual do
DACTE. Fica aqui só para não se perder; não faz parte do pacote nem da solução, e o formato ainda será decidido.

## Requisitos

- .NET 8 SDK (ou mais novo, com `RollForward=Major`).
- Poppler para Windows (`pdftotext.exe` e `pdftohtml.exe`), por exemplo `winget install oschwartz10612.Poppler`.
- Uma pasta de XMLs autorizados (NF-e, NFC-e, CT-e, NFS-e Nacional e eventos). **As amostras não estão no
  repositório:** são documentos reais, com CNPJs e nomes de terceiros.

## Modos

```powershell
dotnet run -c Release -- <pasta-amostras> <pasta-saida> <pasta-bin-poppler>\pdftotext.exe
```

Massivo: gera o documento de cada XML da pasta em variantes (orientação, leiaute, canhoto), confere o texto e grava
`<pasta-saida>\resultado.csv` (`arquivo;tipo;variante;status;paginas;ms;detalhe`).

```powershell
dotnet run -c Release -- aleatorio <pasta-amostras> <pasta-saida-massivo>\resultado.csv <pasta-saida> <pasta-bin-poppler> <casos> <semente>
```

Aleatório: parte dos XMLs que deram `OK` no massivo e troca os valores por outros aleatórios que continuam válidos
no schema (tamanho máximo, casas decimais, Latin-1 aceito pelo `TString`); replica itens, duplicatas, volumes e
documentos; usa CNPJ alfanumérico em parte dos casos (refazendo a chave); sorteia orientação, leiaute e canhoto. Cada
PDF é conferido: texto presente, chave em grupos de 4, "Folha n/m", sobreposição, nada fora da folha, tamanho A4 e
fontes mínimas por campo (MOC 7.0, Anexo II, item 3.7). A mesma semente reproduz os mesmos casos.

```powershell
dotnet run -c Release -- analisar <pasta-pdfs> <pasta-bin-poppler>
```

Analisar: só a conferência (sobreposição e fontes) de PDFs já gerados.

```powershell
dotnet run -c Release -- um <arquivo-cte.xml>
```

Um: gera o DACTE de um XML e mostra a exceção completa, para depuração.

```powershell
dotnet run -c Release -- autoteste
```

Autoteste: confere o próprio verificador de texto em casos conhecidos (campo inteiro, partido entre folhas ou entre
linhas, e faltando trechos), para que um ajuste para tirar falso positivo não passe a esconder texto que falta.

## Como a conferência decide

- Texto presente: cada palavra de 4 letras ou mais do campo precisa estar no PDF, inteira ou quebrada em pedaços
  consecutivos (quebra de linha ou de folha). Só o primeiro ou o último pedaço pode ser curto; os do meio têm pelo
  menos 8 caracteres. Nas informações complementares, `;` também separa palavras, porque vira quebra de linha.
- Fonte mínima: um trecho vale pelo menor mínimo entre os campos que o contêm (o mesmo texto pode estar no emitente,
  de 8 pt, e no transportador, de 10 pt). Quando a linha junta partes de campos diferentes (bairro e CEP do
  emitente), cada palavra vale pelo seu campo e a linha pela palavra mais exigente; rótulos como CEP e FONE não contam.
- Volumes além das 5 linhas do quadro do transportador vão para as informações complementares (6 pt).
- No DANFSe, o emitente do quadro é o prestador (`prest/xNome`, NT 008).

## Scripts de coleta (`scripts/`)

- `busca.sh <pasta>`: procura XMLs públicos no GitHub com `gh search code` e grava `lista_u.txt`.
- `baixar.sh <lista_u.txt> <pasta-destino>`: baixa os arquivos da lista e grava a origem de cada um em `origem.tsv`.

Precisam do `gh` autenticado e respeitam o limite de buscas da API.

## Falsos positivos conhecidos

- Emitente pelo nome fantasia (permitido pelo MOC 3.7.6) aparece como texto ausente da razão social.
- Amostras sintéticas de CT-e fora do schema (vários `xObs`, ou sem `infCTeNorm`) geram faltas que não são da
  biblioteca.
