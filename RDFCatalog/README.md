# RDF Catalog

Standalone read-only website for feature #124. Source: Development at 50d47ee2d93feabbe8762086f14ed31adb40a0bb. No game dependency, no database, no browser editing. AI maintains JSON via Git. Data is not a game publishing package.

## Run locally
From the repository root after checking out RDFCatalog:

    python -m http.server 8080

Open http://localhost:8080/RDFCatalog/ . Stop the server with Ctrl+C. No build or game launch required. The page must be served over HTTP.

## Tests
With Node.js installed:

    node RDFCatalog/tests/catalogTest.mjs

Inspect dashboard, all category links, search, status filters, sorting, pagination, detail links and back-links. Model/audio/texture preview work is #132 and not in this batch. No public asset redistribution; source links point at the pinned repository revision. Empty and evidence-only categories are explicitly incomplete. Local authored data is excluded. Source argument snippets retain historical units; nested recipe arguments are not fully normalized. Unresolved source references are shown rather than invented. Git blob IDs represent tracked file identity, not verified usage or licensing.

## Preview support (0.2.0)
Inline image thumbnails, material atlas crops, linked/related artwork, audio and on-demand interactive FBX/glTF viewer. All media requests use existing public Development commit raw URLs; no game asset is copied into the Pages artifact. Three.js 0.169.0 (MIT; https://github.com/mrdoob/three.js/blob/r169/LICENSE) is loaded from pinned jsDelivr URLs only for model viewer. Network/WebGL required. Reference FBX files may be animation-only or lack textures; viewer reports unavailable geometry rather than synthesizing assets. Related artwork by filename/folder is not a verified runtime association. Asset licensing remains unverified; no claim of redistribution rights. Local tests: node RDFCatalog/tests/preview-dataTest.mjs. No game code changes.
