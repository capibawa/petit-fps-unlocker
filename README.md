# Petit Planet FPS Unlocker

Petit Planet only lets you pick 30 or 60 FPS. This tool lets you pick any frame rate from 10 to 1000, or remove the cap completely.

**[Download the latest release](https://github.com/capibawa/petit-fps-unlocker/releases/latest)**

It is based on [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) by 34736384 (MIT), rewritten for Petit Planet.

> [!WARNING]
> Using this tool breaks HoYoverse's terms of service. It has not been detected so far, but that could change with any game update. Use it at your own risk. See [Is it safe?](#is-it-safe) below.

## Quick start

1. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) if you don't have it.
2. Download `PetitFpsUnlocker.exe` from the [latest release](https://github.com/capibawa/petit-fps-unlocker/releases/latest) and put it in its own folder. **Don't put it inside the game folder.**
3. Run it and click **Yes** on the admin prompt. (The game runs as admin, so the unlocker must too.)
4. Enter the frame rate you want, or click **Unlimited**.
5. Click **Start Game**. If the game is already running, the unlocker finds it on its own.

The status line at the bottom tells you what's happening: waiting for the game, active, or what went wrong.

## Tips

- **Going above your monitor's refresh rate?** Turn on **Disable VSync** in Settings. (**Unlimited** does this for you.)
- **Want to save power?** Turn on **Power saving** in Settings to drop to 10 FPS when the game is in the background.
- The game's own 30/60 setting won't override yours. The unlocker keeps reapplying your choice.
- Options under **Settings → Launch options** (resolution, monitor, and so on) only apply when you start the game from the unlocker.

## Uninstalling

Delete `PetitFpsUnlocker.exe` and the folder `%LOCALAPPDATA%\PetitFpsUnlocker`. That folder holds your settings and is the only other place the unlocker writes to.

## Is it safe?

Petit Planet uses HoYo's kernel anti-cheat (`HoYoKProtect.sys`), which blocks other programs from changing the game's memory directly.

The unlocker works the same way as the well-known Genshin Impact FPS unlocker: it gets Windows to load a small helper DLL into the game, and that DLL changes the frame rate from inside. The Genshin version has been used widely for years, and HoYo is not publicly known to have acted against it. Petit Planet's anti-cheat hasn't reacted to this unlocker in testing either.

That's not a guarantee. It still breaks the terms of service, and detection could be added in any update.

## For developers

### Building

You need Visual Studio 2026 with **Desktop development with C++** (v145 toolset) and the .NET 10 SDK. Then run:

```powershell
.\build.ps1
```

This builds everything into `dist\PetitFpsUnlocker.exe`. If the build fails because of the 260-character path limit, use a short build folder: `.\build.ps1 -BuildDir C:\b`.

### How it works

The project has two parts:

- **`launcher/`** (C#, WinForms) is the app you see. It finds and starts the game, then installs the stub. Because the anti-cheat blocks writing to the game's process, the stub is installed as a `WH_GETMESSAGE` hook on the game's UI thread, so Windows loads it into the game itself. The launcher and stub share 12 bytes of memory to pass settings (`launcher/Game/SharedState.cs`, `stub/src/shared_state.h`).
- **`stub/`** (C++) runs inside the game. It finds Unity's frame rate settings in `UnityPlayer.dll` by searching for byte patterns, then keeps writing your settings to them.

<details>
<summary>Technical details: signatures and offsets</summary>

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

</details>

### After a game update

If the status line says **outdated pattern**, the game's `UnityPlayer.dll` has changed and the byte patterns need updating. Find the frame limiter in the new DLL (the code that loads a global int with `movd` and `cvtdq2ps` right after calling the vSyncCount-to-frame-time helper), then update the signatures in `stub/src/unity_frame_control.cpp`.

## License

[MIT](LICENSE). Includes code adapted from [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) by 34736384, also MIT licensed.
