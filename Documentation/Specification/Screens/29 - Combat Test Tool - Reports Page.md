# 29 - Combat Test Tool - Reports Page

The Reports page is the library of fights that have been exported to disk. It lists every
saved report file newest first, filters the list by typing, and offers two operations on the
selected file: reopen it so that it becomes the fight shown on the Results page, or delete it.
It is where a designer goes to compare a run against one made earlier, or to clear out old
runs.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Reports" in the navigation pane | This page, with the list refreshed from disk |
| Out | "Scenario" in the navigation pane | Scenario Page (26) |
| Out | "Run" in the navigation pane | Run Page (27) |
| Out | "Results" in the navigation pane | Results Page (28) |

Reopening a report does not navigate. The user has to select "Results" in the navigation pane
afterwards to see it.

## 2. Layout

The page is padded 16 pixels and has three horizontal bands with a 12 pixel gap between them.

At the top is a single wide search box showing the prompt text "Search reports..." until the
user types.

The middle band, which takes all the remaining height, is the list of report file names, one
per row, with the most recently written file at the top.

At the bottom is a horizontal pair of buttons, left aligned: "Reopen report" and "Delete
report".

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Search box | Text box | Empty, showing the prompt "Search reports..." | Filters the list as each character is typed |
| Report list | List | The file names in the tool's reports folder, newest first | Single selection |
| Reopen report | Button | Fixed label | Loads the selected file and makes it the report shown on the Results page |
| Delete report | Button | Fixed label | Deletes the selected file from disk and refreshes the list |

### Fields in each list row

Each row shows only the file name, for example "default_duel_42_20260809_071455.json".

| Part of the name | Meaning |
|---|---|
| The leading text | The scenario name, lower cased with every non alphanumeric character replaced by an underscore |
| The number after it | The seed the fight was run with |
| The date and time | When the report was written, in UTC, as year, month, day, then hours, minutes, seconds |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Filter the list | Type in the search box | The list is rebuilt after every character, keeping only file names that contain the typed text, ignoring case |
| Clear the filter | Delete the search text | The full list returns |
| Select a report | Click a row | The row is highlighted; nothing else happens |
| Reopen a report | Select a row, then click "Reopen report" | The file is loaded and becomes the report on the Results page; nothing on this page changes |
| Delete a report | Select a row, then click "Delete report" | The file is deleted immediately and the list refreshes, keeping the current filter |
| Use a reopened report | Click "Results" in the navigation pane | The Results page shows the reopened fight |

## 5. Dynamic content and states

The list is read from the tool's reports folder each time the page is opened and each time the
search text changes, and it is sorted by the time each file was last written, newest first. The
folder is created if it does not exist, so the page works on a fresh installation.

Only files ending in the report file extension are listed. The filter is applied to the file
name only, not to the scenario name or notes inside the file.

Reopening changes state that lives outside this page: it replaces whatever fight the Results
page would otherwise show. This is not reflected anywhere on the Reports page.

There is no loading indicator. Reading a large report happens while the button is pressed.

## 6. Validation, errors and empty states

There is nothing to validate. The search box accepts any text, including text that matches
nothing.

When the reports folder is empty, or the filter matches nothing, the list is simply blank. No
message is shown and both buttons remain enabled.

Pressing "Reopen report" or "Delete report" with no row selected does nothing and shows no
message. If the selected file cannot be read, the operation fails without any message on
screen.

## 7. Gaps and inconsistencies

- Selecting a row does nothing. There is no preview of the scenario, the winner, the number of
  rounds or the date, so the only information about a report is what is encoded in its file
  name.
- "Reopen report" gives no confirmation of any kind. Nothing on screen changes, so there is no
  way to tell whether it worked short of navigating to the Results page.
- "Reopen report" does not navigate to the Results page, which is the only reason to press it.
- "Delete report" deletes immediately with no confirmation prompt and no undo.
- Both buttons stay enabled when nothing is selected and when the list is empty.
- The list does not refresh while the page is open. A report exported from the Run page after
  this page was opened does not appear until the user navigates away and back.
- The list is a single column of file names, not a table. There is no column for the scenario
  name, the seed, the date, the winner or the file size, and it cannot be re-sorted.
- The search only matches the file name, so it cannot find a report by the notes written on the
  Scenario page.
- There is no way to open the reports folder, to reveal a file, to rename a report, or to import
  a report from somewhere else on disk.
- There is no empty state message telling a first time user that reports are created by pressing
  "Export report" on the Run page.
