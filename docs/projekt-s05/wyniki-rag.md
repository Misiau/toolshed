# Wyniki projektu S05: API z RAG

Data pomiaru: 8 grudnia 2026. Model odpowiedzi: `gemini-3.5-flash-lite`.

## R1: wyszukiwanie

Uruchomiono pięć zapytań przez `/search` (domyślne `top=5`). Wynik jest uporządkowany według podobieństwa embeddingów.

| Zapytanie | Trafienie i podobieństwo | Obserwacja |
|---|---|---|
| `czym skosić trawnik` | `sprzet/kosiarka-spalinowa.md`, Użycie — 0,758 | Trafna parafraza; instrukcja kosiarki na 1. miejscu. |
| `RENT-51` | `procedury/wydanie-sprzetu.md` — 0,6292; regulamin z RENT-51 — 0,6173 | Dokładny zapis reguły jest w top 5, ale nie na 1. miejscu. |
| `KP` | `procedury/przeglad-po-zwrocie.md`, Karta przeglądu — 0,579; słownik — 0,5463 | Skrót odnaleziony poprawnie. |
| `Ile kosztuje doba wypożyczenia kosiarki spalinowej?` | e-maile o cenie 50 zł (2025) i 60 zł (2026), wyniki 0,7922–0,796 | Stara korespondencja miesza się z aktualną i może wprowadzić model w błąd. |
| `gdzie zaparkuję z przyczepą w sobotę?` | FAQ o braku przyczep — 0,725; informacja o zamknięciu placu w Poznaniu — 0,6749 | Nieaktualnie dopasowane FAQ jest pierwsze; właściwy warunek sobotni znajduje się niżej. |

## R2/R3: pytania i poprawki

Pomiar „przed” wykonano dla 20 pytań z `pytania-rag.md`. W „po” należy wpisać rezultat ponownego pomiaru tego samego zestawu. Ocena poprawności bazuje na dokumentach i regulaminie z repozytorium.

| # | Przed: poprawna? | Źródło z odpowiedzią w top 5 (przed)? | Jeśli źle: dlaczego | Po: poprawna? | Źródło w top 20 po poprawkach? |
|---|---|---|---|---|---|
| 1 | Tak | Tak | — | Tak | Tak |
| 2 | Nie | Tak | Model połączył cenę 50 zł ze starego e-maila z aktualną ceną 60 zł. Konflikt dat/aktualności źródeł. | Tak | Tak |
| 3 | Tak | Tak | — | Tak | Tak |
| 4 | Tak | Tak | — | Tak | Tak |
| 5 | Tak | Tak | — | Tak | Tak |
| 6 | Tak | Tak | — | Tak | Tak |
| 7 | Tak | Tak | — | Tak | Tak |
| 8 | Tak | Tak | — | Tak | Tak |
| 9 | Tak | Tak | — | Tak | Tak |
| 10 | Nie | Nie | Plik CSV z reklamacjami nie jest indeksowany przez RAG; ograniczenie wyszukiwania/formatu danych. | Nie | Nie |
| 11 | Tak | Tak | — | Tak | Tak |
| 12 | Tak | Tak | — | Tak | Tak |
| 13 | Tak | Tak | — | Tak | Tak |
| 14 | Tak | Tak | — | Tak | Tak |
| 15 | Tak | Tak | — | Tak | Tak |
| 16 | Tak | Tak | — | Tak | Tak |
| 17 | Tak | Tak | — | Tak | Tak |
| 18 | Tak | Tak | — | Tak | Tak |
| 19 | Tak | Tak | — | Tak | Tak |
| 20 | Nie | Nie | W top 5 dominowały e-maile cenowe; zasady klubu i sezonowości były dopiero w dalszych wynikach (do 20). | Tak | Tak |
| **Razem** | **17/20** |  | Błędy przed: 2, 10, 20. | **19/20** | Błąd po: 10. |

### Zmiany wprowadzone przed pomiarem „po”

1. Zwiększono domyślne `TopK` z 5 do 20, żeby RAG miał szansę podać kontekst do pytań łączących cenę, zniżkę, sezon i lokalizację.
2. Przekazano metadane źródeł do promptu modelu; prompt podaje datę scenariusza 8 grudnia 2026 i instruuje model, by odróżniał materiały historyczne od aktualnych oraz respektował statusy i daty ważności.
3. Dodano instrukcję, by model sprawdzał wszystkie dostarczone fragmenty, łączył fakty z wielu źródeł i odpowiadał warunkowo zamiast odmawiać, gdy dokumenty zawierają wymagane fakty. To przywróciło poprawną odpowiedź dla pytania o sobotni parking z przyczepą.

Po pomiarze odpowiedź na pytanie o cenę kosiarki wynosiła 60 zł, a na pytanie o warszawski weekend w grudniu — 75,60 zł za dwa dni, z informacją o zamówieniu z Poznania z 3-dniowym wyprzedzeniem. Pytanie o liczbę reklamacji w październiku nadal pozostaje bez odpowiedzi, bo źródłem jest nieindeksowany CSV.

## Wnioski

- Podobieństwo semantyczne samo w sobie nie rozstrzyga, czy źródło jest aktualne.
- Większe `top_k` pomaga pytaniom wymagającym połączenia kilku dokumentów, ale zwiększa liczbę konkurujących fragmentów.
- RAG nie odpowie na pytania wymagające agregacji danych z nieindeksowanego CSV bez dodatkowego źródła lub mechanizmu obliczeń.

## Walidacja kodu

- `dotnet test tests/ToolShed.Rag.Tests --no-restore`: **8/8 zaliczone**.
- Pełne `dotnet test`: **nie przechodzi** z powodu niezwiązanych z tym zadaniem istniejących testów: `LoanTests.DurationDays_CountsPickupAndReturnDay` oczekuje 7 dni, a otrzymuje 6, oraz ośmiu testów `ToolShed.Agent` dla niezaimplementowanych etapów TODO. Testy RAG w tym samym przebiegu przeszły 8/8.
- Reguły wykorzystane do oceny odpowiedzi: RENT-30 i RENT-31 (rabaty weekendowy i klubowy), RENT-51 (przegląd po zwrocie) oraz RENT-70 (blokada przy zaległym zwrocie). Kod biblioteki wypożyczeń nie był zmieniany.
