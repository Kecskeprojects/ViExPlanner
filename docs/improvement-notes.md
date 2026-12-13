# Improvement notes

Open work, findings and decisions. Remove an item once it is done (the commit message says what was
done). Decisions to leave something as it is stay here, with their reasons.

## Phase 2: overview and balance (planned 2026-12-07)

- **Balance chart.** The export has no balance column. Ask for one known balance per account (an
  anchor: amount on a date, read from the bank app) and compute the balance from the transactions
  around it. One line per account, in the account's currency. An account without an anchor has no line.
- **Overview page.** Month-by-month money in, money out and net; the top categories and
  counterparties of the selected month; pending total.
- **Own categories.** Rules that map a counterparty or note (contains / regex) to a category of my own.
  The bank category stays as it is. Plus counterparty merging ("PAYPAL *SPOTIFY*P7K2M9" →
  "Spotify"). The card terminal IDs in `Közlemény` (`2026.12.05 4400112233 …`) need cleaning first.
- **Internal transfers.** Piggy-bank deposits and withdrawals (`PERSELYSZÁMLA …`, the only rows with an
  `Ellenoldali számlaszám`) and moves between my own accounts (today: virtual card top-ups and EUR
  savings) are not spending. Mark them so the totals can leave them out. Today they count as money in
  and out. Find moves between own accounts by pairing, not by naming accounts: money out of one
  account in money.db and into another at about the same time. The amounts match, or the currencies
  differ. This way any new account is covered.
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

## Tooling (investigated 2026-12-08)

- **The tests are on xUnit v2.** NuGet marks `xunit` 2.9.3 deprecated ("Legacy", successor
  `xunit.v3`). The test project still has the template's VSTest setup: `coverlet.collector` 6.0.4
  (current: 10.x), `Microsoft.NET.Test.Sdk` 17.14.1 (18.12) and `xunit.runner.visualstudio` 3.1.4
  (4.x). The Discord bot and KecskeProjectsSite have the current setup to copy:
  - `xunit.v3` instead of `xunit`, with `<OutputType>Exe</OutputType>` (v3 test projects are
    executables).
  - A root `global.json` with `"test": { "runner": "Microsoft.Testing.Platform" }`. The test command
    in CLAUDE.md then becomes `dotnet test --project ViExPlanner.Tests`.
  - `Microsoft.Testing.Extensions.CodeCoverage` for coverage instead of `coverlet.collector`, which
    only works under VSTest.
  - Keep `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio` (updated) for Visual Studio's Test
    Explorer, as the other two projects do.
  - The 36 test methods are plain `[Fact]` / `[Theory]` tests with no fixtures or output helpers,
    so the move should need few code changes.
- **`[ObservableProperty]` on fields.** The view models use the toolkit's older field form (18
  fields: `ImportViewModel` 2, `MainViewModel` 1, `TransactionsViewModel` 15). CommunityToolkit.Mvvm
  8.4 also takes it on partial properties with C# 14, the default for `net10.0`:
  `[ObservableProperty] public partial bool IsBusy { get; set; }`. Its MVVMTK0042 suggestion has a
  code fix that converts them, and the other attributes (`[NotifyCanExecuteChangedFor]`) move along.
- **Nothing enforces "no warnings".** CLAUDE.md asks for builds with no warnings, but the repository
  has no `Directory.Build.props`, `.editorconfig` or `.gitattributes`, so a warning doesn't fail the
  build and the analyzers run at the SDK's default level. The Discord bot and KecskeProjectsSite have
  all three to copy:
  - `Directory.Build.props`: `AnalysisLevel` `latest-recommended`, `EnforceCodeStyleInBuild`,
    `GenerateDocumentationFile` (so the build reports IDE0005) with CS1591 off, and
    `TreatWarningsAsErrors` except the NuGet audit warnings NU1901–NU1904.
  - A root `.editorconfig` with the line endings, the BOM rule and the code style.
  - `.gitattributes` with `* text=auto eol=crlf` (today 47 of the 52 tracked files are LF in the
    working copy and 5 are CRLF).
  - Expect the stricter analyzers to report warnings at first, to fix rather than silence.

## .NET 11 (investigated 2026-12-08)

The app stays on .NET 10, an LTS release supported until November 2028, so there is no need to move.
The Discord bot and KecskeProjectsSite are on .NET 11. Before a move, read this:

- **Fix the amount conversion first.** .NET 11 converts `double` to `decimal` exactly: `(decimal)1234.56`
  gives `1234.5599999999999454303178936` on .NET 11 and `1234.56` on .NET 10 (run 2026-12-08).
  `BankExportReader.TryReadAmount` casts the double ClosedXML returns (`(decimal)value.GetNumber()`),
  so amounts read from numeric cells would be stored in money.db with those long tails. Round after
  converting, `Math.Round((decimal)value.GetNumber(), 2)`, and add a test with such an amount.
- **WPF** in .NET 11 only fixes bugs, among them Fluent theme backdrop and background fixes on
  Windows 10, which the dev PC runs ([WPF .NET 11](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net110)).
- **Runtime async** is opt-in, as in the other two projects: `<Features>runtime-async=on</Features>` in
  the project files (or a `Directory.Build.props`) runs `async` methods without compiler-built state
  machines, which shortens exception stack traces and allocates less.
- **Nothing else applies.** C# 15's collection-expression arguments fit only
  `BankExportReader.cs:71` (`new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)`), which
  starts empty and reads as well as it is. Unions, the new LINQ joins and `EqualityComparer<T>.Create`
  have nothing to replace.
- **EF Core moves with it.** The database layer is on EF Core 10 (10.0.16), because EF Core 11 targets
  only net11.0. Move `Microsoft.EntityFrameworkCore.Sqlite`, `.Design` and the local `dotnet-ef` tool
  (`dotnet-tools.json`) to 11 in the same step.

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
  all 20 import, and a second import adds 0. A fresh, unedited export imported fine (2026-12-13).
- **Collapsed groups reopen when a filter changes (2026-12-07).** Each change builds a new view.
  Remember the collapsed group keys if this becomes annoying.

## Decisions

- **money.db goes through EF Core (2026-12-13).** The hand-written SQL (`MoneyDatabase`) was replaced by
  `ViExPlanner.DatabaseORM`, laid out like KecskeProjectsSite: generic repository, services, Mapster,
  migrations. Older money.db files are not detected or converted: this is early development, so a
  money.db from before EF Core is simply deleted (the start then fails with "table already exists").
  From here on, schema changes go through migrations.
- **Accounts are open-ended (2026-12-13).** More accounts will be opened, so nothing may list the
  three of today in code. Checked on that day: the Phase 1 code builds every account list from the
  data and has no fixed set. The Phase 2 items above are written the same way. Account names
  (same day) follow it: the `Accounts` table fills itself from imports.
- **Account names are free text (2026-12-13).** Two accounts may get the same name; the filter adds
  the currency, and the details pane shows the number under the name. Search does not look at
  account names: the account filter does that job.

- **The data folder lives next to the exe (2026-12-07).** money.db is not critical data. Keeping it
  beside the app makes it easy to find and back up. The app must not be installed into Program Files.
- **Group headers use a custom toggle, not the Fluent `Expander` (2026-12-07).** Inside the
  DataGrid, the Fluent Expander drew the first row of each group under its header.
- **Window minimum size is 1100 × 640 (2026-12-07).** Below that, the grid's text columns collapse
  next to the details pane.
