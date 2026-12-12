Codex Desktop, model do kodu: Luna 6

## R1. Podłącz serwer do swojego harnessu

Server MCP Toolshed podłączony do Codexa

Na pytanie _Jakie masz narzędzia z serwera toolshed?_ odpowiedział, ze w tej rozmowie nie ma narzedzi, ale widzi info, ze serwer jest wlaczony w Codex i dodal, zeby dac konkretne pytanie, to wtedy Codex powinien wymienic konkretne narzedzia, m.in. _list_items_, _get_quote_ i _search_knowledge_

Na pytanie _Ile kosztuje kosiarka od środy do piątku dla Piotra?_ odpowiedział, ze 180zł za 3 dni i ze kaucja 360zł. W logu widac, ze zostala uzyta integracja Toolshed. Zostaly wywolane narzedzia:

- _List items_ - brak argumentow, posluzylo do ustalenia id kosiarki

```json
"callId": "exec-28895d4c-1589-4f9a-9f8f-86bc62e3fdf1",
"invocation": {
    "server": "toolshed",
    "tool": "list_items",
    "arguments": {}
},
```

- _Get quote_- argumenty: klient(customerId), produkt(itemId), zakres dat (from i to), posluzylo do konkretnego wyliczenia kwoty

```json
"callId": "exec-be0c66d5-6d2d-4819-877f-86d6c8ed3f77",
"invocation": {
    "server": "toolshed",
    "tool": "get_quote",
    "arguments": {
        "customerId": 2,
        "from": "2026-12-16",
        "itemId": 3,
        "to": "2026-12-18"
    }
},
```

## R2. count_complaints i jedno własne narzędzie

**count_complaints** — Liczy reklamacje w wybranym miesiącu, z opcjonalnym filtrem miejsca i statusu.

Na pytanie _Czy są jakieś reklamacje?_ model uzył narzędzia _count_complains_

```json
"callId": "exec-e2c98325-71f3-40e8-924c-670d9646c87a",
"invocation": {
    "server": "toolshed",
    "tool": "count_complaints",
    "arguments": {
        "month": "2026-12"
    }
},
```

Odpowiedzią było, ze w grudniu 2026 nie bylo/nie ma adnych reklamacji

```json
{
  "month": "2026-12",
  "count": 0,
  "byType": {}
}
```

---

Jako dodatkowe narzędze dodałam _customer_status_.

**customer_status** — Sprawdza, czy klient może wypożyczać i podaje powód ewentualnej odmowy.

Do przetestowania czy model faktycznie sięgnie po narzędzie dodałam tez początkowo przykładowe zaległe wypozyczenie.  
Na pytanie _Czy Piotr Zieliński może teraz wypożyczyć sprzęt?_ model uzył narzędzia _customer_status_

```json
"callId": "exec-36172224-512a-450c-abe8-e53b75309cdb",
"invocation": {
    "server": "toolshed",
    "tool": "customer_status",
    "arguments": {
        "customerId": 2
    }
},
```

Odpowiedzią było, ze nie, bo jest zaległy zwrot

```json
{
  "customerId": 2,
  "customerName": "Piotr Zieliński",
  "canRent": false,
  "reasons": [
    "Zaległy zwrot: Drabina 3-częściowa, termin 2026-12-09 (RENT-70)."
  ]
}
```

## R4. AI w Twoim zespole

W rekturacjach technicznych jako assesor poza standardowym sprawdzaniem wiedzy muszę zdecydowanie bardziej skupiać się na zachowaniu kandydata, ustawieniu kamery itp pod kątem tego czy korzysta z AI podczas rozmowy technicznej. Bardzo utrudniło to prowadzenie rozmów, bo trudno jest tak naprawdę zweryfikowac czy ktoś ma odpalonego AI toola nawet w trakcie udostępniania ekranu.

W projekcie początkowo nie było a takiego parcia - mozna było korzystać z Copilota, ale nie trzeba było.  
Potem pojawił się Claude i znowu mozna bylo z niego korzystac, ale nie trzeba bylo.  
W miedzyczasie zewnetrzna firma przygotowywala marketplace ze skillami i calym workflow, ktore okazalo sie totalnie nietrafione w naszym przypadku, wiec temat trochę się zakończył. No a ostatnio dowiedzieliśmy się, ze góra mierzy czy uzywamy AI na podstawie tego czy PRki są "Co-authored by Clade" i jak nie ma tego wpisu, to znaczy, ze nie uzywamy AI. Takze właściwie w ciągu kilku ostatnich mięsiecy przeszliśmy od "mozecie korzystać z AI" do "musicie korzystac z AI i rozliczymy Was kazdej nie-AIowej PRki".

Tempo pracy na pewno trochę przyspieszyło, ale nie jakoś drastycznie, bo jednak weryfikacja co AI zrobił zajmuje czas, nikt się nie podpisze pod zmianami jak nie będzie ich rozumiał albo nie będą się podobać.

Jedna rzecz której się obawiam, to ze dla góry przestanie (a moze juz przestalo) być istotne czy generalnie jakosc kodu/projektu jest dobra a jedyne co będzie się liczyć to procentowe uzycie AI przez zespoly i szybkosc dowozenia rozwiazan kosztem jakosci
