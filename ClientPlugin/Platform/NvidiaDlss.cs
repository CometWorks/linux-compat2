using System.Runtime.InteropServices;

namespace ClientPlugin.Platform;

/// <summary>
/// Turns on NVIDIA DLSS Super Resolution when its Linux libraries can run.
///
/// The native wrappers ship <c>libNvApiWrapper.so</c>, which answers the game's
/// <c>NvApiWrapper.dll</c> exports from NVML, and <c>libNvNgxWrapper.so</c>, which runs NVIDIA's
/// Vulkan NGX on the device behind vkd3d-proton in place of <c>NvNgxWrapper.dll</c>. With both
/// present and NVML reporting a driver, NvApi stays on and DXVK reports NVIDIA GPUs with
/// NVIDIA's vendor id, so the renderer's own DLSS eligibility check runs. Otherwise NvApi stays
/// off and DXVK keeps reporting them as AMD, so DLSS is simply not offered.
///
/// The game itself handles the rest: when NGX cannot start or the DLSS runtime
/// (<c>libnvidia-ngx-dlss.so.*</c>) is not found, it logs why and disables DLSS for the session.
/// </summary>
internal static class NvidiaDlss
{
    private const string NvApiLibrary = "NvApiWrapper.dll";
    private const string NgxLibrary = "NvNgxWrapper.dll";

    /// <summary>True when NvApi and the NGX wrapper may be used.</summary>
    internal static bool Enabled { get; private set; }

    internal static bool IsWrapper(string libraryName) =>
        Path.GetFileNameWithoutExtension(libraryName) is { } name
        && (
            name.Equals("NvApiWrapper", StringComparison.OrdinalIgnoreCase)
            || name.Equals("NvNgxWrapper", StringComparison.OrdinalIgnoreCase)
        );

    /// <summary>
    /// Decides once, before DXVK is loaded: DXVK reads its configuration when it starts.
    /// </summary>
    internal static unsafe void Install()
    {
        if (
            Environment.GetEnvironmentVariable("SE2_DLSS") is { } value
            && (value == "0" || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
        )
        {
            Console.WriteLine("[LinuxCompat] SE2_DLSS is off: NvApi and DLSS are disabled.");
            return;
        }
        if (LinuxNativeLibraryResolver.IsEnabled("SE2_CPU_RENDERING"))
            return;

        string? missing = new[] { NvApiLibrary, NgxLibrary }
            .Select(LinuxNativeLibraryResolver.MapNativeLibrary)
            .FirstOrDefault(path => !File.Exists(path));
        if (missing != null)
        {
            Console.WriteLine(
                $"[LinuxCompat] {Path.GetFileName(missing)} is missing, DLSS will be unavailable"
            );
            return;
        }
        if (
            !LinuxNativeLibraryResolver.TryLoad(NvApiLibrary, out nint nvApi)
            || !LinuxNativeLibraryResolver.TryLoad(NgxLibrary, out _)
        )
        {
            Console.WriteLine(
                "[LinuxCompat] WARNING: the NVIDIA wrappers could not be loaded, DLSS will be unavailable"
            );
            return;
        }

        var status = (delegate* unmanaged[Cdecl]<int>)
            NativeLibrary.GetExport(nvApi, "GetNvApiStatus");
        if (status() != 0)
        {
            var text = (delegate* unmanaged[Cdecl]<nint>)
                NativeLibrary.GetExport(nvApi, "GetNvApiStatusString");
            // Expected on AMD and Intel GPUs, where NVML finds no driver.
            Console.WriteLine(
                $"[LinuxCompat] No NVIDIA driver through NVML ({Marshal.PtrToStringAnsi(text())}), DLSS will be unavailable"
            );
            return;
        }

        string config = Environment.GetEnvironmentVariable("DXVK_CONFIG")
            is { Length: > 0 } existing
            ? existing + ";dxgi.hideNvidiaGpu = False"
            : "dxgi.hideNvidiaGpu = False";
        LinuxNativeLibraryResolver.SetEnvironmentVariable("DXVK_CONFIG", config);
        Enabled = true;
        Console.WriteLine("[LinuxCompat] NVIDIA driver found through NVML: NvApi and DLSS enabled");
    }
}
