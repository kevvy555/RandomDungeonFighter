# Common

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`RandomDungeonFighter.Common` is a cross-cutting library for shared infrastructure concerns. It is intentionally minimal — currently it contains only a base exception type. All other projects may reference it without introducing circular dependencies.

**Project target:** `netstandard2.0`

## Components

### CommonException

Base exception for all game-specific exceptions across all projects.

```csharp
public class CommonException : Exception
{
    public CommonException() { }
    public CommonException(string message) : base(message) { }
    public CommonException(string message, Exception innerException) : base(message, innerException) { }
}
```

All domain-specific exceptions (e.g. `ServiceException` in ServiceLayer) should derive from `CommonException` to allow catch-all handling at the top level.

> ⚠️ **Gap:** `ServiceException` currently inherits `System.Exception` directly, not `CommonException`. The exception hierarchy is not yet unified.

### Class1.cs

Intentional placeholder file — contains a comment acknowledging it is a stub. Not used.

## Rules & Constraints

- `Common` must not reference any other project in the solution (no circular dependency risk).
- New cross-cutting types (value objects, guard helpers, shared enums, etc.) should be added here rather than duplicated across projects.

## Known Gaps

| Gap | Detail |
|---|---|
| `ServiceException` does not extend `CommonException` | Exception hierarchy is fragmented |
| No shared guard/validation helpers | Common defensive-programming utilities (`Guard.NotNull`, etc.) are absent |
| No shared value objects | Things like `Result<T>`, `Option<T>`, or common enums live in CoreGameEngine rather than here |

## Cross-References

- [ServiceLayer](../ServiceLayer/ServiceLayer.md) — `ServiceException` should derive from `CommonException`
- All other projects — `CommonException` is the intended base for all game exceptions
