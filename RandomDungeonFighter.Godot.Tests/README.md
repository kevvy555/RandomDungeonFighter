# Godot tests

NUnit matching existing backend suites. Mirror source paths and name tests {SourceFileName}Test.cs. Managed tests must avoid native Godot calls without a runtime; runtime-dependent scene checks belong in a Godot runtime harness/manual validation. Author tests alongside implementation; do not execute until S60 complete.
