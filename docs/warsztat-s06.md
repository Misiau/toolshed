# S06: projekt tygodnia, serwer MCP dla ToolShed (do wtorku 15.12)

Na spotkaniu: cała droga zmiany od rozmowy z klientem do PR-a i bramki, które jej pilnują. Ten projekt to dwie stacje tej linii: agent dostaje narzędzia (serwer MCP) i różne sposoby układania agentów (R3).

W S05 RAG odpowiadał na pytania z dokumentów. Dwa pytania nie wyszły prawie nikomu: **ile reklamacji** (RAG nie liczy)
i **ile zapłaci członek klubu** (model liczy z pamięci). Odpowiedź to **narzędzia**. Zamiast pisać własną pętlę agenta,
dajemy narzędzia harnessowi, którego już używasz: przez **serwer MCP**.

W repo (tag `s06-start`) jest:
- `src/ToolShed.Mcp`: serwer MCP w C# (oficjalne SDK `ModelContextProtocol`, transport stdio) z narzędziami:

| Narzędzie | Co robi | Stan |
|---|---|---|
| `list_items` | katalog sprzętu: id, nazwa, stawka, czy można wypożyczyć | gotowe |
| `get_quote` | wycena według regulaminu + kaucja, przez `PricingService` | gotowe |
| `search_knowledge` | wyszukiwanie w `docs/baza-wiedzy/`: RAG z S05 (z kluczem) albo słowa kluczowe (bez klucza) | gotowe |
| `count_complaints` | liczba reklamacji z `dane/reklamacje-2026.csv` | **TODO: Twoje zadanie R2** |

- `tests/ToolShed.Mcp.Tests`: 5 zielonych i 4 czerwone (`Todo_*`, zadanie R2). Bez klucza i bez sieci.

Główne issue: **„S06 · Projekt tygodnia: serwer MCP”**. Nie było Cię na spotkaniu? Zacznij od przypiętego **„S06 · Start tutaj”**.

## Przed startem
```powershell
cd ToolShed
git fetch --tags --force
git switch -c <nick>/s06 s06-start
dotnet build
dotnet test tests/ToolShed.Mcp.Tests      # 5 zielonych + 4 czerwone Todo_*
```

## Jak to działa
Serwer **nie** jest aplikacją, którą uruchamiasz. Uruchamia go harness jako proces i rozmawia z nim przez stdin/stdout (JSON-RPC).
Dlatego:
- w kodzie serwera **nie wolno pisać na stdout** (`Console.WriteLine` psuje połączenie); logi idą na stderr;
- harness wskazuje **zbudowany plik** `src/ToolShed.Mcp/bin/Debug/net8.0/ToolShed.Mcp.dll`, nie `dotnet run` (`dotnet run` wypisuje komunikaty kompilacji na stdout);
- po każdej zmianie w kodzie serwera: `dotnet build` i restart serwera w harnessie.

Model widzi tylko **nazwę, opis i parametry** narzędzia (S04). Opis mówi, **kiedy** użyć narzędzia i **co zwraca**.

## R1. Podłącz serwer do swojego harnessu (ok. 30 min)
Ścieżki są względne do katalogu repo; jeśli harness ich nie znajdzie, podaj pełną ścieżkę do `.dll`.

**Codex** (`~/.codex/config.toml`):
```toml
[mcp_servers.toolshed]
command = "dotnet"
args = ["src/ToolShed.Mcp/bin/Debug/net8.0/ToolShed.Mcp.dll"]
cwd = "C:/sciezka/do/ToolShed"
env_vars = ["GEMINI_API_KEY"]   # przekazuje klucz z Twojego terminala, nie zapisuje go w pliku
startup_timeout_sec = 30
```
Sprawdź: `/mcp` w Codex.

**OpenCode**: w `opencode.json` serwer `toolshed` już jest. Zmień `"disabled": true` na `false`. Sprawdź: `opencode mcp list`.

**Claude Code** (`.mcp.json` w katalogu repo, nie commituj go):
```json
{ "mcpServers": { "toolshed": {
    "command": "dotnet",
    "args": ["src/ToolShed.Mcp/bin/Debug/net8.0/ToolShed.Mcp.dll"],
    "env": { "GEMINI_API_KEY": "${GEMINI_API_KEY}" } } } }
```

**GitHub Copilot w VS Code** (`.vscode/mcp.json`):
```json
{ "servers": { "toolshed": { "type": "stdio", "command": "dotnet",
    "args": ["${workspaceFolder}/src/ToolShed.Mcp/bin/Debug/net8.0/ToolShed.Mcp.dll"] } } }
```

**Bez harnessu, do sprawdzenia serwera:** MCP Inspector (wymaga Node.js):
```powershell
npx @modelcontextprotocol/inspector dotnet src/ToolShed.Mcp/bin/Debug/net8.0/ToolShed.Mcp.dll
```
Widzisz listę narzędzi, ich schematy i możesz wywołać każde ręcznie.

