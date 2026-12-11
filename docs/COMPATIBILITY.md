# Compatibility Builds

The loader selects isolated implementations for game 0.111 (stable) and 0.115
(public beta). All other game APIs are rejected rather than guessed.
RitsuLib 0.6.16 or later is required at runtime.

- Main project: installed game 0.115 API and STS2.RitsuLib 0.6.16.
- Stable111: published 0.111 reference package and matching RitsuLib compatibility package.
- Beta113: archived project, not included in the default build or release.

The 0.113 snapshot is not redistributed or committed. Place `sts2.dll` and
`0Harmony.dll` from game 0.113 in `.godot/compat-references/0.113.0`, or pass
`-p:Sts2ReferenceDir=<directory>` to the Beta113 project. Do not substitute the
currently installed game's DLL after switching branches. Keep a separate backup
of this snapshot before cleaning Godot caches.

`dotnet build sts2diy.sln` builds and deploys both supported implementations.
Asset changes still require `dotnet build -t:ExportPck`.
The upload content contains only the loader, manifest, PCK, README files and
two compatibility DLLs. It must not contain docs or player configuration.

Automated tests run against the installed game API. Passing compilation for an
older API is not a substitute for testing that version in-game or multiplayer.
