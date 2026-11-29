# Godot graphics

Owns procedural meshes, render mappings, primitive character construction, camera and visual animation. Reference Core contracts, never legacy presentation or DAL. The production Game project owns the only Godot resource root. Keep editor-attached C# scripts and .tscn/.tres files in that root; this library supplies ordinary managed builders and adapters, not independently imported scene scripts. Verify loading and export at feature validation.
