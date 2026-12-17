"""Download the OMIE day-ahead price files once, unchanged, into data/source/omie-day-ahead-2023/.

Already done: the files are committed, so building the database needs no network. Kept to show where
the files come from, and to fetch another period. Run: `mise x -- python3 data/fetch_market_prices.py`.
Existing files are never overwritten. Python standard library only.
"""

import time
import urllib.error
import urllib.request
from datetime import date, timedelta
from pathlib import Path

TARGET = Path(__file__).resolve().parent / "source" / "omie-day-ahead-2023"
URL = "https://www.omie.es/en/file-download?parents=marginalpdbcpt&filename={name}"

# January and February, plus 1 March: OMIE days run on Spanish time, one hour ahead of Portugal, so the
# last hour of 28 February in Portugal is in the file of 1 March.
FIRST, LAST = date(2023, 1, 1), date(2023, 3, 1)


def download(day):
    """The day's file. A corrected file replaces version .1 with a higher number, so try them in turn."""
    for version in range(1, 6):
        name = f"{day}.{version}"
        time.sleep(0.3)  # be polite to a free public service
        try:
            content = urllib.request.urlopen(URL.format(name=name), timeout=30).read()
        except urllib.error.HTTPError as error:
            if error.code == 404:
                continue
            raise
        if not content.startswith(b"MARGINALPDBCPT;"):
            raise SystemExit(f"fetch_market_prices: unexpected content for {name}")
        return name, content
    raise SystemExit(f"fetch_market_prices: no file found for {day}")


def main():
    TARGET.mkdir(parents=True, exist_ok=True)
    fetched = 0
    for offset in range((LAST - FIRST).days + 1):
        day = f"marginalpdbcpt_{FIRST + timedelta(days=offset):%Y%m%d}"
        if any(TARGET.glob(f"{day}.*")):
            continue
        name, content = download(day)
        (TARGET / name).write_bytes(content)
        fetched += 1
    print(f"fetch_market_prices: {fetched} new file(s) in {TARGET.name}")


if __name__ == "__main__":
    main()
