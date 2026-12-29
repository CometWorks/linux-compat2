# Development

[← README](../README.md)

## Setup

The build finds the game in the standard Steam directories on its own. If yours is somewhere
else, create the git-ignored `Directory.Build.props.user` file in the repository root:

```xml
<Project>
    <PropertyGroup>
        <Game2>/path/to/SpaceEngineers2/Game2</Game2>
    </PropertyGroup>
</Project>
```

Load the plugin through a Pulsar development source, as below. Builds don't deploy anything
unless `Pulsar` is set in that file (for example to `$(HOME)/.config/Pulsar`) or passed as
`-p:Pulsar=...`. A deployed copy shows up as a separate local plugin and can shadow the
published one when the development source is disabled.

Register the repository under `LocalPluginSources` in Pulsar 2.5's
`~/.config/Pulsar/Modern/sources.xml`:

```xml
<LocalPlugin>
  <Name>linux-compat</Name>
  <Folder>/work/se/se2/linux-compat2</Folder>
  <File>ClientPlugin/ClientPlugin.xml</File>
  <Enabled>true</Enabled>
</LocalPlugin>
```

Save an older profile through Pulsar 2.5 before editing it. With Pulsar closed, add
the following entry to `<Plugins>` in `~/.config/Pulsar/Modern/Profiles/Current.xml`
unless that ID is already enabled. Development folders build in Debug by default.

```xml
<Plugin Id="linux-compat" />
```

Build the solution with:

```bash
dotnet build LinuxCompat.sln
```

That works the same on Windows and Linux. `dotnet clean LinuxCompat.sln` removes the build
output. There are no platform-specific build scripts in the repository.

With `Pulsar` set, the client project deploys `plugin.dll` and `plugin.xml` to
`<Pulsar>/Modern/Local/linux-compat`.

## Formatting

Install CSharpier once, then format the repository before each commit:

```bash
dotnet tool install -g csharpier
csharpier format .
```

`csharpier check .` verifies the formatting without touching any files. `.csharpierignore`
keeps CSharpier on C# source and off the build output.

## Verification

`Checks/InstallSmoke` installs the full `Finish` Harmony category against the shipped binaries.
That runs every transpiler and checks its IL anchors, all without starting the game. It also
applies the `VRage.Steam` Cecil rewrite and prepares the rewritten methods, and checks the
Stopwatch timestamp patches with an uptime past the vanilla overflow limit. The check fails when
the number of patched methods changes, so if you add or remove a patch, update the expected count
in `Checks/InstallSmoke/Program.cs`.

```bash
dotnet build Checks/InstallSmoke/InstallSmoke.csproj -p:Game2=/path/to/SpaceEngineers2/Game2
COMPlus_ReadyToRun=0 \
SE2_NATIVE_DIR=/dir/with/all/so/files \
PULSAR_LIBRARIES=/path/to/Pulsar/Libraries/Modern \
  dotnet Checks/InstallSmoke/bin/Debug/net10.0/InstallSmoke.dll \
  /path/to/SpaceEngineers2/Game2
```

`COMPlus_ReadyToRun=0` is required. Without it the types in the rewritten `VRage.Steam`
assembly do not resolve and the prepatch check fails.

The check requests FSR with the bundled FidelityFX loader. Run it again with
`--without-fsr` after the Game2 path to simulate an unloadable library. Both runs
check that the renderer's FSR and temporal upscaling flags agree with the effective
mode and that the player's stored settings stay intact.

It also checks that NvApi is on exactly when DLSS is enabled, answering from
`libNvApiWrapper.so` on a machine with the NVIDIA driver. Run it with `SE2_DLSS=0` to check
the disabled path there.
