#!/bin/bash
cd "$1"; : > lista.txt
while IFS= read -r q; do
  until gh api rate_limit --jq '.resources.code_search.remaining' | grep -qv '^0$'; do sleep 5; done
  gh search code $q --extension xml --limit 100 --json repository,path --jq '.[] | .repository.nameWithOwner + "\t" + .path' >> lista.txt 2>>erros.txt
  echo "$q: $(wc -l < lista.txt)"
  sleep 7
done <<'Q'
nfeProc protNFe
cteProc protCTe
procEventoNFe retEvento
infNFSe sped.fazenda.gov.br/nfse
nfeProc NFCe qrCode
nfeProc IBSCBS
nfeProc ISSQNtot
nfeProc veicTransp
nfeProc infAdProd
nfeProc DI adi
nfeProc dup nDup
nfeProc refNFe
procEventoNFe xCorrecao
cteProc infModal
NFSe infNFSe xLocEmi
Q
sort -u lista.txt | grep -v -E "^(Unimake/Uninfe|akretion/nfelib|nfephp-org/sped-(da|nfe|cte)|AllanLinux|SilverCard)\b" > lista_u.txt
wc -l lista.txt lista_u.txt
