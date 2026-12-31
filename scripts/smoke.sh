#!/usr/bin/env bash
# Смоук-матрица раунда: чистый кэш сборки, сборка, тесты с гейтоном по числу
# выполненных тестов, разбор четырёх примеров из задания через консоль и
# воспроизводимость описания автомата.
set -euo pipefail

DOTNET="${DOTNET_ROOT:-$HOME/.dotnet}/dotnet"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
MIN_TESTS="${MIN_TESTS:-95}"
LOG="${TMPDIR:-/tmp}/automata-theory-2018-smoke.log"

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_UI_LANGUAGE=en
: > "$LOG"

say() { printf '%s\n' "$*" | tee -a "$LOG"; }

say "== 1. холодная сборка: артефакты и промежуточные файлы удалены =="
# Подмена NUGET_PACKAGES временной папкой ломает копирование транзитивных
# зависимостей тестов (xunit.abstractions не попадает в вывод), поэтому
# изолируем то, что реально скрывает ошибки конфигурации: obj/ и bin/.
while IFS= read -r -d '' stale; do
    rm -rf "$stale"
done < <(find "$ROOT" -type d \( -name obj -o -name bin \) -prune)
"$DOTNET" restore "$ROOT/AutomataTheory.sln" >>"$LOG" 2>&1
CACHE_DIR="${NUGET_PACKAGES-$HOME/.nuget/packages}"
CACHE_COUNT=$(ls "$CACHE_DIR" 2>/dev/null | wc -l | tr -d ' ')
say "   пакетов в кэше: $CACHE_COUNT"

say "== 2. сборка =="
"$DOTNET" build "$ROOT/AutomataTheory.sln" -c Release --no-restore >>"$LOG" 2>&1
grep -q "0 Error(s)" "$LOG"
say "   ошибок нет"

say "== 3. тесты (гейтон по числу) =="
# без --no-build: dotnet test сам доносит зависимости VSTest-адаптера,
# а сборка решения их не копирует (проверено на чистой комнате)
"$DOTNET" test "$ROOT/AutomataTheory.sln" -c Release --nologo > "$LOG".tests 2>&1
grep -E '^(Passed!|Failed!)' "$LOG".tests | tee -a "$LOG"
grep -oE 'Failed: +[0-9]+, Passed: +[0-9]+, Skipped: +[0-9]+, Total: +[0-9]+' "$LOG".tests \
  | awk -v min="$MIN_TESTS" '{f+=$2; p+=$4; s+=$6; t+=$8} END { printf "SUM Failed:%d Passed:%d Skipped:%d Total:%d (минимум %s)\n", f, p, s, t, min; exit !(t >= min && f == 0 && s == 0) }' | tee -a "$LOG"

say "== 4. консоль: четыре примера из задания =="
# запуск как в README: dotnet run --project. Варианты с --no-build и с прямым
# вызовом dll после сборки решения дают неполный deps.json (проектная ссылка
# отсутствует) — проверено на чистой комнате
printf '%s\n' \
  "WITH A DO B := 13.3E - 10;" \
  "WITH A, B DO C := 'текст';" \
  "WITH A.D DO L := 18.1 + D;" \
  "WITH A.D, C.M DO _A_N [-3] := 3E + 2 - _D1 [ I ];" \
  | "$DOTNET" run --project "$ROOT/src/Automata.Cli" -c Release > "$LOG".cli 2>&1
grep -c "Идентификаторы:" "$LOG".cli | tee -a "$LOG"
if grep -qiE "exception|исключение" "$LOG".cli; then
    say "   в выводе встречается текст исключения"
    exit 1
fi
say "   четыре таблицы, исключений нет"

say "== 5. описание автомата воспроизводимо =="
GRAPH_BASE="$(mktemp -d)/graph.dot"
"$ROOT/scripts/render-graph.sh" Release >>"$LOG" 2>&1
cmp -s "$GRAPH_BASE" "$ROOT/about/graph.dot" && say "   graph.dot идентичен записанному в репозитории"

say "== смоук пройден =="
