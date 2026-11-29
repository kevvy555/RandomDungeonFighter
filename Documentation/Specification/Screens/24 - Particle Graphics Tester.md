# 24 - Particle Graphics Tester

The Particle Graphics Tester is a live tuning screen for a single particle emitter. It opens
from the main menu with the blood drip recipe already running, and lets a designer change
every emitter value with a slider or a preset button and see the result immediately in the
preview area to the right. Settings can be copied out as JSON and pasted back in, so a tuned
effect can be carried into the game data or shared. It is a developer tool and has no effect
on a save game.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Graphics tester" on the main menu | This screen |
| Out | "Back to main menu" at the top of the control column | Main Menu (01) |

There is no Escape shortcut. The return button is the only exit, and it is the third item in
the control column so it is always visible without scrolling.

## 2. Layout

The screen has a white background and is split into two parts.

The left hand side is the control column. It takes 40 percent of the window width, never less
than 320 pixels, and scrolls vertically. Everything is left aligned in a single column, in
this order: the heading "Particle emitter tester"; an orange warning line reading "Changing
Emitter type or blend may look chaotic until Reset."; the "Back to main menu" button; the
"Reset particles" button; the four drop downs (recipe, emitter type, blend, sprite); then a
long run of labelled sliders, check boxes and colour preset buttons; then the collision block;
then the JSON block at the very bottom.

The right hand side is the preview area, containing only the placeholder text "( Preview area
to the right )" until particles are drawn over it. The emitter sits in the middle of that
area, roughly at 48 percent of the window height. An invisible floor strip runs across the
bottom of the screen, 92 percent of the window wide and 48 pixels deep, sitting 40 pixels
above the bottom edge; particles bounce off it when collision is enabled.

In the top right corner of the window a readout shows the frame rate, the number of live
particles and the current particle cap.

## 3. Elements

Sliders have no numeric readout; the handle position is the only feedback. Values below are
the values in force when the screen opens, which come from the "Blood drip" recipe.

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Particle emitter tester | Text | Fixed heading | Static |
| Warning line | Text | Fixed text "Changing Emitter type or blend may look chaotic until Reset." | Static, orange |
| Back to main menu | Button | Fixed label | Returns to the Main Menu |
| Reset particles | Button | Fixed label | Clears all live particles and restarts the emitter with the current settings |
| Performance readout | Text | "FPS n    Live particles n    Max n" | Updates every frame; reads "FPS --" for the first frame |
| Preview placeholder | Text | Fixed text "( Preview area to the right )" | Static, sits behind the particles |

### Drop downs

| Control | Options | Default |
|---|---|---|
| Recipe preset | Blood drip, Hit burst, Radial ring | Blood drip |
| Emitter type | Gravity, Radial | Gravity |
| Blend preset | Alpha, Additive, Multiply, Opaque | Alpha |
| Particle sprite | Pixel, Soft circle, Blood | Pixel |

### Check boxes

| Control | Default | Effect |
|---|---|---|
| Infinite emitter duration | On | While on, the emitter never stops and "Duration sec" is ignored |
| Simulate in world space | On | Particles keep their own position instead of following the emitter |
| Same finish preset as start | Off | While on, picking a start colour also sets the finish colour |
| Collision enabled | Off | Turns on collision against the demo floor strip |

### Sliders, in screen order

