---
name: testy-xunit
description: Pisze brakujące testy dla wskazanego obszaru kodu (plik/feature/namespace) lub reguły biznesowej.
---

# Testy xUnit dla reguły biznesowej

## Zasady
1. Reguły biznesowe znajdują się w komentarzach w kodzie wg regulamin.md Przypadki testowe dla reguł bierz z komentarzy. Każdy punkt reguły = co najmniej jeden test.
2. Uwzględniaj przypadki brzegowe, np. dla feature'a opłat za spóźnianie: zwrot w terminie, 1 dzień po (karencja), 2 dni po, opłata dokładnie 50 zł, dużo dni po, itd.
3. Nie zmieniaj kodu w src/, nawet jeśli test wykaże błąd: zgłoś to w raporcie.
4. Uzywaj xUnita.
<!--
Ćwiczenie: uzupełnij ten skill tak, żeby agent dopisał testy do `src/ToolShed/LateFee.cs` (reguła RENT-20).
Podpowiedzi, co tu wpisać:
- skąd agent bierze przypadki testowe (komentarz z regułą, każdy punkt reguły = co najmniej jeden test),
- przypadki brzegowe: zwrot w terminie, 1 dzień po (karencja), 2 dni po, opłata dokładnie 50 zł, dużo dni po,
- konwencja nazw: Metoda_Warunek_Oczekiwanie, jeden Assert na test albo [Theory] z [InlineData],
- gdzie zapisać plik (tests/ToolShed.Tests/LateFeeTests.cs) i że trzeba uruchomić `dotnet test`,
- czego nie robić (nie zmieniaj kodu w src/, nawet jeśli test wykaże błąd: zgłoś to w raporcie).
-->

## Kroki
1. Znajdź regułę w komentarzu.
3. Zaimplementuj co najmniej 1 test dla każdej reguły zgodnie z sekcją Zasady i zgodnie z konwencją nazw Metoda_Warunek_Oczekiwanie, jeden Assert na test albo [Theory] z [InlineData]. Jeśli masz sytuację, że uważasz, że powinien być więcej niż 1 Assert na test w [Fact] powiadom mnie o tym pod koniec zadania po raporcie z uzasadnieniem.
4. Zapisuj w tests/ToolShed.Tests w odpowiadającym pliku zgodnie z konwencją SomeFeature.cs -> SomeFeatureTests.cs.
5. Po każdym teście odpal ten test i w razie czego napraw test.
6. Przejdź do kolejnej reguły lub do kolejnego pliku, jeśli inputem nie był plik tylko feature/namespace.
7. Po napisaniu wszystkiego zweryfikuj raz jeszcze napisane testy i sprawdź czy reguły na pewno są pokryte.
8. Uruchom dotnet test na nowe testy i przejdź do raportu końcowego.

## Raport końcowy
1. w formie tabelki:
- nazwa testu (w nawiasie ikona czy przechodzi czy nie, jeśli nie, to opis to w podpunkcie "wynik testu jeśli fail")
- uwzględniania reguła
- Jedno, max. dwu-zdaniowy opis testu.
- wynik testu jeśli fail
2. Dodatkowe info (np. obecności testów gdzie przydatny byłby >1 Assert)
3. Na sam koniec podsumowanie ile stworzonych testów, ile pass, ile fail.