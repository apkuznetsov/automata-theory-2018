#!/usr/bin/env bash
# Строит описание автомата по его исходнику: about/graph.dot, about/graph.mmd,
# about/transitions.csv. Растровый рендер в репозиторий не кладётся: graphviz
# в окружении отсутствует, а GitHub рисует mermaid сам (см. журнал раунда).
set -euo pipefail

DOTNET="${DOTNET_ROOT:-$HOME/.dotnet}/dotnet"
CONFIGURATION="${1:-Release}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_UI_LANGUAGE=en

# запуск с явной сборкой: --no-build после сборки решения оставляет deps.json
# без проектной ссылки (проверено на чистой комнате)
"$DOTNET" run --project "$ROOT/tools/Automata.GraphGen" -c "$CONFIGURATION" -- "$ROOT/about"

if command -v dot >/dev/null 2>&1; then
    dot -Tpng "$ROOT/about/graph.dot" -o "$ROOT/about/graph.png"
    echo "оформлено graphviz: about/graph.png"
else
    echo "graphviz не установлен — в README используется about/graph.mmd (рисует GitHub)"
fi
