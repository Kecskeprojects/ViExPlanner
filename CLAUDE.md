# ViExPlanner

View · Expense · Planner: a WPF desktop app that imports the bank's xlsx transaction exports into a
local SQLite file and shows them grouped and filtered. Planning (today the separate `Money v2.xlsx`
workbook, later "Spending Plan") comes in a later phase. Open work and ideas are in
`docs/improvement-notes.md`. The design mockup of the whole app (made-up data, all five pages, with
screenshots) is in `docs/mockup/`. Its README says which parts are built.

## Solution

| Project | What it holds |
|---|---|
| `ViExPlanner.Core` (net10.0) | Everything that does not need WPF: reading exports, merging imports, money.db, grouping, filtering, formatting. |
| `ViExPlanner.App` (net10.0-windows, WPF, assembly `ViExPlanner.exe`) | Window, pages, view models. CommunityToolkit.Mvvm. |
| `ViExPlanner.Tests` (xUnit) | Tests for Core. They build xlsx files in memory (`SampleExport`), so no real export is needed. |

Folders in each project:
- `Tools/`: static helper classes (`BankExportReader`, `ImportMerger`, `MoneyDatabase`, `AccountSummaries`, `PeriodGrouping`, `TransactionFiltering`, `MoneyText`, `AccountNumbers`, `AppPaths`).
- `Communication/`: data-carrying types (records), even when only tools use them.
- App only: `ViewModels/`, `Views/`.

Commands (from the solution folder):
```
dotnet build ViExPlanner.slnx
dotnet test ViExPlanner.Tests
dotnet run --project ViExPlanner.App
```
Builds must have no warnings. Suppress one only with a written justification.

Packages: ClosedXML (xlsx), Microsoft.Data.Sqlite, CommunityToolkit.Mvvm, xUnit.

## Data folder

`AppPaths`: a `Data` folder next to the exe holds `money.db` (and later the spending plan workbook).
It is created on start. The app must therefore live somewhere writable (not Program Files). Back it
up by copying the folder.

`MoneyDatabase` (static; each call opens and closes its own connection, `Pooling=false`, so the file
is never left locked):
- `Imports`: one row per imported file (period, accounts, counts).
- `Transactions`: `UNIQUE (AccountNumber, BankId)`, index on `Time`. `ImportId` references `Imports`.
- `Accounts`: account number and short name (empty until set). `Import` adds every account in the
  export's header or rows that is not there yet, and returns them as `ImportResult.NewAccounts`.
  `LoadAccounts` gives an `AccountDirectory`: `Label(number)` is the name, or the formatted number.
- Values are stored as text: amounts as invariant decimals, times `yyyy-MM-dd HH:mm:ss`, dates `yyyy-MM-dd`.
- The schema version is `PRAGMA user_version` (now 2). A schema change bumps it, and `EnsureCreated`
  migrates step by step in one database transaction (version 2 added `Accounts`, filled from the stored
  rows and imports). Migrations are tested from a hand-made older file (`AccountTests`).
- `Import` plans and writes in one database transaction.

## The bank export

The bank's account-history download ("Számlatörténet"), one sheet:
- Label/value rows above the header: `Számlaszám` (the accounts, comma separated), `Lekérdezés időpontja`
  (download time), `Lekérdezés kezdete` / `vége` (the period).
- The header row (row 15 in practice) is found by its column names in the first 100 rows of any sheet.
  Columns may be reordered or added. Required: `Számlaszám`, `Banki azonosító`, `Tranzakció időpontja`, `Összeg`.
  Also read: `Ellenoldali számlaszám`, `Ellenoldali név`, `Forgalom típusa`, `Közlemény`,
  `Tranzakció kategória`, `Könyvelés dátuma`, `Devizanem` (missing → HUF, with a warning).
- Cells are text in the "General" format. The amount is a number.
- **Account numbers and IDs are read as text, never as numbers.** Excel keeps 15 significant digits, so
  a 24-digit account stored as a number has lost digits; the reader keeps it but warns.
  Account numbers vary in length; `AccountNumbers.Normalize` strips spaces and dashes.
