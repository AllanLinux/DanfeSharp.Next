#!/bin/bash
# Uso: baixar.sh <lista_u.txt> <pasta-destino>
dest="$2"; mkdir -p "$dest"; : > "$dest/origem.tsv"; n=0
while IFS=$'\t' read -r repo path; do
  n=$((n+1))
  enc=$(printf '%s' "$path" | perl -pe 's/([^A-Za-z0-9\/._~-])/sprintf("%%%02X", ord($1))/ge')
  out=$(printf '%s/%04d.xml' "$dest" "$n")
  if gh api -H "Accept: application/vnd.github.raw" "repos/$repo/contents/$enc" > "$out" 2>/dev/null; then
    printf '%04d\t%s\t%s\n' "$n" "$repo" "$path" >> "$dest/origem.tsv"
  else
    rm -f "$out"
  fi
done < "$1"
echo "baixados: $(ls "$dest"/*.xml | wc -l) de $n"
