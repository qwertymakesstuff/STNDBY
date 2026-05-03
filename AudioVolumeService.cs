using System.Runtime.InteropServices;

namespace StandbyDesk;

public sealed class AudioVolumeService
{
    public float GetVolume()
    {
        var endpoint = GetEndpointVolume();
        endpoint.GetMasterVolumeLevelScalar(out var level);
        return Math.Clamp(level, 0, 1);
    }

    public void SetVolume(float volume)
    {
        var endpoint = GetEndpointVolume();
        var level = Math.Clamp(volume, 0, 1);
        endpoint.SetMasterVolumeLevelScalar(level, Guid.Empty);
    }

    private static IAudioEndpointVolume GetEndpointVolume()
    {
        var enumerator = (IMMDeviceEnumerator)(object)new MMDeviceEnumerator();
        enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out var device);
        var endpointVolumeId = typeof(IAudioEndpointVolume).GUID;
        device.Activate(endpointVolumeId, 23, IntPtr.Zero, out var endpoint);
        return (IAudioEndpointVolume)endpoint;
    }

    private enum EDataFlow
    {
        Render,
        Capture,
        All
    }

    private enum ERole
    {
        Console,
        Multimedia,
        Communications
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private sealed class MMDeviceEnumerator;

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(EDataFlow dataFlow, uint stateMask, out IntPtr devices);
        void GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        void Activate(
            [MarshalAs(UnmanagedType.LPStruct)] Guid iid,
            uint classContext,
            IntPtr activationParams,
            [MarshalAs(UnmanagedType.IUnknown)] out object interfacePointer);
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(IntPtr notify);
        void UnregisterControlChangeNotify(IntPtr notify);
        void GetChannelCount(out uint channelCount);
        void SetMasterVolumeLevel(float level, Guid eventContext);
        void SetMasterVolumeLevelScalar(float level, Guid eventContext);
        void GetMasterVolumeLevel(out float level);
        void GetMasterVolumeLevelScalar(out float level);
    }
}
