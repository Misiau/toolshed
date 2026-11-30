# S05: własna pętla agenta, zadania między sesjami (do wtorku 8.12)

Na spotkaniu S05 przeszliśmy przez pętlę agenta od środka: model, narzędzia, historia, limity. Teraz Twoja kolej. W `src/ToolShed.Agent` jest szkielet w C# (ok. 100 linii do napisania), a w `tests/ToolShed.Agent.Tests` testy z **atrapą modelu**. Działają bez klucza i bez internetu.

Nie było Cię na spotkaniu? Zacznij od przypiętego issue **#22** („S05 · Start tutaj”).

## Przed startem
```powershell
cd ToolShed
git fetch --tags
git switch -c <nick>/s05 s05-start
dotnet test
```
Wynik na starcie:
- **ToolShed.Tests:** 15 zielonych i 1 czerwony (RENT-12, jak w S03).
- **ToolShed.Agent.Tests:** 6 zielonych i 8 czerwonych. Czerwone to testy `Todo1_*`, `Todo2_*`, `Todo3_*`: Twoja praca.

Klucz Gemini (AI Studio) ustaw **tylko w zmiennej środowiskowej**:
```powershell
$env:GEMINI_API_KEY = "<klucz>"        # tylko ta sesja terminala
# na stałe dla Twojego konta Windows (nie w repo): setx GEMINI_API_KEY "<klucz>" i nowy terminal
```
Klucz nigdy nie trafia do pliku w repozytorium, do PR ani na czat.

## Mapa projektu
| Plik | Co jest w środku |
|---|---|
| `ChatModel.cs` | `GeminiChatModel`: POST na `https://generativelanguage.googleapis.com/v1beta/openai/chat/completions`, gotowe |
| `Tools.cs` | `list_files`, `read_file`, `get_quote` (wycena z `PricingService`), `run_tests` (pyta o zgodę), gotowe |
| `AgentLoop.cs` | **TODO 1-3**: definicje narzędzi, wykonanie wywołania, sama pętla |
| `Program.cs` | składa całość: AGENTS.md do instrukcji systemowych, narzędzia, limity, wydruk śladu |

## Zadanie 1: pętla (#17, ok. 45-60 min)
Zrób TODO 1, 2 i 3 w `AgentLoop.cs`, aż `dotnet test tests/ToolShed.Agent.Tests` będzie cały zielony. Wskazówki są w komentarzach przy każdym TODO.
- Codex albo OpenCode wolno użyć. Po wszystkim **wyjaśnij w opisie PR każdy TODO jednym zdaniem**, własnymi słowami.
- **Ścieżka bez C#:** poproś agenta o TODO 1-3. W PR opisz krok po kroku jeden zapisany przebieg (zadanie 2, `--save-trace`): kto co wysłał i dlaczego.

## Zadanie 2: na żywo z Gemini (#18, ok. 20 min)
```powershell
dotnet run --project src/ToolShed.Agent -- "Jakie masz narzędzia?"
dotnet run --project src/ToolShed.Agent -- --save-trace "Ile zapłaci Anna (klient 1) za namiot (sprzęt 8) od soboty 5.12 do niedzieli 6.12.2026? Sprawdź z regulaminem, czy cena jest poprawna."
dotnet run --project src/ToolShed.Agent -- "Uruchom testy i powiedz, który jest czerwony i dlaczego."
```
Przy każdym zapisz:
- liczbę kroków;
- liczbę tokenów;
- jakie narzędzia model wywołał;
- czy odpowiedź była poprawna.

Przy drugim pytaniu porównaj wynik `get_quote` z tym, co wynika z `docs/regulamin.md`. Przy trzecim zobacz, jak działa zgoda na `run_tests`.

To samo pytanie zadaj w **Codex albo OpenCode**. Ile kroków, jakie narzędzia, czym różni się odpowiedź?

## Zadanie 3: Twoje narzędzie (#19, ok. 30 min)
Dodaj nową klasę `ITool`, na przykład:
- `check_availability`: korzysta z `AvailabilityService`;
- `search_text`: szuka tekstu w plikach repo.

Najważniejsze są `Name`, `Description` i `Parameters`, bo tylko to widzi model. Dopisz test z `FakeModel`. Sprawdź na żywo, czy model sięga po narzędzie **sam**, bez wskazania.
- **Ścieżka bez C#:** zaprojektuj narzędzie w Markdown: nazwa, opis dla modelu i JSON Schema argumentów. Do tego trzy pytania, przy których model powinien go użyć, i jedno, przy którym nie powinien.

## Bonus: subagent od środka (#20)
Napisz narzędzie `delegate`, które uruchamia **drugą** `AgentLoop` z czystą historią i tylko narzędziami do czytania. Główna pętla dostaje z powrotem wyłącznie odpowiedź subagenta. Porównaj tokeny głównej pętli z subagentem i bez niego. Tak działają subagenci w Codex, OpenCode i Claude Code.

## Oddajesz
Draft PR `S05 · <nick>` z gałęzi `<nick>/s05`, a raport w komentarzu pod issue „S05 · Praca domowa”. Pliki `docs/runs/trace-*.json` możesz dołączyć do PR: są w nich tylko dane ToolShed, bez klucza.

## Gdy coś nie działa
| Objaw | Przyczyna |
|---|---|
| `Brak zmiennej środowiskowej GEMINI_API_KEY` | klucz ustawiony w innym terminalu; `$env:` działa tylko w bieżącym |
| `Gemini zwrócił 429` | limit darmowego planu (na minutę albo na dzień): odczekaj, sprawdź limity w AI Studio |
| `Gemini zwrócił 400` po pierwszym narzędziu | do historii trafiła przepisana, a nie oryginalna wiadomość asystenta, albo `tool_call_id` się nie zgadza |
| `Gemini zwrócił 404` | zła nazwa modelu w `GEMINI_MODEL` |
| model kręci się w kółko | brak limitu kroków albo wynik narzędzia nie wraca do historii |
