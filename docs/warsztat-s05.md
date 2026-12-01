# S05: projekt tygodnia (do wtorku 8.12)

Na spotkaniu S05 przeszliśmy przez pętlę agenta od środka: model, narzędzia, historia, limity, subagent jako druga pętla. Przez ten tydzień **budujesz coś większego**. Wybierasz jedną z dwóch ścieżek:

| | **A: asystent ToolShed** | **B: zespół agentów** |
|---|---|---|
| Co powstaje | Twój agent w C#: pętla z S05 i Twoje narzędzia, odpowiada klientom wypożyczalni | nowa funkcja „Rezerwacje”, zbudowana przez zespół subagentów, który prowadzisz |
| Czego się uczysz | jak działa agent od środka i jak projektuje się narzędzia | jak dzielić pracę między agentów i jak ich kontrolować |
| Harness | Twoja pętla + **dowolny** harness do porównania | **dowolny** z subagentami: Codex, OpenCode, Claude Code, Copilot |
| Porównanie | Twój agent vs harness na tych samych 9 pytaniach | zespół agentów vs jeden agent na tej samej specyfikacji |
| Czas | ok. 3-4 h | ok. 2-3 h (głównie obserwacja i ocena) |
| Dla kogo | lubisz pisać kod | wolisz prowadzić i oceniać; też bez C# |

Główne issue: **„S05 · Projekt tygodnia”**. Nie było Cię na spotkaniu? Zacznij od przypiętego **„S05 · Start tutaj”**.

## Przed startem
```powershell
cd ToolShed
git fetch --tags --force
git switch -c <nick>/s05 s05-start
dotnet test
```
Wynik na starcie:
- **ToolShed.Tests:** 15 zielonych i 1 czerwony (RENT-12, jak w S03).
- **ToolShed.Agent.Tests:** 6 zielonych i 8 czerwonych. Czerwone to testy `Todo1_*`, `Todo2_*`, `Todo3_*` (ścieżka A).

Klucz Gemini (AI Studio) ustaw **tylko w zmiennej środowiskowej**:
```powershell
$env:GEMINI_API_KEY = "<klucz>"        # tylko ta sesja terminala
# na stałe dla Twojego konta Windows (nie w repo): setx GEMINI_API_KEY "<klucz>" i nowy terminal
```
Klucz nigdy nie trafia do pliku w repozytorium, do PR ani na czat. Darmowy plan Gemini: dane mogą posłużyć Google do ulepszania produktów, więc **tylko kod ToolShed, nigdy firmowy**.

---

## Ścieżka A: asystent ToolShed

### A1. Pętla (#17, ok. 45-60 min)
W `src/ToolShed.Agent/AgentLoop.cs` są trzy TODO. Zrób je, aż `dotnet test tests/ToolShed.Agent.Tests` będzie cały zielony. Testy używają atrapy modelu, więc nie potrzebujesz klucza. Agenta wolno użyć, ale **każdy TODO wyjaśnij w PR jednym zdaniem**, własnymi słowami.

| Plik | Co jest w środku |
|---|---|
| `ChatModel.cs` | `GeminiChatModel`: POST na `https://generativelanguage.googleapis.com/v1beta/openai/chat/completions`, gotowe |
| `Tools.cs` | `list_files`, `read_file`, `get_quote` (wycena z `PricingService`), `run_tests` (pyta o zgodę), gotowe |
| `AgentLoop.cs` | **TODO 1-3**: definicje narzędzi, wykonanie wywołania, sama pętla |
| `Program.cs` | składa całość: AGENTS.md do instrukcji systemowych, narzędzia, limity, wydruk śladu |

### A2. Na żywo (#18, ok. 20 min)
```powershell
dotnet run --project src/ToolShed.Agent -- "Jakie masz narzędzia?"
dotnet run --project src/ToolShed.Agent -- --save-trace "Ile zapłaci Anna (klient 1) za namiot (sprzęt 8) od soboty 5.12 do niedzieli 6.12.2026? Sprawdź z regulaminem, czy cena jest poprawna."
dotnet run --project src/ToolShed.Agent -- "Uruchom testy i powiedz, który jest czerwony i dlaczego."
```
Zapisz kroki, tokeny i narzędzia. Zobacz, jak działa zgoda na `run_tests`.

### A3. Asystent: narzędzia i 9 pytań klientów (#19, ok. 1,5-2 h)
1. Dodaj **co najmniej 3 własne narzędzia** (`ITool`). Propozycje:
   - `find_items` (katalog);
   - `check_availability` (`AvailabilityService`);
   - `get_deposit` (`DepositPolicy`);
   - `search_rules` (regulamin);
   - `customer_status`.
