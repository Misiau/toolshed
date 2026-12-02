# S05: projekt tygodnia, API z RAG (do wtorku 8.12)

Na spotkaniu S05 omówiliśmy RAG u klienta: wciąganie dokumentów, embeddingi, indeks, wyszukiwanie hybrydowe, rerank, maile
i miejsca, gdzie sam RAG zawodzi. Teraz **sprawdzasz to na żywym systemie**.

W repo jest:
- **baza wiedzy** sieci ToolShed w `docs/baza-wiedzy/`: ok. 150 dokumentów (punkty, instrukcje, procedury, cenniki, zmiany regulaminu, FAQ, maile, transkrypty rozmów, CSV z reklamacjami). Jest fikcyjna, ale ma problemy jak u prawdziwego klienta;
- **działające API z RAG** w `src/ToolShed.Rag` (.NET 8, Microsoft.Extensions.AI, Microsoft.Extensions.VectorData, Gemini).

Twoje zadanie: **uruchomić, zmierzyć, poprawić, zmierzyć znowu.** Kod możesz pisać ze swoim agentem (dowolny harness), ale mierzysz i oceniasz Ty.

Główne issue: **„S05 · Projekt tygodnia: API z RAG”**. Nie było Cię na spotkaniu? Zacznij od przypiętego **„S05 · Start tutaj”**.
Poprzednia wersja projektu (ścieżki A/B) jest w `docs/archiwum/`; nie trzeba jej robić.

## Przed startem
```powershell
cd ToolShed
git fetch --tags --force
git switch -c <nick>/s05-rag s05-rag-start
dotnet test tests/ToolShed.Rag.Tests      # 6 zielonych, bez klucza i bez sieci
```
Pełne `dotnet test` pokaże też stare czerwone testy z S03 i S04 (RENT-12, `Todo*`). Tak ma być, nie dotyczą tego projektu.

Klucz Gemini (AI Studio) trzymaj **tylko w zmiennej środowiskowej**:
```powershell
$env:GEMINI_API_KEY = "<klucz>"        # tylko ta sesja terminala
```
Klucz nigdy nie trafia do pliku w repozytorium, do PR ani na czat. W darmowym planie Gemini dane mogą posłużyć Google do ulepszania produktów,
więc używaj **tylko dokumentów ToolShed, nigdy firmowych ani prywatnych**.

## Uruchomienie
```powershell
dotnet run --project src/ToolShed.Rag
```
Pierwszy start liczy embeddingi całej bazy: kilkaset fragmentów, kilka minut na darmowym planie. Przy limicie (błąd 429) program sam czeka i ponawia.
Wektory zapisują się w `.rag-cache/` (poza gitem), więc kolejne starty trwają sekundy.

W drugim terminalu:
```powershell
irm "http://localhost:5090/search?q=olej do kosiarki"          # fragmenty i podobieństwo, bez modelu czatu
irm "http://localhost:5090/ask?q=Ile kosztuje kosiarka?" | ConvertTo-Json -Depth 5
irm -Method Post http://localhost:5090/ingest                   # po zmianie dokumentów albo podziału
```

## Co jest w środku
| Plik | Co robi |
|---|---|
| `MarkdownChunker.cs` | dzieli pliki .md po nagłówkach `##`/`###`, długie sekcje po akapitach; czyta frontmatter |
| `KnowledgeChunk.cs` | wpis w indeksie: tekst, wektor (3072 liczby), źródło, nagłówek, typ, metadane |
| `KnowledgeIngestor.cs` | pliki → fragmenty → embeddingi (z pamięcią na dysku) → kolekcja wektorów |
| `RagService.cs` | `/search`: embedding pytania i top-k; `/ask`: prompt z fragmentami i odpowiedź modelu |
| `Program.cs` | konfiguracja, Gemini przez endpoint zgodny z OpenAI, magazyn wektorów w pamięci, endpointy |

Ustawienia zmieniasz zmiennymi: `GEMINI_MODEL`, `RAG_TOP_K` (domyślnie 5), `RAG_CHUNK_CHARS` (1500), `RAG_EMBEDDING_MODEL`.

---

