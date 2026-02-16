namespace RandomDungeonFighter.Core.Input;

public interface IInputActionSource
{
    bool IsPressed(InputAction action);
    bool WasPressed(InputAction action);
    bool IsModifierHeld(InputModifier modifier);
}