- One file can span several years and several accounts. Today there are three (main HUF, virtual card,
  EUR savings), but more will come: **never assume a fixed set of accounts.** Lists, filters, totals
  and charts come from the account numbers in money.db, so a new account appears with the first
  export that has it.
- `Ellenoldali számlaszám` is filled only for transfers to the piggy-bank account (`PERSELYSZÁMLA …`).
- The bank filters booked rows by **booking date**, so rows from before `kezdete` can appear.

`Banki azonosító`:
- Booked: `yyyyMMddHHmm` + a running sequence per account (e.g. `202612010915004207`). Stable, unique per account.
- Pending (empty `Könyvelés dátuma` and `Forgalom típusa`): 28 digits, `yyyyMMddHHmmss` + `yyMMddHHmmss` + 2 digits.
  **The ID changes when the bank books the payment.**
- A repeated ID on one account within a file means the file was edited. The reader warns, and only
  the first row is stored.

## Import rules (`ImportMerger.Plan`)

1. Booked rows are keyed by (account, Banki azonosító). Rows already stored count as duplicates.
2. A stored pending row is replaced by the booked row for the same payment: same account, currency,
   minute and sign, plus the same amount **or** the same counterparty name (foreign-currency card
   payments change amount when booked). An incoming pending row whose booked version is already
   stored is a duplicate.
3. A stored pending row that the new export no longer lists is dropped as cancelled, but only if
   the export runs up to its own download day (`BankExport.CoversQueryDay`), covers that account,
   and its period starts on or before the pending row's time. An older export never brings back or
   removes pending rows.

Importing the same file twice adds nothing. This is tested in `ImportMergerTests` and `MoneyDatabaseTests`.

## App

- `App.OnStartup`: `MoneyDatabase.EnsureCreated`, then `MainWindow` with `MainViewModel`. Without a
  `StartupUri`, a database error is shown in a message box.
- Theme: WPF's built-in Fluent theme, merged as a resource dictionary in `App.xaml` (follows Windows
  light/dark). Use the theme's brush keys (`TextFillColorSecondaryBrush`, `CardBackgroundFillColorDefaultBrush`,
  `SystemFillColorSuccessBrush`, …) instead of fixed colors. Don't use `Application.ThemeMode`:
  it is experimental and raises a warning.
- Shared styles in `App.xaml`: `Card`, `PageTitle`, `SectionTitle`, `SecondaryText`, `FieldLabel`,
  `SelectableText` (read-only copyable text), `PendingPill`. Icons come from the `IconFont` resource
  (Segoe Fluent Icons, falling back to Segoe MDL2 Assets on Windows 10).
- `MainViewModel` owns the pages and `Reload()` (reads money.db, then refreshes every page).
  Files dropped anywhere on the window go to `ImportDroppedAsync` through the window's Preview drag
  events. Text boxes would otherwise swallow the drop.
- Transactions page: filters (search, account, year, direction, status) go through `TransactionFiltering`,
  and grouping through `PeriodGrouping`. Each change builds a new `ListCollectionView` of `TransactionRow`.
  Group headers are a custom toggle template: the Fluent `Expander` drew its content over the first row.
  When grouped, a column header click sorts inside each group (`TransactionsView.OnSorting`, via `GroupIndex`).
  Search ignores case and accents and matches every word.
- Import page: `ImportFilesAsync` reads and imports each file on a background task. A failure is shown
  on that file's card and does not stop the others. Then the app reloads once. A file's card names
  the accounts it brought. Each account has a name box (`AccountRowViewModel`): it saves on leaving
  the box or Enter (Esc undoes), then only the Transactions page is relabelled, so focus stays put.
- Account names show in the account filter, the grid's Account column and the details pane. The filter
  lists only accounts with transactions.
- Interface language is English. Bank column names stay Hungarian where shown, so they can be matched to the export.
- Amounts: `MoneyText` (hu-HU digits, `−` minus sign, `Ft` for HUF, two decimals otherwise).
  Totals are kept per currency, never summed across currencies.

## Privacy

Real exports and `money.db` contain personal financial data. Never add them to the repository or
test data; tests use `SampleExport` with made-up values. `.gitignore` covers `bin/` and `obj/`, so the
data folder next to a built exe is not committed.