## R1. Obejrzyj wyszukiwanie (ok. 30 min)
Zadaj przez `/search` co najmniej 5 zapytań, w tym:
- jedno innymi słowami niż w dokumentach (np. „czym skosić trawnik”);
- jedno z kodem albo skrótem (np. „RENT-51”, „KP”);
- jedno o cenę sprzętu.

Zapisz, które źródła wracają, jakie mają wyniki podobieństwa i co Cię zaskoczyło.

## R2. Zmierz: 20 pytań (ok. 1 h)
Przepuść przez `/ask` 20 pytań z `docs/projekt-s05/pytania-rag.md` i wypełnij tabelę „Przed”. Oceniasz sam, z dokumentami.
To jest Twój **punkt odniesienia**: bez niego nie wiesz, czy poprawka coś dała.

## R3. Popraw i zmierz znowu (ok. 1,5-2 h)
Wybierz **co najmniej dwie** poprawki, wdróż je i wypełnij kolumnę „Po”. Propozycje:

| Poprawka | Na jaki problem |
|---|---|
| metadane w prompcie albo filtr na `obowiazuje_do`, `status`, `data` | stare cenniki, aneksy, maile z nieaktualną informacją |
| dzisiejsza data w instrukcji systemowej | „aktualne na dziś”, sezonowość |
| czyszczenie maili przed embeddingiem (bez cytatów i stopek) | maile wygrywają podobieństwem dzięki stopce, nie treści |
| wyszukiwanie hybrydowe: słowa kluczowe + wektory, połączone przez RRF | kody i skróty (RENT-xx, KP) |
| rerank: model ocenia 15-20 kandydatów, do promptu idzie 5 najlepszych | trafny fragment jest w top 20, ale nie w top 5 |
| inny podział na fragmenty albo inne `RAG_TOP_K` | za długie albo za krótkie fragmenty |
| narzędzie do CSV (`dane/reklamacje-2026.csv`): endpoint albo funkcja wołana przez model | pytania „ile”: RAG nie liczy |

Agent może napisać kod, ale **każdą poprawkę wyjaśnij w PR jednym zdaniem**, własnymi słowami.
Nowe testy dodawaj w nowych plikach; istniejących nie zmieniaj, żeby przeszły.

## Bonus
- **Qdrant w Dockerze** zamiast pamięci: `docker run -p 6333:6333 qdrant/qdrant` i konektor `Microsoft.SemanticKernel.Connectors.Qdrant` (zmiana w `Program.cs`).
- **Lokalnie przez Ollama**, gdy dane nie mają wychodzić z komputera: endpoint `http://localhost:11434/v1`, model embeddingów np. `bge-m3`. Uwaga: inna liczba wymiarów (`KnowledgeChunk.Dimensions`).
- **Agent** zamiast stałej ścieżki: wyszukiwanie jako narzędzie (Microsoft Agent Framework, `AsAIAgent` + `AIFunctionFactory`). Model sam decyduje, ile razy szukać.

---

## Oddajesz
1. **Draft PR** `S05 · <nick> · RAG` z gałęzi `<nick>/s05-rag`. Nie scalamy.
2. **Raport** w komentarzu pod „S05 · Projekt tygodnia: API z RAG”: tabela wyników przed i po, lista poprawek i 3 zdania wniosków
   (co najbardziej pomogło, czego RAG nie zrobi bez dodatkowej struktury).

Nie chcesz pokazywać PR całej grupie? Wyślij raport **prywatnie prowadzącemu na Teams**. Liczy się tak samo.

## Gdy coś nie działa
| Objaw | Przyczyna |
|---|---|
| `Brak zmiennej środowiskowej GEMINI_API_KEY` | klucz ustawiony w innym terminalu; `$env:` działa tylko w bieżącym |
| długie czekanie, `limit zapytań (429)` | minutowy limit darmowego planu; program sam ponawia. Przy limicie dziennym spróbuj jutro albo użyj Ollama |
| `404` od Gemini | zła nazwa modelu w `GEMINI_MODEL` |
| po zmianie podziału wyniki się nie zmieniają | uruchom ponownie albo wywołaj `POST /ingest`; nowe fragmenty dostaną nowe embeddingi |
| port 5090 zajęty | `$env:ASPNETCORE_URLS = "http://localhost:5091"` |
