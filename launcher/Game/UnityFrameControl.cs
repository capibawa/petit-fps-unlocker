using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;

namespace PetitFpsUnlocker.Game;

/// <summary>
/// Unity's frame pacing state inside the game's UnityPlayer.dll (Unity 2022.3).
/// </summary>
/// <remarks>
/// Unity's frame limiter waits for max(vSyncCount / refreshRate, 1 / targetFrameRate) when VSync is on, and
/// 1 / targetFrameRate otherwise. A value &lt;= 0 means no limit. So a target above the monitor's refresh rate also
/// needs vSyncCount = 0.
/// </remarks>
internal sealed class UnityFrameControl : IDisposable
{
    private const int UnlimitedFps = -1;
    private const int MaxQualityLevels = 32;
    private const int HeaderSize = 0x1000;

    // Both are in the frame limiter, right after the call that turns vSyncCount into a frame time:
    //   call <vsync_frame_time>; movaps xmm1, xmm0; movd xmm0, [targetFrameRate]; cvtdq2ps xmm0, xmm0
    //   call <vsync_frame_time>; movd xmm2, [targetFrameRate]; xorps xmm1, xmm1; cvtdq2ps xmm2, xmm2
    // DispAt is where the movd's disp32 is, which ends the instruction.
    private static readonly (BytePattern Pattern, int DispAt)[] TargetFrameRateReaders =
    [
        (new("E8 ? ? ? ? 0F 28 C8 66 0F 6E 05 ? ? ? ? 0F 5B C0"), 12),
        (new("E8 ? ? ? ? 66 0F 6E 15 ? ? ? ? 0F 57 C9 0F 5B D2"), 9),
    ];

    //  0: mov rdx, [QualitySettings]       7: test rdx, rdx      10: je ...
    // 12: movsxd rax, [rdx + current]     16: imul rcx, rax, stride
    // 23: mov rax, [rdx + levels]         27: mov reg, [rcx + rax + vSyncCount]
    private static readonly BytePattern VSyncReader =
        new("48 8B 15 ? ? ? ? 48 85 D2 74 ? 48 63 42 ? 48 69 C8 ? ? ? ? 48 8B 42 ? 8B ? 01 ? ? ? ?");

    // The graphics device's VSync setter, storing the sync interval it presents with:
    //  0: mov ebx, edx                     2: mov rcx, rax       5: mov r8, [rax]
    //  8: call [r8 + 38h]                 12: mov rax, [device_state]
    // 19: mov [rax + sync_interval], ebx
    private static readonly BytePattern DeviceVSyncWriter =
        new("8B DA 48 8B C8 4C 8B 00 41 FF 50 38 48 8B 05 ? ? ? ? 89 98 ? ? ? ?");

    // QualitySettings* -> levels[current].vSyncCount.
    private sealed record VSyncPath(nint QualitySettings, int CurrentLevelOffset, int LevelsOffset, int LevelStride, int VSyncCountOffset);

    // Setting vSyncCount through Unity also hands it to the graphics device, which keeps its own copy and presents
    // with that one: [*DeviceState + SyncIntervalOffset].
    private sealed record DeviceVSyncPath(nint DeviceState, int SyncIntervalOffset);

    private readonly ProcessMemory _memory;
    private readonly nint _targetFrameRate;
    // Optional: without them the frame rate cap still works, but VSync stays on wherever the game turns it on.
    private readonly VSyncPath? _vSync;
    private readonly DeviceVSyncPath? _deviceVSync;

    private readonly GameValue _targetFps = new();
    private readonly Dictionary<int, GameValue> _vSyncCounts = []; // by quality level
    private readonly GameValue _syncInterval = new();

    private UnityFrameControl(ProcessMemory memory, nint targetFrameRate, VSyncPath? vSync, DeviceVSyncPath? deviceVSync) =>
        (_memory, _targetFrameRate, _vSync, _deviceVSync) = (memory, targetFrameRate, vSync, deviceVSync);

    /// <summary>Finds the variables by signature in <paramref name="game"/>'s UnityPlayer.dll.</summary>
    /// <exception cref="GameAttachException">They could not be found or reached.</exception>
    public static UnityFrameControl Attach(Process game)
    {
        ProcessMemory? memory = null;
        try
        {
            using var unityPlayer = game.Modules.Cast<ProcessModule>()
                .FirstOrDefault(module => module.ModuleName.Equals("UnityPlayer.dll", StringComparison.OrdinalIgnoreCase))
                ?? throw new GameAttachException("UnityPlayer.dll is not loaded in the game.");

            memory = new ProcessMemory(game.Id);
            return Locate(memory, unityPlayer.BaseAddress);
        }
        catch (Exception e)
        {
            memory?.Dispose();
            // InvalidOperationException: the game has exited.
            if (e is Win32Exception or InvalidOperationException or BadImageFormatException)
                throw new GameAttachException($"could not access the game ({e.Message.TrimEnd('.')}).", e);
            throw;
        }
    }

