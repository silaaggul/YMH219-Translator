#!/usr/bin/env bash
# macOS / Linux terminalinden tek komutla:
#   1) GitHub Actions workflow'unu tetikler (windows-latest üzerinde derler + ekran görüntüsü alır)
#   2) bitmesini bekler (yeşil değilse hata verir)
#   3) ekran görüntülerini ./screenshots klasörüne indirir (README'deki yollarla birebir aynı)
#
# Kullanım:
#   ./scripts/ekran-goruntusu-indir.sh            # simüle edilmiş servis cevaplarıyla
#   ./scripts/ekran-goruntusu-indir.sh --live     # başarılı çeviri gerçek MyMemory API'sinden
#
# Gereksinim: GitHub CLI (brew install gh) ve `gh auth login`. Workflow dosyası GitHub'a push edilmiş olmalı.
set -eo pipefail

WORKFLOW="build-and-screenshots.yml"
BRANCH="$(git rev-parse --abbrev-ref HEAD)"
HEDEF_KLASOR="screenshots"

EXTRA=()
if [ "${1:-}" = "--live" ]; then
  EXTRA=(-f live=true)
fi

echo "Dal: $BRANCH"
ONCEKI="$(gh run list --workflow "$WORKFLOW" --branch "$BRANCH" --event workflow_dispatch --limit 1 --json databaseId --jq '.[0].databaseId // 0')"

echo "Workflow tetikleniyor..."
gh workflow run "$WORKFLOW" --ref "$BRANCH" ${EXTRA[@]+"${EXTRA[@]}"}

echo "Yeni çalıştırma bekleniyor..."
RUN_ID="$ONCEKI"
for _ in $(seq 1 30); do
  sleep 2
  RUN_ID="$(gh run list --workflow "$WORKFLOW" --branch "$BRANCH" --event workflow_dispatch --limit 1 --json databaseId --jq '.[0].databaseId // 0')"
  if [ "$RUN_ID" != "$ONCEKI" ]; then
    break
  fi
done

if [ "$RUN_ID" = "$ONCEKI" ]; then
  echo "Yeni çalıştırma bulunamadı. Workflow dosyasının '$BRANCH' dalına push edildiğinden emin olun." >&2
  exit 1
fi

echo "Çalıştırma #$RUN_ID izleniyor (bitince çıkış kodu 0 ise yeşil)..."
gh run watch "$RUN_ID" --exit-status

mkdir -p "$HEDEF_KLASOR"
rm -f "$HEDEF_KLASOR"/*.png "$HEDEF_KLASOR"/hata.txt
gh run download "$RUN_ID" --name screenshots --dir "$HEDEF_KLASOR"

echo
echo "İndirilen dosyalar:"
ls -l "$HEDEF_KLASOR"
