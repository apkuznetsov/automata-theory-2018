# Automata Theory and Formal Languages (2018)

[![CI](https://github.com/apkuznetsov/automata-theory-2018/actions/workflows/ci.yml/badge.svg)](https://github.com/apkuznetsov/automata-theory-2018/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)
![Avalonia](https://img.shields.io/badge/Avalonia-11.3.24-8B44AC)
![xUnit](https://img.shields.io/badge/xUnit-2.9.3-28A2B2)

Русская версия: [README-ru.md](README-ru.md).

Live demo (the same analyzer, running in the browser):
[apkuznetsov.github.io/automata-theory-2018](https://apkuznetsov.github.io/automata-theory-2018/).

A syntactic-analysis program for the automaton language of Turbo Pascal
assignment statements: a finite automaton builds the identifier and constant
tables and reports a rejection together with its position in the string.

University coursework from 2018, brought back in 2026 to a buildable, runnable
state: the project files that never shipped were added, the missing error
message texts were restored, the interface was moved from Windows Forms to
Avalonia (Linux, macOS, Windows), and the parser is covered by tests. The
assignment is translated below in full; its Russian original is preserved in
[README-ru.md](README-ru.md), and the 2018 submission in `legacy/`.

## Screenshots

![The window in English: tables built from a parsed chain](about/app-en.png)

*English interface: the tables an accepted chain produces.*

![Dark theme](about/app-dark.png)

*Dark theme; the interface language can be switched in the window.*

![Rejected chain](about/app-rejected.png)

*A rejection: the position of the offending character is highlighted and
reported in the text.*

## Stack

- .NET 8 (`global.json` pins SDK 8.0.428), C#
- [Avalonia](https://avaloniaui.net) 11.3.24 — application window, Fluent themes, light and dark
- xUnit 2.9.3 — 88 parser checks and 7 window checks (the window renders with the headless platform)
- Build, tests and the smoke matrix run in CI on `ubuntu-latest`

## Build and run

```bash
export DOTNET_ROOT=$HOME/.dotnet                 # or any .NET SDK 8
# build from the repository root: global.json pins SDK 8.0.428
dotnet build AutomataTheory.sln -c Release       # all projects
dotnet test AutomataTheory.sln -c Release        # 95 checks
```

The parser in the console — chains are read from standard input, an empty line
is skipped with a notice, `Ctrl-D` ends the session (the `--` passes the flag
to the program, `dotnet run` syntax):

```bash
dotnet run --project src/Automata.Cli -c Release -- --lang en
# WITH A.D DO L := 18.1 + D;
# Identifiers: A, D, L, D
# Integer constants: none
# Other constants: 18.1
```

Console messages are in Russian by default; `--lang en` switches them to
English (and `--lang ru` back). On rejection, the program prints the position
in the string and the reason, and exits with code 2. The GUI window:

```bash
dotnet run --project src/Automata.App -c Release
```

The automaton description and a full build check:

```bash
bash scripts/render-graph.sh      # about/graph.dot, about/graph.mmd, about/transitions.csv
bash scripts/smoke.sh             # cold NuGet cache, build, tests, the four assignment examples
```

## The automaton

52 states, 129 transitions. The description is generated from the analyzer
source rather than drawn separately: nodes come from the `States` enum, edges
from the `switch` branches, so the diagram cannot drift out of sync with the code
(checked by `GraphGateTests`). The full diagram is in `about/graph.mmd`, the
machine-readable transition list in `about/transitions.csv`. A fragment of an
assignment-statement parse:

```mermaid
stateDiagram-v2
  Start --> W: letter W
  W --> I1: letter I
  I1 --> T: letter T
  T --> H: letter H
  H --> Space1: space
  Space1 --> Identifier1: letter or _
  Identifier1 --> Space2: letter, digit or _
  Space2 --> D1: D
  D1 --> O1: letter O
  O1 --> Space3: space
  Space3 --> Identifier3: letter or _
  Identifier3 --> Colon: letter, digit or _
  Colon --> EqualsSign: =
  EqualsSign --> Identifier5: letter or _
  Identifier5 --> Space6: letter, digit or _
  Space6 --> Finish: ;
```

## Repository structure

```text
src/Automata.Analyzer/   finite automaton, tables, message texts (ru, en)
src/Automata.Demo/       browser build of the automaton (Blazor WebAssembly)
src/Automata.Cli/        console parser reading standard input
src/Automata.App/        Avalonia window: themes, language switch, input history, examples
tools/Automata.GraphGen/ transition extraction from the automaton source
tools/Automata.Shots/    window frame capture without a display (headless + Skia)
tests/                   parser and window checks
legacy/                  Windows Forms sources from 2018, archive illustrations
about/                   window shots, automaton description, hand-drawn sketches from 2018
```

## What was wrong with the 2018 delivery

| Problem | Consequence | What was done |
| --- | --- | --- |
| The repository shipped no project files | nothing could be built | `AutomataTheory.sln`, `Directory.Build.props`, four projects on .NET 8 |
| The code referenced 26 `App.Properties.Resources` keys, but the resource file was missing | nothing could be built; the message texts were lost | `Properties/Resources.resx` (Russian by default) and `Resources.en.resx` |
| In states `Minus2` and `PlusOrMinus` the digit check and the symbol switch ran without branching | correct chains such as `13.3E - 10`, `3E + 2 - _D1 [ I ]`, `-18` were rejected | the transitions are fixed; all four assignment examples parse |
| Token bounds were computed assuming a two-character line break | on Linux and macOS the parser died mid-string | bounds come from the accumulator; behavior no longer depends on the platform |
| After a space in the left-hand part the automaton did not accept `[` | example 4 of the assignment never parsed | the state accepts the bracket in both the left and the right parts |
| Empty input and trailing text after `;` threw framework exceptions | the reason could not be reported to the user | domain failures with a position; the public API returns a result object |
| File names did not match the types; part of the code was dead | the code was hard to read | the window and the console were rewritten; dead branches removed |

## Known limitations

- A `0` right after a minus sign is rejected: a chain like `:= -0;` is not part
  of the 2018 language (`-18` parses fine).
- A string constant is written with an apostrophe (`'текст'`); the typographic
  quotes of the original assignment text are not accepted — example 2 below is
  shown with an apostrophe.
- Letter and digit checks use Unicode categories (`char.IsLetter`,
  `char.IsDigit`), so non-Latin letters are accepted — as in the original.
- `legacy/` is the 2018 Windows Forms archive: it is not part of the solution
  and does not build on Linux or macOS. The archive illustrations (the window
  animation, hand-drawn graphs) live in `legacy/about/` and do not reflect the
  current build.
- `about/graph-manuscript-1.png` and `about/graph-manuscript-2.png` are
  hand-drawn sketches from 2018, not the diagram of the current automaton.

## The 2018 assignment (translated in full)

Write a syntactic-analysis program for the automaton language of Turbo Pascal
assignment statements, of the form:

0) WITH <variable> DO <assignment statement>;

1) <variable> ::= <identifier>[,<identifier>]|<identifier>.<identifier>

2) <assignment statement> ::= <left part> := <right part>

3) <left part> ::= <identifier>[{ [<identifier>] [<integer constant>] }]

4) <right part> ::= <operator>[<operation><operator>]

5) <operator> ::= <identifier>[{ [<identifier>] [<integer constant>] }] | <any constant>

6) <operation> ::= { + - / * div mod }

* <identifier> — a Turbo Pascal identifier: starts with a letter or an underscore, contains letters and digits, allows no spaces or special characters, is limited in length (no more than 8 characters) and must not be a reserved word (WITH, DO, div, mod)

* <integer constant> — an integer in the range from -32768 to +32767

* <any constant> — an integer, a fixed-point number, a floating-point number

### Semantics

Build the identifier and constant tables, observing the identifier and constant
limits listed above. Report errors while analyzing chains of the language,
indicating the position of the error and its content.

### Examples of correct chains

* WITH A DO B := 13.3E - 10;
* WITH A, B DO C := 'текст';
* WITH A.D DO L := 18.1 + D;
* WITH A.D, C.M DO _A_N [-3] := 3E + 2 - _D1 [ I ];

## License

Apache License 2.0 — see `LICENSE`. Notes on what changed relative to the 2018
submission are in `NOTICE`.
