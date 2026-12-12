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
