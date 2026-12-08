### S05: API z RAG

Codex Desktop, model Gemini 3.8 Flash

## R1. Obejrzyj wyszukiwanie 

| Pytanie                             | Źródła i wyniki podobieństwa                                                                                                                                                                                                                         | Co mogło zaskoczyć                                                                                                                                   |
| ----------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------- |
| Czym skosić trawnik?                | Źródłem była baza wiedzy `sprzet/kosiarka-spalinowa.md` — kolejno sekcje „Użycie” (0,758), „Dane” (0,7299), „Przed pierwszym uruchomieniem” (0,7019), „Zwrot” (0,6949) i `maile/2026-10-15-11.md` — sezonowa dostępność kosiarek (0,7066)            | Ogólnie 2 pierwsze wyniki (Uzycie i Dane) pasują do pytania, natomiast pozostale tematycznie są związane, ale nie odpowiadają na zadane pytanie      |
| RENT-12                             | Źródłem była baza wiedzy `procedury/wydanie-sprzetu.md` — „Uwagi” (0,6618) oraz `regulamin.md` — „Okres wypożyczenia” (0,6323) i wstęp (0,6117). Pojawiły się też sekcje o kaucji (0,591) i rabacie za długie wypożyczenie (0,5904).                 | Właściwe źródła są na pierwszych dwóch miejscach, w pozostałych pojawiły się fragmenty o innych regułach                                             |
| Ile kosztuje wypożyczenie kosiarki? | Źródłem były maile `2025-11-16-016.md` (0,7652), `2025-09-25-028.md` (0,7639), `2025-10-14-018.md` (0,7605), `2026-11-14-075.md` (0,7599), `2026-03-18-060.md` (0,7596)                                                                              | We wszystkich była cena kosiarki, ale w jednych 50zł za dobę a w innych 60zł. Najnowszy mail nie jest na pierwszym miejscu w wyniku                  |
| KP                                  | Źródłem była baza wiedzy - `procedury/przeglad-po-zwrocie.md` — „Karta przeglądu (KP)” (0,579), `slownik.md` (0,5463) i `procedury/przyjecie-zwrotu.md` — „Kroki” (0,5359), punkt Kraków Podgórze (0,5332) i rozmowa na infolinii o dowozie (0,5308) | Pierwsze trzy wyniki dotyczą karty przeglądu. Ciekawe powiązanie z tym „Kraków Podgórze”,a. rozmowa na infolinii nie wygląda na jakkolwiek w temacie |
| Jaki olej pasuje do kosiarki?       | Źródłem była baza wiedzy - `sprzet/kosiarka-spalinowa.md` — „Przed pierwszym uruchomieniem” (0,8183), „Użycie” (0,7328), „Typowe problemy” (0,7174), „Dane” (0,7136). Mail o sezonowej dostępności (0,6972)                                          | Pierwszy fragment odpowiada wprost: SAE 30 lub 10W-30, ok. 0,6 l. Pozostałe wyniki dotyczą kosiarki, ale nie podają konkretnego oleju                |

## R2: zmierz 20 pytań (/ask)

Ustawiony model: **gemini-3.8-flash**

Obserwacje :

- czas odpowiedzi jest mega długi w porównaniu z lokalnym search
- Gemini bardzo często (non stop) zwraca 503, podmiany klucza API nic nie dają, limit jest git, wygląda na jakieś tymczasowe problemy z Gemini
- curl na https://generativelanguage.googleapis.com/v1beta/openai/chat/completions zwraca 200, a robione chwilę póxniej zapytanie na http://localhost:5090/ask?q=Ile%20kosztuje%20doba%20wypo%C5%BCyczenia%20kosiarki%20spalinowej juz zwraca 503 i timeout
