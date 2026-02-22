# Copilot Instructions

## Project Guidelines
- Menu navigation can remain in the Desktop project (no need to move MainMenu logic to Core).
- Do not modify the old RandomDungeonFighter.Desktop project - focus changes on RandomDungeonFighter.GraphicsEngine instead.
- Ensure complete separation of concerns, allowing only graphics rendering to stay in the Desktop project. This will facilitate swapping the graphics engine with minimal rework.