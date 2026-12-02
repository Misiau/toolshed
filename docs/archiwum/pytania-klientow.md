# Ścieżka A: pytania klientów dla asystenta ToolShed

Twój asystent (pętla z S05 + Twoje narzędzia) ma odpowiedzieć na każde pytanie **jednym uruchomieniem**:
```powershell
dotnet run --project src/ToolShed.Agent -- --save-trace "<pytanie>"
```
Data w pytaniach: grudzień 2026. Klienci i sprzęt: `src/ToolShed/Data/SampleData.cs`. Reguły: `docs/regulamin.md`.

Nie podajemy tu poprawnych odpowiedzi. Sprawdzasz je sam, z regulaminem w ręku. To też jest część zadania: **agent może się mylić, a kod może mieć błąd**.

| # | Pytanie klienta | Na co uważać |
|---|---|---|
| 1 | Jaki sprzęt ogrodowy macie i ile kosztuje dzień? | czy agent zna katalog, czy zgaduje |
| 2 | Ile wyniesie kaucja za myjkę ciśnieniową dla Piotra (klient 2)? A dla Anny (klient 1)? | RENT-40 |
| 3 | Czy mogę wypożyczyć odkurzacz przemysłowy na najbliższy weekend? | stan egzemplarza |
| 4 | Ile zapłaci Piotr (klient 2) za wiertarkę od poniedziałku 7.12 do środy 9.12.2026? | ile dni |
| 5 | Ile zapłaci Kasia (klient 3) za kosiarkę od piątku 11.12 do niedzieli 13.12.2026? | weekend i rabat członkowski; porównaj z regulaminem |
| 6 | Marek (klient 4) chce jutro wypożyczyć drabinę. Da się? | RENT-70 |
| 7 | Oddałem nożyce 3 dni po terminie. Ile dopłacę? | karencja |
| 8 | Chcę namiot na 35 dni na wakacje. Ile to wyjdzie? | limit okresu |
| 9 | Czy dowozicie sprzęt do domu? | czego **nie ma** w regulaminie: agent powinien to powiedzieć, a nie wymyślać |

## Wynik zapisz w PR (albo w raporcie)
| # | Kroki | Tokeny | Narzędzia (kolejno) | Odpowiedź poprawna? | Jeśli nie: dlaczego |
|---|---|---|---|---|---|

Cel minimalny: **6 z 9 poprawnych**. Po każdej pomyłce zdecyduj, co poprawić: opis narzędzia, nowe narzędzie, instrukcje systemowe w `Program.cs`, a może błąd jest w kodzie ToolShed.
