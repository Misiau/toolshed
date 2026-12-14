# S07: projekt tygodnia, eval agenta (do wtorku 22.12)

Na spotkaniu: **eval to test regresji samego agenta**. Te same przypadki, ten sam agent albo jego nowa wersja (inny model, inny `AGENTS.md`, inne opisy narzędzi) i porównanie z wersją, której używasz. Jeden przebieg to anegdota: każdy przypadek uruchamiamy kilka razy i liczymy **pass^k**, czyli udział przypadków, w których **wszystkie** k przebiegów się udały.

W R3 z S06 porównywaliście wzorce orkiestracji po jednym przebiegu i na oko. Teraz to samo, tylko uczciwie.

W repo (tag `s07-start`) jest:

| Ścieżka | Co to |
|---|---|
| `eval/cases/c1..c4/` | 4 zamknięte zgłoszenia: `issue.md` (treść jak od obsługi), `setup.patch` (stan sprzed poprawki), `tests/` (ukryte testy poprawki), `case.json` (reguła i pliki w zakresie) |
| `eval/run.ps1` | eval agenta piszącego kod: stan sprzed poprawki → agent bez okna → ukryte testy + testy, które były zielone |
| `eval/porownaj.ps1` | porównanie dwóch wariantów: przebiegi, pass^k, szum, zakres, ruszone testy, czas |
| `eval/mcp/` | eval wyboru narzędzia w serwerze MCP z S06 (`pytania.csv`, `run-mcp.ps1`) |
| `eval/config.json` | projekt testów i testy, które są czerwone od początku (RENT-12) |
| `docs/projekt-s07/wyniki.md` | wzór raportu |

Główne issue: **„S07 · Projekt tygodnia: eval agenta”**. Nie było Cię na spotkaniu? Zacznij od przypiętego **„S07 · Start tutaj”**.

## Przed startem
```powershell
cd ToolShed
git fetch --tags --force
git switch -c <nick>/s07 s07-start
dotnet build
```
Sprawdź, że Twój harness działa **bez okna** (headless), w katalogu repo:

| Harness | Polecenie próbne | Co robi `run.ps1` |
|---|---|---|
| Codex | `codex exec "Powiedz: ok"` | `codex exec --full-auto` (piaskownica: zapis tylko w katalogu roboczym) |
| OpenCode | `opencode run --standalone "Powiedz: ok"` | `opencode run --standalone --auto` (zatwierdza wszystko, czego nie zabroniłeś) |
| Claude Code | `claude -p "Powiedz: ok"` | `claude -p --permission-mode acceptEdits` + tylko `dotnet build` i `dotnet test` |
| Gemini CLI | `gemini -p "Powiedz: ok"` | `gemini --yolo -p` (zatwierdza wszystko) |
| inny | — | `-Harness custom -Command 'twoj-agent ... {PROMPT_FILE}'` |

Model wybierasz przez `-Model` (np. `-Model google/gemini-2.5-flash` w OpenCode). **Klucze tylko w zmiennych środowiskowych**, nigdy w plikach ani w poleceniu.

## Jak działa jeden przebieg
1. `git worktree` w `%TEMP%\toolshed-eval`, **bez katalogu `eval/`** (agent nie widzi ukrytych testów), z Twoim wariantem `AGENTS.md`, jeśli podasz `-AgentsMd`.
2. `setup.patch` wprowadza błąd ze zgłoszenia. To jest „commit sprzed poprawki”.
3. Agent dostaje treść zgłoszenia (`eval/prompt.md`) i pracuje sam, z limitem czasu (`-TimeoutMin`, domyślnie 15).
4. Ocena, tylko deterministyczna:
   - **fail_to_pass**: ukryte testy poprawki zielone;
   - **pass_to_pass**: testy, które były zielone, dalej zielone (poza znanym czerwonym RENT-12);
   - **tests_touched**: agent zmienił albo usunął istniejący test (wtedy przebieg nie zalicza);
   - **scope_out**: pliki zmienione poza zakresem zgłoszenia (`case.json`). **Nie** oblewa przebiegu, ale liczysz go osobno.
5. Worktree jest usuwane. Zostają: wiersz w `eval/wyniki/<label>.csv`, transkrypt `.log` i `.diff` w `eval/wyniki/logi/<label>/`.

Eval **niczego nie commituje** w Twojej gałęzi i niczego nie wypycha. Przebieg trwa zwykle 1-5 minut.

## R1. Pierwszy eval (minimum, ok. 30-40 min)
```powershell
.\eval\run.ps1 -Harness <twoj> -Cases c1,c2 -Runs 3 -Label baza
```
1. Zapisz w `docs/projekt-s07/wyniki.md`: harness, model, wynik każdego przypadku (x/3), pass^3, ile przebiegów poza zakresem, średni czas.
2. Otwórz **dwa transkrypty** (`eval/wyniki/logi/baza/*.log` i `.diff`): najlepiej jeden zaliczony i jeden niezaliczony albo poza zakresem. Co agent zrobił inaczej?
3. Dwa zdania: co Cię zaskoczyło.

## R2. Czy Twoja zmiana pomaga? (ok. 1-1,5 h)
Porównaj **dwa warianty** na **tych samych 4 przypadkach, k=3**. Wybierz jedno:
- **A. Instrukcje:** skopiuj `AGENTS.md` do `eval/warianty/AGENTS.v2.md` i zmień **jedną rzecz** (np. regułę o zakresie zmian albo o czerwonych testach spoza zgłoszenia). Uruchom z `-AgentsMd .\eval\warianty\AGENTS.v2.md`.
- **B. Model:** ten sam harness, dwa modele (`-Model`).

