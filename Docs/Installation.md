# Installation

[← README](../README.md)

## Prerequisites

- Space Engineers 2 installed by the native Linux Steam client
- Pulsar with its `Modern.bin` Linux executable, normally under `~/.config/Pulsar`
- .NET 10 runtime
- A Vulkan-capable graphics driver
- The two dependency archives, `se2-dependencies.tar.gz` and `se2-native-wrappers.tar.gz`,
  declared as assets in `ClientPlugin/ClientPlugin.xml` with paths relative to the repository
  root

## System packages

The dependency archives carry DXVK, vkd3d-proton, SDL3, DXC, FMOD, FidelityFX and the PE-loader
wrappers, but a few libraries have to come from your distribution. The plugin checks for those on
startup and names the ones it could not find, along with the packages below.

| Library | Debian/Ubuntu | Fedora | Arch |
| --- | --- | --- | --- |
| `libvulkan.so.1` (plus a Vulkan driver for your GPU) | `libvulkan1`, `mesa-vulkan-drivers` | `vulkan-loader`, `mesa-vulkan-drivers` | `vulkan-icd-loader`, `vulkan-radeon` / `vulkan-intel` / `nvidia-utils` |
| X11: `libX11.so.6`, `libXext.so.6` | `libx11-6`, `libxext6` | `libX11`, `libXext` | `libx11`, `libxext` |
| Wayland: `libwayland-client.so.0`, `libwayland-cursor.so.0`, `libwayland-egl.so.1`, `libxkbcommon.so.0` | `libwayland-client0`, `libwayland-cursor0`, `libwayland-egl1`, `libxkbcommon0` | `libwayland-client`, `libwayland-cursor`, `libwayland-egl`, `libxkbcommon` | `wayland`, `libxkbcommon` |
| Audio, one of: `libpulse.so.0` (PulseAudio or PipeWire), `libasound.so.2` | `libpulse0`, `libasound2` | `pulseaudio-libs`, `alsa-lib` | `libpulse`, `alsa-lib` |

You need either the X11 set or the Wayland set, not both. Setting
[`SDL_VIDEODRIVER`](Running.md#environment-variables) to `x11` or `wayland` narrows the check to
that one, and `offscreen` needs neither.

A missing audio backend is not fatal: the game starts with a warning and stays silent. Without
FidelityFX there is no FSR upscaling.

## NVIDIA DLSS

`se2-native-wrappers.tar.gz` carries `libNvApiWrapper.so` and `libNvNgxWrapper.so`, the Linux
counterparts of the game's `NvApiWrapper.dll` and `NvNgxWrapper.dll`. They run DLSS Super
Resolution through NVIDIA's Vulkan NGX on the device vkd3d-proton creates. They need the
proprietary NVIDIA driver's `libnvidia-ml.so.1` and `libnvidia-ngx.so.1`, which the
distributions' NVIDIA driver packages install, and an RTX GPU.

The DLSS runtime itself, `libnvidia-ngx-dlss.so.<version>`, is NVIDIA's binary and is not part
of any archive here. Download the build matching the NGX SDK the wrappers were built with and put
it next to `libNvNgxWrapper.so`, or in a directory named by
[`SE2_DLSS_PATH`](Running.md#environment-variables):

```bash
curl -fL -o libnvidia-ngx-dlss.so.310.9.16 \
  https://raw.githubusercontent.com/NVIDIA/DLSS/9981c6350dc58c0ce21f024fd65e31e851c31689/lib/Linux_x86_64/rel/libnvidia-ngx-dlss.so.310.9.16
echo '30982c937afed85c96b8d313323de9a650a2eec6de1bb0f714b21750f4ce98f6  libnvidia-ngx-dlss.so.310.9.16' | sha256sum -c
```

Its use is governed by the NVIDIA RTX SDKs License, shipped as `NVIDIA-RTX-SDK-LICENSE.txt` in
the native wrapper archive.

DLSS degrades rather than failing. On a GPU without an NVIDIA driver, or with
[`SE2_DLSS=0`](Running.md#environment-variables), NvApi stays off and DLSS is not offered. When
NGX cannot start or the runtime is missing, the game logs `DLSS: NGX ...` and turns DLSS off for
the session.
