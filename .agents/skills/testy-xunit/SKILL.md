---
name: testy-xunit
description: Uzyj tego skilla, gdy dodajesz lub przeglądasz testy xUnit w ToolShed.
---

# Testy xUnit dla reguły biznesowej

## Cel

Użyj tego skilla, aby dopisać testy zachowania zgodne z regułami podanymi w blokach <summary>. Źródłem prawdy jest `docs/regulamin.md`; komentarze w <summary> pomagają ustalić API, ale w razie rozbieżności obowiązuje regulamin.

## Kroki

1. Przeczytaj regułę w `docs/regulamin.md` i komentarz/API w pliku, do którego piszesz testy. Przełóż każdy punkt reguły na co najmniej jeden test.
2. Zapisz nowe testy w `tests/ToolShed.Tests`.
3. Nazwij testy według konwencji `Metoda_Warunek_Oczekiwanie`, np. `Calculate_OneDayLate_IsFree`. Każdy test powinien sprawdzać jedno zachowanie. Użyj jednego `Assert` na test.
4. Uruchom `dotnet test` z katalogu repozytorium i zapisz rzeczywisty wynik.
5. Jeśli test ujawni niezgodność, nie zmieniaj żadnego pliku w `src/`. Zgłoś błąd w raporcie, podając oczekiwane i otrzymane zachowanie.

## Raport końcowy

Podaj trzy punkty:

- **Reguła:** jaka reguła i testowane przypadki
- **Zmiana:** w jakim pliku była zmiana
- **Testy:** wynik `dotnet test`; wymień niezgodności wykryte w `src/`, jeśli wystąpiły.