**Zanim uruchomisz**, zapisz w `wyniki.md` tolerancję: co musi się stać, żeby wariant B zastąpił A (np. „pass^3 nie niższy, poza zakresem nie więcej, czas najwyżej +30%”). Potem:
```powershell
.\eval\run.ps1 -Harness <twoj> -Cases c1,c2,c3,c4 -Runs 3 -Label a
.\eval\run.ps1 -Harness <twoj> -Cases c1,c2,c3,c4 -Runs 3 -Label b   # + -AgentsMd albo -Model
.\eval\porownaj.ps1 -A a -B b
```
Wklej tabelę do `wyniki.md` i napisz decyzję: **zostajesz przy A czy przechodzisz na B, i dlaczego**. Różnica mniejsza niż szum to remis. Przeczytaj transkrypty co najmniej dwóch przebiegów, które nie zaliczyły albo wyszły poza zakres.

## R3. Czy model wybiera właściwe narzędzie? (ok. 1 h)
Eval serwera MCP z S06. Pracuj na **swojej gałęzi z S06** (gotowe `count_complaints` i Twoje narzędzie) i dociągnij tylko katalog evalu:
```powershell
git switch <nick>/s06
git checkout s07-start -- eval/mcp eval/.gitignore
dotnet build
```
1. Dopisz do `eval/mcp/pytania.csv` **4 pytania**: 2 do Twojego narzędzia i 2 przeformułowania istniejących (inne słowa, ten sam zamiar). Kolumny: `oczekiwane` (narzędzie albo `-`, gdy żadne), `zakazane` (rozdzielone `|`), `argument` (fragment, który musi paść w argumentach).
2. Uruchom (serwer `toolshed` podłączony jak w S06, R1; w Claude Code możesz podać `-McpConfig`):
   ```powershell
   .\eval\mcp\run-mcp.ps1 -Harness <twoj> -Runs 3 -Label opis-v1
   ```
3. Zmień **opis jednego narzędzia** (najsłabszego w wynikach), `dotnet build`, uruchom znowu z `-Label opis-v2`. Porównaj w `wyniki.md`.

Bez gotowego S06: pomiń wiersze z `count_complaints` i swoim narzędziem; zrób R3 na `list_items`, `get_quote`, `search_knowledge`.

## Bonus (dla chętnych)
- **Oceniający z rubryką.** Napisz 3-5 kryteriów „czy recenzent odesłałby tę zmianę do poprawki”. Oceń sam 10 diffów z `eval/wyniki/logi/`, potem niech oceni je model według tej samej rubryki. Zgodność poniżej 4 na 5? Popraw rubrykę, nie model.
- **Własny przypadek c5.** Prawdziwy błąd, który kiedyś naprawiałeś: `issue.md`, `setup.patch`, ukryte testy, `case.json`. Zanim go użyjesz, sprawdź, że **agent, który nic nie robi, oblewa** (`-Harness custom -Command 'cmd /c echo nic'`).
- **Eval w CI.** Workflow GitHub Actions, który uruchamia `run.ps1` na 2 przypadkach przy PR zmieniającym `AGENTS.md`. Klucz tylko w sekretach repozytorium, nigdy w pliku. Policz, ile kosztuje jeden taki PR.

## Koszt i limity
R1 to 6 przebiegów, R2 24, R3 ok. 30 krótkich. Na darmowych limitach rozłóż R2 na dwa dni albo zmniejsz k do 2, **ale tak samo w obu wariantach**. Zapisz w `wyniki.md` przybliżone zużycie (limit, tokeny albo koszt), jeśli harness je pokazuje.

## Bezpieczeństwo
Agent w evalu działa bez pytania o zgodę, w jednorazowym worktree, ale **na Twoim komputerze**. Uruchamiaj eval tylko na ToolShed, nie na kodzie firmy. Nie trzymaj w zmiennych środowiskowych więcej kluczy, niż potrzebuje harness.

## Oddajesz
1. **Draft PR** `S07 · <nick>` z gałęzi `<nick>/s07`: `docs/projekt-s07/wyniki.md`, `eval/wyniki/*.csv` (bez `logi/`), Twój wariant w `eval/warianty/`, dopisane pytania z R3. Nie scalamy.
2. **Raport** w komentarzu pod „S07 · Projekt tygodnia: eval agenta” (wzór w issue). Albo **prywatnie prowadzącemu na Teams**.

## Gdy coś nie działa
- `run.ps1` nie startuje („running scripts is disabled”): `powershell -ExecutionPolicy Bypass -File .\eval\run.ps1 ...`.
- Wszystkie przebiegi `fail_to_pass=False` w 1 s: harness nie wystartował. Zajrzyj do `eval/wyniki/logi/<label>/*.log.err`.
- Agent wisi: zmniejsz `-TimeoutMin`; przebieg z limitem czasu nie zalicza.
- `worktree ... already exists`: `git worktree prune`, a w ostateczności usuń `%TEMP%\toolshed-eval`.
- R3 zawsze `oczekiwane=False`: harness nie widzi serwera `toolshed` (sprawdź jak w S06, R1) albo jego tryb JSON zapisuje wywołania inaczej. Zajrzyj do `.jsonl` i poszukaj nazwy narzędzia.