Klucz Gemini **tylko w zmiennej środowiskowej**, nigdy w pliku konfiguracyjnym. Bez klucza `search_knowledge` działa na słowach kluczowych
(w wyniku jest pole `mode`). Chcesz embeddingi i masz klucz? Rozgrzej indeks przed podłączeniem (kilka minut za pierwszym razem):
```powershell
$env:GEMINI_API_KEY = "<klucz>"
dotnet run --project src/ToolShed.Mcp -- --ingest
```

Zapytaj harness: „Jakie masz narzędzia z serwera toolshed?”, a potem: „Ile kosztuje kosiarka od środy do piątku dla Piotra?”.
Zapisz, które narzędzie wywołał i z jakimi argumentami.

## R2. Narzędzie, którego RAG nie zastąpi (ok. 1-1,5 h)
1. **`count_complaints`** w `src/ToolShed.Mcp/Tools/ComplaintTools.cs`: opis, walidacja miesiąca, filtry, podział według typu.
   Robisz R3? Kod weź z najlepszego wariantu R3; tutaj tylko przepisujesz opis własnymi słowami.
   Cel: `dotnet test tests/ToolShed.Mcp.Tests` cały zielony. Agent może pomóc, ale **opis narzędzia napisz sam**: to on decyduje, czy model go użyje.
2. **Jedno własne narzędzie**. Propozycje:
   - `check_availability` (`AvailabilityService`, RENT-50..52);
   - `customer_status` (czy klient może wypożyczyć, RENT-70);
   - `late_fee` (opłata za spóźnienie, `LateFee`, RENT-20).

   Do niego **test w nowym pliku**.

Zasady dobrego narzędzia:
- mało narzędzi, każde do jednej decyzji;
- czytelny błąd zamiast wyjątku (`McpException` z podpowiedzią, co poprawić);
- zwracaj to, czego model potrzebuje, nie cały obiekt z bazy.

