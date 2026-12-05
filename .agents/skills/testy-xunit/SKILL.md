---
name: testy-xunit
description: Użyj tego skilla, kiedy masz napisać kompleksowe testy xUnit dla reguły biznesowej w ToolShed, w szczególności dla obliczania opóźnień zwrotów (reguła RENT-20).
---

# Testy xUnit dla reguły biznesowej

Ten skill definiuje procedurę pisania testów xUnit dla reguł biznesowych (takich jak `RENT-20` – opłata za spóźnienie w `src/ToolShed/LateFee.cs`).

## Kroki
1. **Analiza reguły:** Przeczytaj dokładnie regułę biznesową w `docs/regulamin.md` oraz komentarz w kodzie źródłowym (np. `src/ToolShed/LateFee.cs` dla RENT-20). Każdy punkt regulaminu i każdy przypadek brzegowy musi mieć swój test.
2. **Przypadki testowe:** Uwzględnij przypadki brzegowe i standardowe:
   - Zwrot w terminie lub wcześniej (0 zł).
   - 1 dzień po terminie (okres karencji, 0 zł).
   - 2 dni po terminie (pierwszy dzień płatny, np. 5 zł).
   - Opłata dokładnie równa limitowi maksymalnemu (np. dokładnie 50 zł).
   - Dużo dni po terminie (test przekroczenia limitu / kapitału, np. max 50 zł).
3. **Konwencja i jakość kodu testowego:**
   - Stosuj konwencję nazw metod: `Metoda_Warunek_Oczekiwanie` (np. `Calculate_WhenReturnedLate_ReturnsExpectedFee`).
   - Używaj pojedynczego asercjonowania na test lub odpowiednio parametryzowanych testów z `[Theory]` i `[InlineData]`.
   - Zapisz nowe testy w dedykowanym pliku (np. `tests/ToolShed.Tests/LateFeeTests.cs`).
4. **Weryfikacja:** Uruchom polecenie `dotnet test`, aby upewnić się, że testy kompilują się i przechodzą poprawnie.
5. **Zasada niezmienności kodu źródłowego:** **Nie zmieniaj kodu w `src/`**, nawet jeśli test wykaże błąd w logice biznesowej. Zamiast tego zgłoś zauważony błąd w raporcie końcowym.

## Raport końcowy
- Wskaż regułę biznesową (np. `RENT-20`).
- Wymień utworzone pliki testowe i kluczowe przypadki testowe.
- Podaj wynik wykonania `dotnet test`.
