# Implementation checkpoint: stories #125-131

- Source: Development 50d47ee2d93feabbe8762086f14ed31adb40a0bb; only this baseline used.
- Website and data commits: ab13e7ea4779a2b9963817ddf4c5ec64dc0843ad, 52c9064015c24065825d289bc12d227f5e40af1f.
- 41 categories, 1,637 records including cross-listed assets and source evidence; 5 empty categories; 57 unresolved reference occurrences. Source references with no catalogue target are explicit unresolved fields.
- Nine checks executed in connector JavaScript environment: source paths and resolved references, case-insensitive search, ID search, unmatched search, status filter, counts, missing reference rejection, duplicate rejection, wrong source SHA rejection. All passed on generated dataset. Browser/Node tests have not been executed. Node test now also checks pinned Git source paths.
- #125 partial: path-level mapping and selected semantic extraction, not a complete static-value audit.
- #126 foundation implemented; browser/Node tests pending. JSON Schema documents included; lightweight runtime checks are not full external JSON Schema validation.
- #127-129 partial: seed and selected JSON records extracted; armour/tools/containers/skills/effects/world data contain evidence records rather than comprehensive definitions; recipe fields retain raw source arguments and no unit conversion is assumed. C# values not executed; local authored data excluded. Some material outputs lack catalogue targets.
- #130 partial: tracked asset paths and blob IDs inventoried, cross-links where generated; usage/licence/binary dimensions and duplicate/unused reports incomplete.
- #131 browser implemented: dashboard, sections, search, sort, status, paging, detail and references. Unit-aware comparison and full accessibility/browser acceptance remain pending. No preview implementation (#132).
- Scope verified at 52c9064015c24065825d289bc12d227f5e40af1f: only RDFCatalog/, planning document, workstream manifest added. No game files changed.

Local test from repository root: node RDFCatalog/tests/catalogTest.mjs; python -m http.server 8080; open http://localhost:8080/RDFCatalog/. Do not launch the game.
