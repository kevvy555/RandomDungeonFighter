# High-Level Game Flow DFD

```mermaid
flowchart TD
    Player -- Input --> GraphicsEngine
    GraphicsEngine -- Input Events --> CoreGameEngine
    CoreGameEngine -- State Changes --> GraphicsEngine
    CoreGameEngine -- Data Requests/Updates --> DAL
    DAL -- Data/Config --> CoreGameEngine
    GraphicsEngine -- Render/Audio/UI --> Player
```

---

**Explanation:**
- Player interacts with the game via the UI (GraphicsEngine).
- GraphicsEngine translates input and sends it to CoreGameEngine.
- CoreGameEngine processes logic, updates state, and interacts with DAL.
- DAL loads/saves data and provides configs/models.
- CoreGameEngine sends updated state to GraphicsEngine for rendering.
- GraphicsEngine presents visuals, UI, and audio back to the Player.
