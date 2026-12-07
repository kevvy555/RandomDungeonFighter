# Cut 4 exploration and geological visualisation
Parent #269; approved by Kev. Base bfcace62989155ce541c880847e90e0ef0285078; same branch. All stories created before implementation. No build, tests, CI, merge or closure.

- #348 Manual local planetary flight with speed control, hover, streaming guard, safe landing and unchanged guided space route.
- #349 Geology inspection viewport: bounded sampled cutaway, vertical/horizontal section selection, X-ray, colours, legend, orbit and zoom; independent from physical terrain.
- #350 Source ground asset lookup and deterministic textured fallbacks; visible distinct geological materials on sparse excavations with a colour mode, normal terrain unchanged where possible. Diagnostic distinction between original assets and fallback.
- #351 Separate 1–100 m dig reach into material from ray hit; brush radius remains width. Canonical aligned capsule, expanded bounded residency, explicit failure rather than partial edit; report original target and estimated newly removed material, not reserves.

Author regressions only, retain canonical ledger and frame, record measured limitations and manual acceptance. No ore formations or production integration.