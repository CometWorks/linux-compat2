# Internals

[← README](../README.md)

## Patching notes

Patch attributes declare the Harmony targets, all of them in the `Finish` category. The
preloader installs that category before `Program.Main` can be JIT-compiled. Keep new patches
there unless you know their target runs after plugin initialization.

Krafs.Publicizer gives compile-time access to non-public game APIs. Its `<Publicize>` entries in
`ClientPlugin/ClientPlugin.csproj` have to match the `IgnoresAccessChecksTo` declarations in
`ClientPlugin/Tools/GameAssembliesToPublicize.cs`.

`ClientPlugin/GlobalUsings.cs` carries the usings the sources were written against. Pulsar's
Roslyn compiler does not run MSBuild, so it never applies `ImplicitUsings`.

Pulsar's plugin compiler picks up `VRage.Library.Generator` transitively, and that assembly
duplicates several `VRage.Library` types. Code touching any of those conflicting types has to go
through reflection.

Some renderer patches target callers because Harmony 2.4.2 could not handle exception filters
in the original methods. Others target constructed generic methods because MonoMod cannot
rewrite open generic definitions.

Pulsar 2.5 stores compiled plugins under `~/.config/Pulsar/Modern/Plugins/<hash>/`.
The hash comes from the plugin ID. Pulsar checks the development folder's source files
on launch and rebuilds when they change. Compile errors appear in
`~/.config/Pulsar/Modern/info.log`. Game logs are in `~/.config/SpaceEngineers2/Temp/Logs/`.

## Repository layout

- `ClientPlugin/Patches/`: Harmony patches, grouped by compatibility function into `NullSafety`,
  `PathHandling`, `PlatformGuards`, `Rendering`, `SystemAbstraction` and `UIDisplay`
- `ClientPlugin/Preloading/`: Cecil rewrites applied before game assemblies load
- `ClientPlugin/Platform/`: SDL windowing, input and threading, Linux engine components, the data
  folder, HTTP, the splash screen, the startup dependency check, and assembly and native library
  resolution
- `ClientPlugin/Tools/`: publicizer declarations, transpiler helpers and preloader helpers
- `ClientPlugin/Preloader.cs`: ReadyToRun rewriting and early `Finish` category installation
- `ClientPlugin/ReadyToRun.cs`: shipped ReadyToRun assembly list
- `ClientPlugin/Plugin.cs`: the `IPlugin` Pulsar loads. All the compatibility work happens in
  the preloader, so this type only announces the plugin
- `ClientPlugin/ClientPlugin.xml`: Pulsar and Pulsar Hub metadata, including native assets
- `Checks/InstallSmoke/`: patch installation and Cecil rewrite smoke check