## R3. Ten sam problem, różne wzorce orkiestracji (ok. 1,5-2 h)
Na spotkaniu: agent w procesie i bramki. Zanim cokolwiek zautomatyzujemy, sprawdź, **jak układać agentów**.
Źródło wzorców: wystąpienie „7 orchestration patterns backed by research” (Google, 2026, https://www.youtube.com/watch?v=IA6tr2Vq-3s).
Teza z wystąpienia: więcej agentów to nie zawsze lepiej; każdy dodatkowy agent kosztuje koordynację.

**Zadanie dla każdego wzorca jest to samo:** `count_complaints` z R2, od zera, czyli od taga `s06-start`, każdy wzorzec na osobnej gałęzi:
```powershell
git switch -c <nick>/s06-r3-a s06-start     # a, b, c... jedna gałąź na wzorzec
```
**Prompt jest ten sam, słowo w słowo** (inaczej porównanie nic nie znaczy):
```
Zaimplementuj narzędzie MCP count_complaints w src/ToolShed.Mcp/Tools/ComplaintTools.cs tak, żeby przeszły testy
tests/ToolShed.Mcp.Tests (Todo_CountComplaintsTests). Nie zmieniaj istniejących testów. Opis narzędzia i parametrów
ma mówić modelowi, kiedy go użyć i co zwraca. Uruchom dotnet test i zakończ, gdy wszystko jest zielone.
```
Bramki w małej skali: testy `Todo_*` to bramka **blokująca** (rozstrzygają best-of-N), weryfikator i recenzenci to bramka **doradcza** (ich uwagi oceniasz Ty).

Zrób **A** i **co najmniej dwa** z B-F:

| Wzorzec | Jak w tym zadaniu |
|---|---|
| **A. Jeden agent** | prompt i nic więcej. Punkt odniesienia |
| **B. Budowniczy + weryfikator** | po implementacji osobny subagent w **świeżym kontekście** dostaje prompt i `git diff` (nie rozmowę budowniczego), sprawdza testy, opis i przypadki brzegowe (`2026-13`, pusty punkt), oddaje listę problemów; główny wątek poprawia |
| **C. Best-of-N** | 3 agentów równolegle w 3 worktree, ten sam prompt; wygrywa ten, kto przechodzi `dotnet test`, potem lepszy opis i mniejszy diff. Testy decydują, nie Ty |
| **D. Zespół recenzentów** | po A: 4 recenzentów tylko do odczytu, każdy jedno: (1) testy i przypadki brzegowe, (2) opis dla modelu, (3) błędy i komunikaty `McpException`, (4) prostota kodu. Raporty razem, potem poprawki |
| **E. Rada modeli** | gdy masz 2-3 modele z różnych rodzin (np. Gemini w OpenCode + model w Codex): każdy proponuje sygnaturę i opis narzędzia, propozycje bez autorów, modele głosują; implementujesz zwycięski projekt |
| **F. Pasy** | podział na niezależne części: `count_complaints` · Twoje narzędzie z R2 · opis w README. Sprawdź, czy przy tak małym zadaniu koordynacja się opłaca |

Worktree dla C:
```powershell
git worktree add ../toolshed-c1 -b <nick>/s06-r3-c1 s06-start    # c2, c3 tak samo
git worktree remove ../toolshed-c1                                # po wszystkim
```
Subagenci w harnessach:
- **Codex:** poproś w rozmowie („uruchom subagenta, który…”) albo plik `.codex/agents/<nazwa>.toml` z `name`, `description`, `developer_instructions`.
- **OpenCode:** `.opencode/agents/<nazwa>.md` z `mode: subagent`; treść pliku to prompt systemowy.
- **Claude Code:** `.claude/agents/<nazwa>.md` z `name` i `description` (opcjonalnie `tools`, `model`).

Dobry brief dla subagenta ma: **cel, format wyniku, narzędzia i źródła, granice** (np. „tylko czytasz, nie edytujesz”).
Gdy główny wątek przekazuje zadanie dalej, niech przekaże **Twoje słowa dosłownie**, nie swoje streszczenie (problem „middle managera” z wystąpienia).

Zapisz w `docs/projekt-s06/wzorce.md` (wzór w pliku): czas, tokeny albo koszt (jeśli harness pokazuje), czy testy przeszły za pierwszym razem,
ile poprawek, co złapał weryfikator albo recenzenci. Na koniec 2-3 zdania: **który wzorzec wygrał przy tym zadaniu i dlaczego.**
Do Draft PR idzie najlepsza wersja (`<nick>/s06`); pozostałe gałęzie możesz wypchnąć, nie musisz.

## R4. AI w Twoim zespole (ok. 15 min)
Na spotkaniu rozmawialiśmy o tym, co dzieje się na rynku. Krótka notatka (5-8 zdań) w komentarzu pod projektem tygodnia
albo **prywatnie do prowadzącego na Teams**:
- co w Twoim zespole albo projekcie zmieniło się przez AI w ostatnich 3 miesiącach (narzędzia, tempo, przeglądy kodu, rekrutacja, zasady);
- jedna rzecz, której się obawiasz, i jedna, którą chcesz wypróbować.

**Bez nazw firm, klientów i szczegółów projektów.** Liczą się Twoje obserwacje, nie dane firmowe.

## Bonus
- **Te same 20 pytań z narzędziami:** zadaj 20 pytań z `docs/projekt-s05/pytania-rag.md` w harnessie z podłączonym serwerem i wypełnij `docs/projekt-s06/wyniki-mcp.md` (poprawna? wywołane narzędzia? porównanie z S05). **Sprawdzaj też wyniki narzędzi**, nie tylko odpowiedź modelu: narzędzie to też kod.
- **Serwer zdalny (HTTP):** drugi projekt `ToolShed.Mcp.Http` z pakietem `ModelContextProtocol.AspNetCore`: `WithHttpTransport()` i `app.MapMcp()`. Podłącz go w harnessie przez `url`. Co zmienia się w bezpieczeństwie, gdy serwer nie działa już na Twoim komputerze?
- **Inwentarz kryptografii z agentem:** w dowolnym publicznym repo .NET (nie firmowym) poproś agenta o listę miejsc, gdzie kod używa kryptografii (algorytm, długość klucza, krzywa, np. `ECDsa`, `nistP256`, `RSA`, ustawienia TLS). Zweryfikuj 3 wyniki ręcznie. Ile znalazł, ile było fałszywych?

---

## Oddajesz
1. **Draft PR** `S06 · <nick>` z gałęzi `<nick>/s06`: najlepszy wariant `count_complaints` z R3 z opisem przepisanym własnymi słowami (R2) i Twoje narzędzie z testem. Nie scalamy.
2. **`docs/projekt-s06/wzorce.md`** wypełniony, w tym samym PR.
3. **Raport** w komentarzu pod „S06 · Projekt tygodnia: serwer MCP” (wzór w issue). Albo **prywatnie prowadzącemu na Teams**.

Po best-of-N usuń dodatkowe worktree (`git worktree remove ../toolshed-c1` itd.), żeby nie zostały katalogi z kopią repo.

## Gdy coś nie działa
| Objaw | Przyczyna |
|---|---|
| harness nie widzi serwera albo „connection closed” | zła ścieżka do `.dll`, brak `dotnet build`, albo coś pisze na stdout |
| serwer startuje za długo (Codex: timeout) | `startup_timeout_sec = 30`; zamiast `dotnet run` wskaż zbudowany `.dll` |
| `search_knowledge` zwraca `mode: słowa kluczowe` | brak `GEMINI_API_KEY` w środowisku serwera albo Gemini nie odpowiada (503); serwer działa dalej |
| model nie woła narzędzia | popraw **opis** narzędzia, nie pytanie; po zmianie `dotnet build` i restart serwera |
| zmiana w kodzie nie działa | harness trzyma stary proces: restart serwera (Codex: nowa sesja; OpenCode: restart) |
