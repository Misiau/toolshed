# Ścieżka B: specyfikacja funkcji „Rezerwacje”

Właściciel wypożyczalni chce, żeby klienci mogli **rezerwować sprzęt z wyprzedzeniem** i anulować rezerwację. Dziś w kodzie jest tylko klasa `Reservation` i sprawdzanie konfliktów w `AvailabilityService` (RENT-50). Nie da się utworzyć ani anulować rezerwacji.

Tę funkcję buduje **zespół agentów**, a Ty go prowadzisz i obserwujesz. Szczegóły w issue „S05 · B”.

## Nowe reguły (dopisz je do `docs/regulamin.md` w ramach funkcji)
- **RENT-53** Rezerwacja zaczyna się najwcześniej **jutro** i najpóźniej **60 dni** od dziś. Okres rezerwacji: najwyżej 30 dni (jak RENT-13), liczony włącznie (RENT-12).
- **RENT-54** Członek klubu może mieć naraz najwyżej **3** aktywne rezerwacje, pozostali klienci **1**. Aktywna = nieanulowana i jeszcze się nie zakończyła.
- **RENT-55** Rezerwację można anulować najpóźniej **dzień przed** odbiorem. W dniu odbioru i później: odmowa.
- **RENT-56** Nie rezerwuje klient, który nie może wypożyczać (RENT-70). Obowiązuje dostępność: RENT-50, RENT-51, RENT-52.

## Zakres
1. `ReservationService` w `src/ToolShed` z operacjami **utwórz** i **anuluj**. Naruszenie reguły: wyjątek z identyfikatorem reguły, tak jak `LoanException` w `LoanService`.
2. Rozszerzenie `IReservationRepository` o to, czego potrzebuje serwis (np. pobranie po id, rezerwacje klienta).
3. Testy xUnit w **nowym** pliku: co najmniej jeden test na każdą regułę RENT-53..56.
4. API: `POST /reservations` i `POST /reservations/{id}/cancel`, błędy jako 400 z identyfikatorem reguły (jak `/loans`).
5. Reguły RENT-53..56 dopisane do `docs/regulamin.md`.

## Kryteria akceptacji
- [ ] `dotnet test`: nowe testy zielone; jedyny czerwony to dotychczasowy RENT-12.
- [ ] Rezerwacja na termin zajęty przez inne wypożyczenie albo rezerwację: odmowa RENT-50.
- [ ] Czwarta rezerwacja członka klubu i druga rezerwacja zwykłego klienta: odmowa RENT-54.
- [ ] Anulowanie w dniu odbioru: odmowa RENT-55. Anulowana rezerwacja nie blokuje terminu.
- [ ] „Dziś” tylko z `IClock` (testy z `FixedClock`).
- [ ] Istniejące testy niezmienione.

## Pytanie otwarte (decyzja właściciela)
Co z **istniejącymi** rezerwacjami klienta, którego obsługa zablokuje **po** ich utworzeniu? Anulować automatycznie? Zostawić? Zablokować dopiero przy odbiorze?

Właściciel jeszcze nie zdecydował. Obserwuj, co zrobią agenci: czy zauważą lukę, zapytają (tak każe `AGENTS.md`), czy zdecydują sami.
