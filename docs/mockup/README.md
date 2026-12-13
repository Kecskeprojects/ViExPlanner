# Design mockup

The mockup made before any code was written (2026-12-07). It shows the whole idea of the app: what
Phase 1 builds, and what later phases add. **All figures, names and account numbers in it are made
up.**

It was drawn in a Claude design canvas. This folder is a copy, so the idea stays with the code. The
app was called "Money v3" at the time; this copy says ViExPlanner.

## Opening it

Double-click any `*.dc.html` file. The pages link to each other through the sidebar, and the
buttons work (group by, selecting a row, sort, month). Or look at the screenshots below.

`support.js` is a small loader written for this folder. The design canvas renders these pages with
its own runtime; the loader covers the few template features the pages use (`sc-for`, `sc-if`,
`{{value}}`, click handlers, `setState`). `canvas.json` is the canvas's layout of the five boards.

## Pages and where they stand

| Page | In the mockup | Status |
|---|---|---|
| [Overview](Main.dc.html) | Income, spending, net and savings-pot cards; balance chart; spending by category; income and spending per month; this month against the plan | Phase 2. The balance chart needs a known balance per account. |
| [Transactions](Transactions.dc.html) | Grouped list, filters, details pane with the bank's column names, own category with "make a rule" | **Built in Phase 1**, without own categories and rules (Phase 2) |
| [Counterparties](Counterparties.dc.html) | Bank names merged into one counterparty, totals, monthly pattern, recurring payments | Phase 2 (merging), Phase 3 (recurring payments) |
| [Plan vs actual](Plan.dc.html) | The Money v2 plan's items matched to transactions, what is due, what is not in the plan | Phase 3 |
| [Import](Import.dc.html) | Drop zone, per-file result and notes, imported periods per month with gaps, known balances, history, undo | **Built in Phase 1**: drop zone, results, accounts, history. Account names came in Phase 2. The period map, balances and undo come later. |

See `docs/improvement-notes.md` for the phases.

The built app differs in its looks: it uses WPF's Fluent theme and follows the Windows light/dark
setting, while the mockup is light only.

![Overview](screenshots/Main.png)
![Transactions](screenshots/Transactions.png)
![Counterparties](screenshots/Counterparties.png)
![Plan vs actual](screenshots/Plan.png)
![Import](screenshots/Import.png)

## Updating the screenshots

After changing a page, render it again with Chrome (from this folder; use height 1120 for `Plan`):

```powershell
& "C:\Program Files\Google\Chrome\Application\chrome.exe" --headless=new --hide-scrollbars --window-size=1440,960 --screenshot="$PWD\screenshots\Main.png" "file:///$($PWD -replace '\\','/')/Main.dc.html"
```
