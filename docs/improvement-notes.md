# Improvement notes

Open work, findings and decisions. Remove an item once it is done (the commit message says what was
done). Decisions to leave something as it is stay here, with their reasons.

## Phase 2: overview and balance (planned 2026-12-07)

- **Account names.** Let each account get a short name (main, virtual card, EUR savings), stored in
  money.db. Use it in the account filter, the Import page, and a narrow Account column in the
  transactions grid. Today these show the full 24-digit number.
- **Balance chart.** The export has no balance column. Ask for one known balance per account (an
  anchor: amount on a date, read from the bank app) and compute the balance from the transactions
  around it. One line per account, in the account's currency.
- **Overview page.** Month-by-month money in, money out and net; the top categories and
  counterparties of the selected month; pending total.
- **Own categories.** Rules that map a counterparty or note (contains / regex) to a category of my own.
  The bank category stays as it is. Plus counterparty merging ("PAYPAL *SPOTIFY*P7K2M9" →
  "Spotify"). The card terminal IDs in `Közlemény` (`2026.12.05 4400112233 …`) need cleaning first.
- **Internal transfers.** Piggy-bank deposits and withdrawals (`PERSELYSZÁMLA …`, the only rows with an
  `Ellenoldali számlaszám`), top-ups of the virtual card account, and moves to the EUR account are not
  spending. Mark them so the totals can leave them out. Today they count as money in and out.
- **Counterparty and category ordering across currencies** (`PeriodGrouping.Group`): groups are ordered
  by the sum of absolute amounts, adding HUF and EUR as if they were the same unit. This is harmless while
  EUR rows are few. Fix it with the EUR conversion (Phase 4).

## Phase 3: plan vs actual (planned 2026-12-07)

- Read the spending plan workbook (today `D:\Other\Money v2.xlsx`, to be copied into the data folder as
  "Spending Plan.xlsx") and compare its planned amounts with the actual totals per month and category.
  This needs Phase 2's own categories so both sides use the same names.
- Recurring payments: detect counterparties that charge about the same amount every month
  (subscriptions, insurance, utilities). Show the next expected date and flag a missing or changed one.
- Later: move the planning itself into the app.

## Phase 4: later (planned 2026-12-07)

- EUR → HUF conversion with daily rates (OTP or MNB) for totals across accounts.
- Monthly budgets per category with progress.
- Forecast of the balance to the end of the month from recurring payments.
- Export of a filtered list to xlsx/CSV.
- A light/dark switch in the app (today it follows Windows).

## Ideas (2026-12-07)

- **Gaps in the booked ID sequence.** A booked `Banki azonosító` ends in a running number per account
  (`…004206`, `…004207`, …). A gap between imports means a transaction is missing (export period too
  short). The Import page could warn about it.
- **Piggy-bank tracking.** `Közlemény` names the piggy bank ("Befizetés Bicikli perselybe", "Kifizetés
  Rainy Day perselyből"). This is enough to keep a balance per piggy bank.
- **Undo an import.** Every transaction has its `ImportId`. Undo deletes the rows that import added.
  Pending rows it replaced cannot be restored, so offer it only for the latest import.
- The "already stored" count on the Import page also counts rows repeated within the file (see below).
  Say "skipped" if that turns out to confuse.

## Findings

- **The sample `transactions.xlsx` was edited (investigated 2026-12-07).** Every `Banki azonosító` and
  `Ellenoldali számlaszám` holds the account number. Importing it stores 1 row, and the reader reports
  19 repeated IDs. With the real IDs (the 20 values shared in chat, which match the rows in order),
  all 20 import, and a second import adds 0. Real exports are not affected.
- **Collapsed groups reopen when a filter changes (2026-12-07).** Each change builds a new view.
  Remember the collapsed group keys if this becomes annoying.

## Decisions

- **The data folder lives next to the exe (2026-12-07).** money.db is not critical data. Keeping it
  beside the app makes it easy to find and back up. The app must not be installed into Program Files.
- **Group headers use a custom toggle, not the Fluent `Expander` (2026-12-07).** Inside the
  DataGrid, the Fluent Expander drew the first row of each group under its header.
- **Window minimum size is 1100 × 640 (2026-12-07).** Below that, the grid's text columns collapse
  next to the details pane.