    private static unsafe UnityFrameControl Locate(ProcessMemory memory, nint module)
    {
        var (address, size) = FindCode(memory, module);
        // Native, so the copy (over 25 MB) is freed once scanned instead of lingering on the large object heap.
        var buffer = NativeMemory.Alloc((nuint)size);
        try
        {
            var code = new Span<byte>(buffer, size);
            if (!memory.TryRead(address, code))
                throw new GameAttachException("UnityPlayer.dll could not be read.");
            return Scan(memory, address, code);
        }
        finally
        {
            NativeMemory.Free(buffer);
        }
    }

    private static UnityFrameControl Scan(ProcessMemory memory, nint codeAddress, ReadOnlySpan<byte> code)
    {
        nint targetFrameRate = 0;
        foreach (var (pattern, dispAt) in TargetFrameRateReaders)
        {
            if (pattern.FindIn(code) is var match and >= 0)
            {
                targetFrameRate = Resolve(codeAddress, code, match + dispAt);
                break;
            }
        }
        if (targetFrameRate == 0)
            throw new GameAttachException("outdated pattern. A game update changed UnityPlayer.dll.");

        VSyncPath? vSync = null;
        if (VSyncReader.FindIn(code) is var reader and >= 0)
        {
            vSync = new VSyncPath(Resolve(codeAddress, code, reader + 3), code[reader + 15], code[reader + 26],
                Int32At(code, reader + 19), Int32At(code, reader + 30));
        }

        DeviceVSyncPath? deviceVSync = null;
        if (DeviceVSyncWriter.FindIn(code) is var writer and >= 0)
            deviceVSync = new DeviceVSyncPath(Resolve(codeAddress, code, writer + 15), Int32At(code, writer + 21));

        return new UnityFrameControl(memory, targetFrameRate, vSync, deviceVSync);
    }

    // A RIP-relative disp32 counts from the end of its instruction, which here is always the end of the disp32.
    private static nint Resolve(nint codeAddress, ReadOnlySpan<byte> code, int dispAt) =>
        codeAddress + dispAt + sizeof(int) + Int32At(code, dispAt);

    private static int Int32At(ReadOnlySpan<byte> code, int at) => BinaryPrimitives.ReadInt32LittleEndian(code[at..]);

    /// <summary>Where the module's code section is loaded, and its size.</summary>
    private static (nint Address, int Size) FindCode(ProcessMemory memory, nint module)
    {
        var header = new byte[HeaderSize];
        if (!memory.TryRead(module, header))
            throw new GameAttachException("UnityPlayer.dll could not be read.");

        var text = new PEHeaders(new MemoryStream(header), header.Length, isLoadedImage: true)
            .SectionHeaders.FirstOrDefault(section => section.Name == ".text");
        if (text.VirtualSize == 0)
            throw new GameAttachException("UnityPlayer.dll could not be read.");
        return (module + text.VirtualAddress, text.VirtualSize);
    }

    /// <summary>Call regularly: the game sets these values itself too.</summary>
    /// <returns>False if the frame rate could not be written.</returns>
    public bool Apply(int? fps, bool disableVSync)
    {
        if (disableVSync)
            DisableVSync();
        else
            RestoreVSync();
        return _targetFps.Override(_memory, _targetFrameRate, fps ?? UnlimitedFps);
    }

    /// <summary>Puts back the values the game last set itself.</summary>
    public void Restore()
    {
        RestoreVSync();
        _targetFps.Restore(_memory, _targetFrameRate);
    }

    private void DisableVSync()
    {
        if (FindQualityLevels() is var (levels, current))
        {
            if (!_vSyncCounts.TryGetValue(current, out var count))
                _vSyncCounts[current] = count = new GameValue();
            count.Override(_memory, VSyncCountAddress(levels, current), 0);
        }

        if (FindSyncInterval() is { } syncInterval)
            _syncInterval.Override(_memory, syncInterval, 0);
    }

    private void RestoreVSync()
    {
        if (_vSyncCounts.Count > 0 && FindQualityLevels() is var (levels, _))
        {
            foreach (var (level, count) in _vSyncCounts)
                count.Restore(_memory, VSyncCountAddress(levels, level));
            _vSyncCounts.Clear();
        }

        if (FindSyncInterval() is { } syncInterval)
            _syncInterval.Restore(_memory, syncInterval);
    }

    private nint VSyncCountAddress(nint levels, int level) => levels + (nint)level * _vSync!.LevelStride + _vSync.VSyncCountOffset;

    // Quality settings are heap objects that can be rebuilt at runtime, so walk the chain every time.
    private (nint Levels, int Current)? FindQualityLevels()
    {
        if (_vSync is null
            || !_memory.TryRead(_vSync.QualitySettings, out nint settings) || settings == 0
            || !_memory.TryRead(settings + _vSync.CurrentLevelOffset, out int current) || current is < 0 or >= MaxQualityLevels
            || !_memory.TryRead(settings + _vSync.LevelsOffset, out nint levels) || levels == 0)
            return null;
        return (levels, current);
    }

    // The device state only exists once the graphics device is up, and goes away with it.
    private nint? FindSyncInterval() =>
        _deviceVSync is not null && _memory.TryRead(_deviceVSync.DeviceState, out nint state) && state != 0
            ? state + _deviceVSync.SyncIntervalOffset
            : null;

    public void Dispose() => _memory.Dispose();
}

/// <summary>The message is the end of a sentence starting "Error: ".</summary>
internal sealed class GameAttachException(string message, Exception? inner = null) : Exception(message, inner);
