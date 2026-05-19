# Input Mapping and Action Routing System - Class Relationships

```mermaid
classDiagram
    class IInputActionSource {
      <<interface>>
      +IsPressed(action)
      +WasPressed(action)
      +IsModifierHeld(modifier)
    }
    class NezInputActionSource {
      +Update()
      +IsPressed(action)
      +WasPressed(action)
      +IsModifierHeld(modifier)
    }
    class IKeyMap {
      <<interface>>
      +Bindings
    }
    class DungeonKeyMap
    class ProcessingKeyMap
    class AssemblyKeyMap
    class InputAction
    class InputModifier
    class GameKey

    IInputActionSource <|.. NezInputActionSource
    NezInputActionSource --> IKeyMap : consumes bindings
    IKeyMap <|.. DungeonKeyMap
    IKeyMap <|.. ProcessingKeyMap
    IKeyMap <|.. AssemblyKeyMap
    IKeyMap --> InputAction : maps
    IKeyMap --> GameKey : maps to physical keys
    NezInputActionSource --> InputModifier : checks held modifiers
``