# OMIE day-ahead prices, January–February 2023

Hourly day-ahead market prices for the Iberian market, one file per day, **unchanged** as downloaded
on 2026-12-17 by [`data/fetch_market_prices.py`](../../fetch_market_prices.py).

| | |
|---|---|
| **Publisher** | OMIE, the Iberian market operator, <https://www.omie.es> |
| **Files** | `marginalpdbcpt_YYYYMMDD.N`, 2023-01-01 to 2023-03-01; `N` is the version (a corrected file has a higher number) |
| **Columns** | year; month; day; hour; price Portugal; price Spain (€/MWh) |
| **Time** | Spanish time, one hour ahead of Portugal; hour 1 starts at 00:00 |
| **Terms of use** | Not checked yet. Check them before publishing this repository, and name OMIE as the source |

The column order isn't in the files. It follows public code that reads them; the two prices differ only
in hours when the connection between the countries is full.
