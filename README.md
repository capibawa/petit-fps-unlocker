# Petit Planet FPS Unlocker

Petit Planet ships with 30 and 60 FPS options. This unlocker lets you set any frame rate from 10 to 1000, or remove the limit entirely.

It is a rewrite of [34736384/genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) (MIT), adapted to Petit Planet.

## Use

1. Put `PetitFpsUnlocker.exe` in a folder **outside** the game folder. It needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
2. Run it and approve the admin prompt. The game runs elevated, so the unlocker has to as well.
3. Type a **Target frame rate** or pick a preset, or click **Unlimited**. Then click **Start Game**, or start the game however you like. The unlocker attaches to a running game by itself.

The status line shows what it is doing: waiting for the game, attaching, active, or the reason it failed.

| Setting | Where | Effect |
|---|---|---|
| Target frame rate | Main window | Applied 16 times a second, so the game's own 30/60 option can't override it |
| Unlimited | Main window | No cap, and VSync off |
| Disable VSync | Settings → General | Needed to go above your monitor's refresh rate |
| Power saving | Settings → General | 10 FPS while the game isn't the active window |
| Priority, display mode, resolution, monitor, extra arguments | Settings → Launch options | Only when the unlocker starts the game |

Settings are saved in `%LOCALAPPDATA%\PetitFpsUnlocker\config.json`. The stub DLL is unpacked to the same folder;
older copies are removed automatically. Delete that folder to remove everything the unlocker left behind.

## Anti-cheat

Petit Planet ships HoYo's kernel anti-cheat (`HoYoKProtect.sys`). It stops other programs from opening
the game's process to read or write its memory.

The Genshin Impact FPS Unlocker works the same way: it loads a small DLL into the game through a
Windows message hook, and that DLL changes the frame rate from inside the game. HoYo's anti-cheat in
Genshin seems to tolerate this: the tool has been widely used for years, and HoYo is not publicly known to act against it.
Petit Planet's protection has not reacted to this unlocker in testing so far.

That is not a guarantee. Changing the game's memory still breaks HoYoverse's terms of service, and
the anti-cheat could start detecting it in any update. Use it at your own risk.

## How it works

- **`launcher/`** (C#, WinForms): finds the game, launches it, and installs the stub. The anti-cheat
  blocks opening the game's process for writing. So the stub is installed as a `WH_GETMESSAGE` hook
  on the game's UI thread, and Windows loads it into the game. The two talk through 12 bytes of
  shared memory (`launcher/Game/SharedState.cs`, `stub/src/shared_state.h`).
- **`stub/`** (C++): runs inside the game. It finds Unity's frame pacing variables in
  `UnityPlayer.dll` by signature, then keeps writing the launcher's settings to them.

Petit Planet uses an unmodified Unity 2022.3.43f1 `UnityPlayer.dll`. In its frame limiter,
`targetFrameRate` is a global int that two instructions read right after the call that turns
`vSyncCount` into a frame time:

```
E8 ? ? ? ? 0F 28 C8 66 0F 6E 05 ? ? ? ? 0F 5B C0    call; movaps; movd xmm0, [targetFrameRate]; cvtdq2ps
E8 ? ? ? ? 66 0F 6E 15 ? ? ? ? 0F 57 C9 0F 5B D2    call; movd xmm2, [targetFrameRate]; xorps; cvtdq2ps
```

With VSync on, the limiter waits for `max(vSyncCount / refresh, 1 / targetFrameRate)`, so going above
the refresh rate also needs `vSyncCount = 0`. That count is in the active quality level, which the stub
reaches through the `QualitySettings` global read by the same function:

```
48 8B 15 ? ? ? ? 48 85 D2 74 ? 48 63 42 ? 48 69 C8 ? ? ? ? 48 8B 42 ? 8B ? 01 ? ? ? ?
```

In game version 1.0.0 these resolve to `UnityPlayer.dll+0x1E01E60` (`targetFrameRate`) and `+0x1EBF6A8`
(`QualitySettings*`). The quality level layout there is current at +0x6C, levels at +0x28, stride
0x150 and `vSyncCount` at +0x8C.

### After a game update

If the status line says **outdated pattern**, `UnityPlayer.dll` has changed. Find the frame limiter
in the new DLL. It is the code that loads a global int with `movd` and `cvtdq2ps` right after
calling the vSyncCount-to-frame-time helper. Then update the signatures in
`stub/src/unity_frame_control.cpp`.

## Build

You need Visual Studio 2026 with **Desktop development with C++** (v145 toolset) and the .NET 10 SDK.

```powershell
.\build.ps1
```

This builds the stub, embeds it in the launcher, and writes `dist\PetitFpsUnlocker.exe`.
If the repo is deep enough to hit the 260-character path limit, pass a short build folder:
`.\build.ps1 -BuildDir C:\b`.

## License

[MIT](LICENSE). It includes code adapted from [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock)
by 34736384, which is also MIT licensed.
