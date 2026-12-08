# Plan: zgłoszenie #6, nowa reguła RENT-33

## Zgłoszenie (właściciel)
> Wprowadzamy RENT-33: od 7 dni wypożyczenia dajemy 15% rabatu. Rabat długoterminowy nie łączy się z innymi rabatami. Ma działać od przyszłego tygodnia, dopiszcie to do cennika.

## Sprzeczności z regulaminem (STOP: decyzja właściciela)
1. **RENT-31**: „Rabat członkowski **zawsze** się należy.” Zgłoszenie mówi, że RENT-33 „nie łączy się z innymi rabatami”. Dla członka klubu przy wypożyczeniu ≥ 7 dni obie reguły nie mogą obowiązywać naraz.
2. **RENT-30**: dni weekendowe są 30% tańsze „także gdy jest to dzień odbioru albo zwrotu”. Regulamin nie przewiduje wyjątku, a zgłoszenie wyklucza łączenie z „innymi rabatami”, więc też z weekendowym. Trzeba ustalić, czy weekendowy to „rabat” w rozumieniu RENT-33.
3. **„Od przyszłego tygodnia”**: nie wiadomo, od jakiej daty i do jakiej daty ją przykładać (data odbioru? data wyceny z `IClock`?). Dziś jest 2026-12-07 (poniedziałek).

Opcje do wyboru przez właściciela:
- A. Klient dostaje **korzystniejszy** z wariantów: (weekendowy + członkowski) albo 15% długoterminowego. Rabat członkowski nadal „się należy”, ale w porównaniu.
- B. Członkowski łączy się z RENT-33 (wyjątek od „nie łączy się”), weekendowy nie.
- C. RENT-33 zastępuje wszystkie rabaty, a RENT-31 trzeba zmienić w regulaminie.

## Kroki (po decyzji)
1. Dopisać RENT-33 do `docs/regulamin.md` w brzmieniu zatwierdzonym przez właściciela (usunąć „propozycja, nie obowiązuje”). W razie potrzeby doprecyzować RENT-31.
2. **Czerwony test** w nowym pliku `tests/ToolShed.Tests/LongRentalDiscountPricingTests.cs`; uruchomić i zobaczyć, że nie przechodzi.
3. Kod w `src/ToolShed/Pricing/PricingService.cs`: stała `LongRentalDiscountRate = 0.15m`, `LongRentalMinDays = 7`, wybór rabatu według decyzji. Data obowiązywania: stała `DateOnly` porównywana z datą odbioru, bez `DateTime.Now`.
4. `PriceQuote`: nowe pole `LongRentalDiscount` dodane **na końcu** rekordu (kod tworzy go tylko w `PricingService`, testy go nie konstruują).
5. `dotnet test` → subagent **tester** → `test.md`.
6. Subagent **reviewer** → `review.md`; poprawki, najwyżej 2 rundy.

## Testy (nowy plik, czas z `TestData`)
- 6 dni → brak RENT-33 (granica).
- 7 dni, dni robocze + weekend, klient zwykły → 15% od ceny bazowej, bez weekendowego (albo korzystniejszy wariant, zależnie od decyzji).
- 7+ dni, członek klubu → zachowanie zgodne z decyzją (A/B/C).
- Odbiór przed datą obowiązywania → stare zasady (RENT-30/31).
- RENT-32: minimum 15 zł nadal obowiązuje.

## Ryzyka
- Zmiana `PriceQuote` dotyka API (`GET /items/{id}/quote`): w JSON pojawi się nowe pole. Zmiana jest addytywna.
- `LoanService` używa `Quote` przy tworzeniu wypożyczenia, więc ceny wypożyczeń ≥ 7 dni się zmienią. To zamierzone.
- Istniejące testy cennika: muszą zostać zielone bez zmian. Sprawdzone: żaden nie wycenia ≥ 7 dni (najdłuższy to 4 dni; 31 dni w `LoanServiceTests` kończy się wyjątkiem RENT-13).
- `TestData.Monday` = 2026-03-02, czyli przed datą obowiązywania. Nowe testy RENT-33 potrzebują własnej daty bazowej po dacie startu.
- Czerwony `LoanTests.DurationDays_CountsPickupAndReturnDay` (RENT-12, `Loan.cs`) jest poza zakresem i zostaje czerwony.
- W drzewie roboczym są niezacommitowane zmiany z #7 (`PricingService.CountWeekendDays`, `WeekendReturnDayPricingTests.cs`). Nie ruszam ich, ale diff do review je zawiera; reviewer dostanie informację, co jest z #6.
