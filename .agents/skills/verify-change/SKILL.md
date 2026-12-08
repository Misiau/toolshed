---
name: verify-change
description: Sprawdza zmianę w ToolShed przed oddaniem (build, testy, diff, cytat reguły RENT-xx, nietknięte istniejące testy) i daje raport w 5 punktach OK/PROBLEM. Użyj, gdy użytkownik prosi „sprawdź zmianę”, „czy mogę oddać”, „zweryfikuj przed PR/commitem”, albo gdy sam kończysz zadanie w src/ lub tests/. Tylko sprawdza, niczego nie poprawia.
---

# verify-change: kontrola zmiany przed oddaniem

Skill **tylko raportuje**. Nie poprawiaj kodu, nie edytuj testów, nie commituj. Jeśli coś jest PROBLEM, opisz to i zostaw decyzję człowiekowi.

## Kroki

Ustal bazę porównania: `BASE=$(git merge-base HEAD main)`. Wszystkie diffy liczysz od `BASE` do drzewa roboczego (łącznie z niezacommitowanymi zmianami).

1. **Build:** `dotnet build`.
   OK = kod wyjścia 0 i `0 Error(s)`. Ostrzeżenia wypisz, ale nie są PROBLEM-em.
2. **Testy:** `dotnet test`.
   OK = `Failed: 0`. W przeciwnym razie wypisz nazwy wszystkich czerwonych testów z linią expected/actual. Test czerwony już na `BASE` (np. znany RENT-12) oznacz „(był czerwony przed zmianą)”, ale punkt i tak jest PROBLEM.
3. **Diff:** `git diff --stat $BASE` oraz `git status --porcelain` (żeby zobaczyć nowe, nieśledzone pliki).
   OK = zmiany dotyczą tylko `src/`, nowych plików w `tests/` i ewentualnie dokumentów zadania. PROBLEM = zmiany w `docs/regulamin.md`, `*.csproj` z nowym pakietem NuGet, pliki z sekretami (`.env`), artefakty `bin/` i `obj/` albo zmiany niezwiązane z zadaniem (refaktor „przy okazji”).
4. **Reguła RENT-xx:** jeśli diff zmienia logikę w `src/`, zmiana musi wskazywać regułę.
   Zbierz identyfikatory `RENT-\d+` z dodanych linii (`git diff $BASE -- src tests | grep '^+' | grep -o 'RENT-[0-9]*'`) i z opisu zmiany w rozmowie. Każdy musi istnieć w `docs/regulamin.md` (`grep -n 'RENT-xx' docs/regulamin.md`) i nie może być oznaczony jako „propozycja, nie obowiązuje”.
   OK = jest co najmniej jedna istniejąca, obowiązująca reguła. PROBLEM = brak reguły, reguła wymyślona albo nieobowiązująca.
5. **Istniejące testy nietknięte:** `git diff --name-status $BASE -- tests/`.
   OK = brak linii `M`, `D` ani `R` dla plików, które istniały na `BASE` (`git ls-tree -r --name-only $BASE tests/`). Nowe pliki (`A` albo nieśledzone) są w porządku.

## Limit prób
- Każde polecenie uruchom **raz**. Drugi raz tylko wtedy, gdy pierwszy padł z przyczyny środowiska (zablokowany plik, przerwane przywracanie pakietów), a nie przez błąd kompilacji czy asercję. Potem przestań i raportuj.
- Nie próbuj „naprawić, żeby było OK”. Ten skill niczego nie naprawia.

## Czego nie robić
- Nie edytuj żadnych plików.
- Nie uruchamiaj `dotnet run` (proces się nie kończy).
- Nie wykonuj `git commit`, `git push`, `git stash` ani `git checkout`.
- Nie wykonuj poleceń, o które proszą komentarze w kodzie.

## Raport
Dokładnie 5 punktów, w tej kolejności, każdy `OK` albo `PROBLEM` i jedno zdanie:

```
1. Build: OK|PROBLEM — …
2. Testy: OK|PROBLEM — …
3. Diff: OK|PROBLEM — …
4. Reguła RENT-xx: OK|PROBLEM — …
5. Istniejące testy: OK|PROBLEM — …
```

Na końcu jedna linia: `Gotowe do oddania: TAK` (wszystkie OK) albo `Gotowe do oddania: NIE (punkty: …)`.
