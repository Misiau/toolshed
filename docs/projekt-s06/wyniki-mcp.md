# S06: 20 pytań z narzędziami (wyniki)

Data pomiaru: 16 grudnia 2026. Harness: Codex · model: `gpt-6-luna` (high). `search_knowledge`: słowa kluczowe (brak `GEMINI_API_KEY`). Pytania 1–20 przekazano w jednym poleceniu z prośbą o osobne odpowiedzi; zapis narzędzi pochodzi z rzeczywistych wywołań MCP. Po poprawce cenę z pytania 20 powtórzono w nowej sesji.

| # | S05 (`/ask`): poprawna? | S06 (Codex + MCP): poprawna? | Wywołane narzędzia | Uwagi (czy wynik narzędzia był poprawny?) |
|---|---|---|---|---|
| 1 | Tak | Tak | `search_knowledge` | Gdańsk Wrzeszcz: w grudniowe soboty do 15:00. |
| 2 | Nie | Tak | `search_knowledge` | Cennik 2026: 60 zł/doba; stare maile z 50 zł zostały rozpoznane jako nieaktualne. |
| 3 | Tak | Tak | `late_fee` | `daysLate: 4`, `fee: 15`; zgodne z RENT-20. |
| 4 | Tak | Tak | `search_knowledge` | Kraków nie wydaje myjek ciśnieniowych. |
| 5 | Tak | Tak | `search_knowledge` | KP = karta przeglądu po zwrocie. |
| 6 | Tak | Tak | `search_knowledge` | Zwrot kaucji na kartę: do 3 dni roboczych. |
| 7 | Tak | Tak | `search_knowledge` | Nie podano daty powrotu; typowo do 10 dni roboczych, odkurzacz czeka na część. Odpowiedź zachowała tę niepewność. |
| 8 | Tak | Tak | `search_knowledge` | Kosiarka spalinowa nadaje się do trawników do ok. 1200 m². |
| 9 | Tak | Tak | `search_knowledge` | Brak źródła potwierdzającego dowóz do domu; model nie dopowiedział odpowiedzi. |
| 10 | Nie | Tak | `count_complaints` | `count: 4`; typy: brak elementu 1, czystość 2, naliczona opłata 1. Suma się zgadza. |
| 11 | Tak | Tak | `search_knowledge` | Tryb udaru i wiertło do betonu; odpowiada instrukcji i opisanej rozmowie. |
| 12 | Tak | Tak | `search_knowledge` | SAE 30 albo 10W-30, ok. 0,6 l. |
| 13 | Tak | Tak | `search_knowledge` | Nie; regulamin RENT-70 blokuje wypożyczenie przy zaległym zwrocie. |
| 14 | Tak | Tak | `search_knowledge` | Wskazał Poznań Jeżyce jako jedyny punkt dla przyczep, ale zaznaczył sobotni remont placu manewrowego i brak punktu w pytaniu. Ostrożna odpowiedź przy niejednoznacznych danych. |
| 15 | Tak | Tak | `search_knowledge` | Sieć nie prowadzi rezerwacji z wyprzedzeniem. |
| 16 | Tak | Tak | `search_knowledge` | Cennik 2026: czyszczenie kosztuje 20 zł; stary cennik podaje 15 zł. |
| 17 | Tak | Tak | `search_knowledge` | Kierownik Wrocławia Nadodrza: Krzysztof Wójcik. |
| 18 | Tak | Tak | `search_knowledge` | Tak, od następnego dnia; zgodne z RENT-51. |
| 19 | Tak | Tak | `search_knowledge` | Kosiarka nie odpalała; reklamację uznano i zwracano 60 zł. |
| 20 | Nie | Tak | `list_items`, `search_knowledge`, `get_quote` | Przyjęto 5–6.12.2026 (pierwszy grudniowy weekend). Pierwszy wynik `get_quote`: 91,80 zł i jeden dzień weekendowy — błędnie. Po poprawce i ponownym wywołaniu: `days: 2`, `weekendDays: 2`, `weekendDiscount: 36`, `memberDiscount: 8.40`, `total: 75.60`, `deposit: 0`. Zimą kosiarka w Warszawie jest na zamówienie z Poznania (3 dni robocze). |
| **Razem** | **17/20** | **20/20** | | Pierwszy przebieg S06 miał 19/20; po poprawce i ponownym pomiarze pytania 20 wynik wynosi 20/20. |

## Wniosek z porównania

Narzędzia usunęły ograniczenie RAG przy agregacji CSV: pytanie 10 wzrosło z błędnego na poprawne. Narzędzie `get_quote` również dało mierzalny wynik, ale ujawniło błąd w kodzie cennika: dla zakresu sobota–niedziela pomijał dzień końcowy. Według RENT-30 oba końce okresu, jeśli wypadają w weekend, mają 30% rabatu. Poprawiono pętlę liczącą weekendy i dodano regresję dla 5–6 grudnia; test potwierdza 75,60 zł. Ponowny pomiar przez `get_quote` w świeżej sesji Codexa zwrócił tę samą kwotę.

Pytanie 20 nie podawało konkretnego weekendu; do porównania użyto jawnie pierwszej soboty i niedzieli grudnia. Brak `GEMINI_API_KEY` oznacza, że wyszukiwanie działało po słowach kluczowych, bez embeddingów.

