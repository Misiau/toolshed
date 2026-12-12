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