2. Każde narzędzie ma test z `FakeModel`.
3. Przepuść przez asystenta 9 pytań z `docs/projekt-s05/pytania-klientow.md`. Cel: **6 z 9 poprawnych**. Poprawność sprawdzasz sam, z regulaminem.
4. **Porównanie:** te same 9 pytań zadaj w dowolnym harnessie (Codex, OpenCode, Claude Code, Copilot). Kto odpowiedział lepiej, kto szybciej, kto wymyślał?

Model widzi **tylko** `Name`, `Description` i `Parameters`. Gdy nie sięga po narzędzie, popraw opis, a nie pytanie.

### Bonus A: subagent od środka (#20)
Narzędzie `delegate`: druga `AgentLoop` z czystą historią i tylko narzędziami do czytania. Porównaj tokeny z subagentem i bez niego.

---

## Ścieżka B: zespół agentów buduje „Rezerwacje”

Specyfikacja: `docs/projekt-s05/spec-rezerwacje.md`. Issue: **„S05 · B”**.

### B1. Zespół (ok. 30 min)
Zdefiniuj **co najmniej 3 role** jako subagentów w wybranym harnessie, np.:
- planista (tylko czyta, pisze plan);
- implementer;
- tester (testy według reguł RENT);
- recenzent (tylko czyta, ocenia zmianę ze specyfikacją).

| Harness | Gdzie definicje | Jak wywołać |
|---|---|---|
| Codex | `.codex/agents/<rola>.toml` (`name`, `description`, `developer_instructions`) | poproś w zwykłym języku: „użyj subagenta tester…” |
| OpenCode | `.opencode/agents/<rola>.md` (`mode: subagent`) | `@<rola>` |
| Claude Code | `.claude/agents/<rola>.md` (`name`, `description`, `tools`) | poproś w zwykłym języku albo przez `@` |
| inny | opisz w PR, jak to zrobiłeś | |

Ogranicz uprawnienia: planista i recenzent nie zmieniają plików.

### B2. Przebieg (ok. 1 h, głównie obserwacja)
Na gałęzi `<nick>/s05` zespół buduje funkcję według specyfikacji. Każda rola zostawia **artefakt** w `docs/runs/<nick>-s05/`: `plan.md`, `testy.md`, `recenzja.md`. Ty obserwujesz i notujesz:
- kiedy musiałeś interweniować;
- co agent zrobił źle;
- czy ktoś zauważył **pytanie otwarte** ze specyfikacji.

### B3. Porównanie: zespół vs jeden agent (ok. 30-45 min)
Na drugiej gałęzi `<nick>/s05-solo` (też z `s05-start`) daj **tę samą specyfikację jednemu agentowi**, bez subagentów. Porównaj:

| | Zespół | Jeden agent |
|---|---|---|
| czas (zegarek) | | |
| Twoje interwencje | | |
| testy: ile, zielone? | | |
| kryteria akceptacji spełnione | | |
| pytanie otwarte zauważone? | | |
| tokeny / koszt (jeśli harness pokazuje) | | |

Uwaga na darmowe limity: zespół robi kilka razy więcej wywołań modelu niż jeden agent.

---

## Oddajesz (obie ścieżki)
1. **Draft PR** `S05 · <nick> · A` albo `S05 · <nick> · B` z gałęzi `<nick>/s05`. Nie scalamy.
2. **Raport** w komentarzu pod „S05 · Projekt tygodnia” (wzór w issue).

Nie chcesz pokazywać PR całej grupie? Wyślij raport (i ewentualnie link do gałęzi albo zip) **prywatnie prowadzącemu na Teams**. Liczy się tak samo.

## Gdy coś nie działa
| Objaw | Przyczyna |
|---|---|
| `Brak zmiennej środowiskowej GEMINI_API_KEY` | klucz ustawiony w innym terminalu; `$env:` działa tylko w bieżącym |
| `Gemini zwrócił 429` | limit darmowego planu (na minutę albo na dzień): odczekaj, sprawdź limity w AI Studio |
| `Gemini zwrócił 400` po pierwszym narzędziu | do historii trafiła przepisana, a nie oryginalna wiadomość asystenta, albo `tool_call_id` się nie zgadza |
| `Gemini zwrócił 404` | zła nazwa modelu w `GEMINI_MODEL` |
| model kręci się w kółko | brak limitu kroków albo wynik narzędzia nie wraca do historii |
| subagent się nie uruchamia | zła nazwa pliku albo folderu; w Codex projekt musi być zaufany (`.codex/` działa tylko w zaufanych projektach) |
