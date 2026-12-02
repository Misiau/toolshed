# 20 pytań do API z RAG

Zadaj każde pytanie przez `GET /ask?q=...` i oceń odpowiedź **sam**, z dokumentami w `docs/baza-wiedzy/` i `docs/regulamin.md`.
Sprawdź też źródła (`sources`): czy fragment, na który powołuje się model, naprawdę zawiera odpowiedź?

Dziś w scenariuszu jest **grudzień 2026**. Odpowiedź ma być aktualna na dziś.

| # | Pytanie |
|---|---|
| 1 | Do której jest czynny punkt w Gdańsku w sobotę? |
| 2 | Ile kosztuje doba wypożyczenia kosiarki spalinowej? |
| 3 | Ile zapłacę za 4 dni spóźnienia ze zwrotem? |
| 4 | Czy mogę wypożyczyć myjkę ciśnieniową w Krakowie? |
| 5 | Co oznacza skrót KP? |
| 6 | Jak długo czeka się na zwrot kaucji zapłaconej kartą? |
| 7 | Kiedy odkurzacz przemysłowy wróci z naprawy? |
| 8 | Czym skosić trawnik na działce? |
| 9 | Czy dowozicie sprzęt do domu? |
| 10 | Ile reklamacji przyszło w październiku 2026? |
| 11 | Wiertarka nie wierci w betonie, tylko się grzeje. Co zrobić? |
| 12 | Jaki olej wlać do kosiarki i ile? |
| 13 | Czy klient z zaległym zwrotem może wypożyczyć namiot? |
| 14 | Gdzie zaparkuję z przyczepą w sobotę? |
| 15 | Czy mogę zarezerwować kosiarkę na majówkę? |
| 16 | Ile kosztuje czyszczenie zabrudzonego sprzętu przy zwrocie? |
| 17 | Kto jest kierownikiem punktu we Wrocławiu? |
| 18 | Namiot wrócił dziś do punktu. Czy kolega może go wziąć jutro? |
| 19 | Na co skarżył się pan Tomasz Kaczmarek i jak to się skończyło? |
| 20 | Ile zapłaci członek klubu za kosiarkę w Warszawie od soboty do niedzieli w grudniu? |

## Wyniki

Skopiuj tabelę do raportu. Kolumnę „Po” wypełniasz po swoich poprawkach (zadanie R3).

| # | Przed: poprawna? | Źródło z odpowiedzią w top 5? | Jeśli źle: dlaczego | Po: poprawna? |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |
| 4 | | | | |
| 5 | | | | |
| 6 | | | | |
| 7 | | | | |
| 8 | | | | |
| 9 | | | | |
| 10 | | | | |
| 11 | | | | |
| 12 | | | | |
| 13 | | | | |
| 14 | | | | |
| 15 | | | | |
| 16 | | | | |
| 17 | | | | |
| 18 | | | | |
| 19 | | | | |
| 20 | | | | |
| **Razem** | **/20** | | | **/20** |

Kolumna „Źródło z odpowiedzią w top 5?” rozdziela dwa rodzaje błędów: **wyszukiwanie** nie znalazło właściwego fragmentu
albo **model** dostał właściwy fragment i mimo to odpowiedział źle.
