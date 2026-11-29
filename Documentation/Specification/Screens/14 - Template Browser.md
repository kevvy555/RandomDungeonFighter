# 14 - Template Browser

The Template Browser is the library of saved weapon templates: a recipe of which parts a design used, which material each was made from, and the quality the finished item reached. The player reaches it from the Crafting Workshop Hub with "Browse Templates", picks a template on the left, reads its details on the right, and loads it. In the shipping build no part of the game can save a template and there are no built in ones, so the screen is always empty in play.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Browse Templates" on the Crafting Workshop Hub | Template Browser, with an empty list and no template selected |
| Out | "Load Template" with a template selected | Crafting Workshop Hub. The template is not loaded into the Assembly Canvas (see Gaps) |
| Out | "Back" | Crafting Workshop Hub |

## 2. Layout

A full screen menu on the template browser background image. The title "Browse Item Templates" runs across the top in the largest heading font.

Below it, the screen splits into two equal halves, each drawn as a bordered column with an overlapping header bar across its top. The left half is headed "Templates" and holds a scrolling list of saved templates, each drawn as a bordered three line row. The right half is headed "Preview" and holds either a single centred hint line or the full preview block.

The preview block reads top to bottom: the name line, the created date line, the part count line, a "Quality" section header, two cyan quality lines, a "Parts" section header, a bullet list of the template's parts, and finally the "Load Template" button, at least 200 by 50 pixels, aligned left.

A back bar runs across the bottom of the screen with a "Back" button, at least 100 by 40 pixels, pushed to the right.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Browse Item Templates" | Title label | Fixed text | Static |
| "Templates" | Column header | Fixed text | Static, gold |
| Template list | Scrolling list | Saved templates | One row per template, in the order they were saved, with 5 pixels between rows. Rows are not highlighted when selected |
| Template row - name | Label | Template name | White |
| Template row - info line | Label | Template data | Light grey, reads "Parts: <count> \| Created: <date and time>" using the short date and short time format |
| Template row - quality line | Label | Template data | Cyan, reads "MQ: <n>% \| AQ: <n>%", both rounded to a whole percent |
| "Preview" | Column header | Fixed text | Static, gold |
| Preview hint | Label | Fixed text | Grey, reads "Select a template to preview". Shown until a template is picked, then hidden |
| Preview name line | Label | Selected template | Reads "Name: <name>". Starts as "Name: --" |
| Preview created line | Label | Selected template | Reads "Created: <date and time>". Starts as "Created: --" |
| Preview parts count | Label | Selected template | Reads "Parts: <count>". Starts as "Parts: --" |
| "Quality" | Section header | Fixed text | Static |
| Manufacturing quality line | Label | Selected template | Cyan, reads "Manufacturing Quality: <n>%" rounded to a whole percent. Starts as "Manufacturing Quality: --" |
| Assembly quality line | Label | Selected template | Cyan, reads "Assembly Quality: <n>%" rounded to a whole percent. Starts as "Assembly Quality: --" |
| "Parts" | Section header | Fixed text | Static |
| Preview parts list | Labels | Selected template | Light grey, one bulleted line per part showing the part identifier, with the material identifier in brackets after it when the part records one |
| "Load Template" | Button | Fixed text | Loads the selected template and returns to the Crafting Workshop Hub. Does nothing when no template is selected |
| "Back" | Button | Fixed text | Returns to the Crafting Workshop Hub |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Select a template | Click a template row | The hint disappears and the preview panel fills in with that template's name, date, part count, quality figures and part list |
| Scroll the list | Mouse wheel or drag the scroll bar over the list | Scrolls through the saved templates |
| Load | Click "Load Template" | Returns to the Crafting Workshop Hub. The selected template is not opened anywhere |
| Leave | Click "Back" | Returns to the Crafting Workshop Hub |

## 5. Dynamic content and states

Everything except the title, the two column headers and the two section headers comes from the saved template store. Both the list and the preview read that store fresh each time they are drawn or clicked, so the screen always reflects the current set of templates.

A template records only a name, a creation date, an overall Manufacturing Quality and Assembly Quality expressed as fractions and shown as percentages, and a list of parts. Each part records its part identifier, its position, rotation and scale, an optional material identifier, and its connections. The preview only shows the part identifier and the material identifier; position, rotation, scale and connection data are stored but never displayed.

The store is held in memory for the session only. Nothing is written to disk, so even if a template could be created it would be gone the next time the game was started.

There is no loading state and no refresh control. The list is built once when the screen opens and is not rebuilt afterwards, so it cannot change while the player is looking at it.

## 6. Validation, errors and empty states

The empty state is the state the player will actually see: the left column shows a single centred grey line reading "No templates saved yet.", and the right column shows the grey hint "Select a template to preview". "Load Template" is not visible in this state because the whole preview block is hidden until a template is picked.

There is no other validation. Clicking "Load Template" with nothing selected is silently ignored. A template with no parts would show "Parts: 0" and an empty bullet list under the "Parts" header, with no message.

## 7. Gaps and inconsistencies

- No template can ever exist. The only screen that could create one is the Assembly Canvas, whose "Save" button is permanently disabled, and there are no built in or starter templates. The screen therefore always shows "No templates saved yet.", and every element other than the empty state is unreachable.
- "Load Template" does not load anything. It records the choice and returns to the Crafting Workshop Hub; it does not open the Assembly Canvas, does not place the template's parts, and does not tell the player anything happened.
- There is no delete control, and no rename, duplicate or overwrite control. Saving a template with an existing name would silently replace the old one, which is the only way a template can ever be removed.
- Templates are held in memory for the session only and are never written to disk, so they would not survive quitting the game.
- Selecting a row gives no visual feedback in the list. The only way to tell which template is selected is to read the preview panel.
- The preview lists parts and materials by their internal identifiers rather than their display names, so a designer or player sees entries such as the raw part and material codes rather than "Long Blade (Iron)".
- The preview bullet list uses a non ASCII bullet character, which the project's text rules forbid for on screen text.
- The quality figures are stored as fractions and multiplied by 100 for display, while parts elsewhere in the game carry Material Quality and Assembly Quality as 0-100 values directly. A template saved from a real item would show quality figures a hundred times too large unless it is converted on the way in.
- The list is not rebuilt after the screen opens, so a template created or removed elsewhere would not appear until the screen is left and reopened.