| Slider | Minimum | Maximum | Step | Value on open |
|---|---|---|---|---|
| Emitter visual scale | 0.05 | 4 | 0.02 | 1 |
| Emitter offset X | -400 | 400 | 1 | 0 |
| Emitter offset Y | -400 | 400 | 1 | 0 |
| Emission rate | 0 | 400 | 1 | 9.6 |
| Duration sec | 0.02 | 10 | 0.02 | 1 |
| Max particles | 10 | 500 | 1 | 40 |
| Spawn spread X | 0 | 120 | 0.5 | 6 |
| Spawn spread Y | 0 | 120 | 0.5 | 6 |
| Speed | 0 | 400 | 1 | 18 |
| Speed variance | 0 | 200 | 1 | 4.5 |
| Particle lifespan | 0.05 | 5 | 0.01 | 0.6 |
| Lifespan variance | 0 | 2 | 0.01 | 0.15 |
| Angle deg | -180 | 180 | 1 | 90 |
| Angle variance deg | 0 | 180 | 1 | 30 |
| Gravity X | -500 | 500 | 1 | 0 |
| Gravity Y | -500 | 500 | 1 | 10 |
| Radial accel | -800 | 800 | 2 | 0 |
| Radial accel var | 0 | 400 | 1 | 0 |
| Tangential accel | -800 | 800 | 2 | 0 |
| Tangential accel var | 0 | 400 | 1 | 0 |
| Start colour var R | 0 | 80 | 1 | 15 |
| Start colour var G | 0 | 80 | 1 | 8 |
| Start colour var B | 0 | 80 | 1 | 8 |
| Start colour var A | 0 | 120 | 1 | 40 |
| Finish colour var R | 0 | 80 | 1 | 8 |
| Finish colour var G | 0 | 80 | 1 | 4 |
| Finish colour var B | 0 | 80 | 1 | 4 |
| Finish colour var A | 0 | 120 | 1 | 15 |
| Base start particle size | 0.2 | 40 | 0.1 | 1.8 |
| Base start size variance | 0 | 20 | 0.05 | 0.6 |
| Base finish particle size | 0.2 | 40 | 0.1 | 3 |
| Base finish size variance | 0 | 20 | 0.05 | 0.8 |
| Rotation start deg | -720 | 720 | 1 | 0 |
| Rotation start var deg | 0 | 360 | 1 | 0 |
| Rotation end deg | -720 | 720 | 1 | 0 |
| Rotation end var deg | 0 | 360 | 1 | 0 |
| Collision radius scale | 0.1 | 3 | 0.02 | 0.8 |
| Elasticity | 0 | 1 | 0.02 | 0.55 |
| Friction | 0 | 1 | 0.02 | 0.45 |
| Lifetime loss on hit | 0 | 1 | 0.02 | 0 |
| Min kill speed sq | 0 | 2500 | 1 | 25 |
| Collision gravity X | -800 | 800 | 2 | 0 |
| Collision gravity Y | -800 | 800 | 2 | 180 |
| Collision layer mask | -1 | 255 | 1 | -1, meaning all layers |

### Radial only sliders

These six sliders are hidden while the emitter type is Gravity and appear as a block after
the rotation sliders when the emitter type is set to Radial.

| Slider | Minimum | Maximum | Step | Value on open |
|---|---|---|---|---|
| Radial max radius | 0 | 400 | 1 | 100 |
| Radial max radius var | 0 | 120 | 1 | 0 |
| Radial min radius | 0 | 400 | 1 | 10 |
| Radial min radius var | 0 | 120 | 1 | 0 |
| Rotate per second deg | -1440 | 1440 | 1 | 360 |
| Rotate per second var deg | 0 | 720 | 1 | 0 |

### Colour presets

Two identical groups appear, headed "Start colour preset" and "Finish colour preset". Each is
ten buttons laid out three per row, in this order: Red, Green, Blue, Yellow, Magenta, Cyan,
Orange, Purple, Black, Gray. Pressing a preset replaces the red, green and blue of that colour
and leaves the current transparency alone. Both groups start on Red.

### Collision block

The block is introduced by the line "Collision (demo floor strip active)", followed by the
"Collision enabled" check box and the eight collision sliders listed above.

