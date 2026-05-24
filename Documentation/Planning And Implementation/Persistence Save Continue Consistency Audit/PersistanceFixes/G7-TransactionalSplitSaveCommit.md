# G7 - Commit Split Session And World Saves Transactionally

## Goal

The split session and world save pair must publish as one valid generation, never as a mixed or partially committed pair.

## Problem Summary

- `GameSaveService` writes the session document and world document separately.
- `DesktopStorageClient` provides atomic replacement per file, not across both files together.
- A crash or disk failure between the two writes can leave a mixed-generation save.
- Continue prefers the split pair but has no manifest, generation id, checksum verification, or robust fallback behavior.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs`
- `../../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs`
- `../../../../RandomDungeonFighter.GraphicsEngine/Game1.cs`

## Required Data And Behavior Changes

- Introduce a save-bundle manifest that identifies one published save generation.
- Track a generation id and file integrity metadata such as checksums.
- Publish the manifest only after both split files have been written and validated.
- Reject incomplete or corrupt generations on load.

## Implementation Plan

1. Define a manifest document stored alongside the split files.
2. Write the session and world documents to temp files first.
3. Validate temp file existence and integrity before publishing the manifest.
4. Update load logic so Continue resolves the latest valid generation rather than blindly preferring whichever split files exist.
5. Keep legacy single-file fallback for older saves or recovery paths.

## Design Constraints

- Atomicity is at the save-generation level, not just the single-file level.
- Recovery logic must prefer a known-good generation over a partially written newest attempt.
- The design should be extensible if more files are added to a save bundle later.

## Acceptance Criteria

- A failure after one split file writes does not surface as a valid save generation.
- Continue loads the newest valid generation, or falls back safely when the latest generation is incomplete.
- Legacy single-file saves still load.

## Validation

- Add a DAL or integration test that simulates failure between session and world writes and verifies load rejects the incomplete generation.
- Add a fallback test that confirms legacy single-file Continue still works.