### JSON block

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| JSON | Text | Fixed heading | Static |
| JSON text field | Text field | Empty on open, 120 pixels tall | Holds the exported text, or text pasted in for import |
| Export JSON | Button | Fixed label | Writes the current settings into the text field and copies them to the clipboard |
| Import JSON | Button | Fixed label | Reads the text field, or the clipboard if the field is empty, applies the settings and restarts the emitter |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Change any slider | Drag the handle | The value is applied immediately and the emitter continues with the new setting |
| Change Blend preset or Particle sprite | Pick from the drop down | The emitter is rebuilt from scratch, so live particles disappear |
| Change Emitter type | Pick Gravity or Radial | The emitter is updated in place and the six radial sliders are shown or hidden |
| Change Recipe preset | Pick a recipe | Every value is replaced by the recipe and the emitter is rebuilt |
| Press a colour preset | Click one of the ten buttons | The start or finish colour changes immediately, keeping its current transparency |
| Toggle "Same finish preset as start" | Click the check box | The finish colour is forced to match the start colour while the box is ticked |
| Toggle "Infinite emitter duration" | Click the check box | Switches between a continuous emitter and one that stops after "Duration sec" |
| Toggle "Collision enabled" | Click the check box | Particles start or stop bouncing off the demo floor strip |
| Reset the effect | Click "Reset particles" | Clears every live particle and starts the emitter again with the current settings |
| Copy the effect out | Click "Export JSON" | The settings appear in the text field and are placed on the clipboard |
| Bring an effect in | Paste into the field, or copy elsewhere, then click "Import JSON" | The settings are applied and the emitter restarts |
| Scroll the controls | Mouse wheel over the left column | Moves through the control list |
| Leave | Click "Back to main menu" | Returns to the Main Menu |

## 5. Dynamic content and states

The preview is live at all times. The emitter is running from the moment the screen opens,
and every change is applied on the spot, so there is no apply or preview step. Changes fall
into two kinds. Most changes are applied to the running emitter and keep the existing
particles alive. Changing the blend preset, the particle sprite or the recipe rebuilds the
emitter, which clears the existing particles and produces a visible pop; this is what the
orange warning line at the top refers to.

The performance readout in the top right is recalculated every frame. The frame rate is
smoothed rather than instantaneous, so it settles over about a second after a heavy change.
The live particle count rises to, and is capped by, the "Max particles" value shown next to
it.

The six radial sliders are the only controls that appear and disappear. They are shown only
while the emitter type is Radial.

Nothing on this screen is loaded from game data. The three recipes, the four blend modes, the
three sprites and the ten colour presets are all authored into the screen. The only external
content is the blood particle image, which the "Blood" sprite option uses.

## 6. Validation, errors and empty states

Sliders cannot be pushed outside their range, so no value entered by hand can be invalid. Two
values are additionally clamped behind the scenes: the particle cap is held between 10 and
5000, and the visual scale is held between 0.05 and 8, so an imported file with an extreme
value is brought back into range rather than rejected.

Import is the only operation that can fail. If the text field is empty and the clipboard is
also empty, nothing happens at all. If the text is present but cannot be read as settings, the
import is abandoned and the current effect is left untouched. In both cases there is no on
screen message; the only sign of failure is that nothing changed.

If the blood particle image fails to load, the "Blood" sprite option falls back to the plain
pixel particle without saying so. If the shared menu artwork fails to load, the control column
is not built at all and the screen shows only the white background and the preview text.

## 7. Gaps and inconsistencies

- No slider shows its value. There is no number next to the handle and no text entry, so a
  designer cannot read off or type an exact figure, and cannot tell what a recipe or an
  imported file actually set.
- Loading a recipe or importing JSON does not move the sliders. Only the emitter type, blend
  and sprite drop downs are refreshed, so after loading a recipe every slider handle still
  shows the previous effect's position while the emitter runs the new values. Touching any
  slider then snaps that value back to where the handle happens to be.
- "Duration sec" is always active and always draggable even though it does nothing while
  "Infinite emitter duration" is ticked, which it is by default.
- The screen never reports success or failure for Export JSON or Import JSON. A malformed
  paste is silently ignored.
- Export always writes to the clipboard as well as the field, with no option to only fill the
  field. There is no save to file and no load from file, so a tuned effect has to be pasted
  somewhere by hand to be kept.
- "Min kill speed sq" and "Collision layer mask" are raw engine values exposed directly to the
  user. The layer mask in particular is a number where -1 means all layers, which is not
  discoverable from the screen.
- The collision floor is invisible. Particles bounce off a strip near the bottom of the screen
  with nothing drawn to show where it is.
- There is no way to fire a one shot burst on demand. Testing a short lived effect such as
  "Hit burst" requires pressing "Reset particles" repeatedly.
- The preview area cannot be panned or zoomed, and the emitter position can only be moved with
  the two offset sliders, which are limited to 400 pixels in each direction.
- There is no control for the start and finish transparency, only for their variance, so an
  imported effect's alpha cannot be edited on this screen.
