# Petit Planet FPS Unlocker

Petit Planet caps you at 30 or 60 FPS. This tool lets you set your own limit, or remove it entirely.

**[Download the latest release](https://github.com/capibawa/petit-fps-unlocker/releases/latest)**

> [!WARNING]
> This breaks HoYoverse's terms of service. Use at your own risk. See [Is it safe?](#is-it-safe) below.

## Quick start

1. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) if you don't have it.
2. Download `PetitFpsUnlocker.exe` from the [latest release](https://github.com/capibawa/petit-fps-unlocker/releases/latest) and put it in its own folder. **Don't put it inside the game folder.**
3. Run it and click **Yes** on the admin prompt. (The game runs as admin, so the unlocker must too.)
4. Enter the frame rate you want, or click **Unlimited**.
5. Click **Start Game**. If the game is already running, the unlocker finds it on its own.

The status line at the bottom tells you what's happening: waiting for the game, active, or what went wrong.

## Tips

- **Going above your monitor's refresh rate?** Turn on **Disable VSync** in Settings. (**Unlimited** does this for you.)
- **Want to save power?** Turn on **Limit FPS in background** in Settings to lower the frame rate (10 FPS by default) while another window is active.
- Options under **Settings → Launch options** (resolution, monitor, and so on) only apply when you start the game from the unlocker.

## Uninstalling

Delete `PetitFpsUnlocker.exe` and the folder `%LOCALAPPDATA%\PetitFpsUnlocker`. That folder holds your settings and is the only other place the unlocker writes to.

## Is it safe?

Like the [Genshin FPS Unlock](https://github.com/34736384/genshin-fps-unlock) tool, this unlocker modifies the game's memory, which breaks HoYoverse's terms of service.

Petit Planet ships two kernel anti-cheat drivers (`HoYoKProtect.sys` and `KProtect.sys`), but in game version 1.0.0 neither is loaded while the game runs. Unlockers like this have also been around for years without apparent widespread enforcement. Still, there's no guarantee Petit Planet's anti-cheat will treat this one the same way once it's active.

## Gallery

Six themes, picked in **Settings**:

<table>
  <tr>
    <td align="center"><img src="docs/images/main-cream.png" alt="Main window, Cream theme" width="280"><br>Cream</td>
    <td align="center"><img src="docs/images/main-sky.png" alt="Main window, Sky theme" width="280"><br>Sky</td>
    <td align="center"><img src="docs/images/main-lavender.png" alt="Main window, Lavender theme" width="280"><br>Lavender</td>
  </tr>
  <tr>
    <td align="center"><img src="docs/images/main-strawberry.png" alt="Main window, Strawberry theme" width="280"><br>Strawberry</td>
    <td align="center"><img src="docs/images/main-peach.png" alt="Main window, Peach theme" width="280"><br>Peach</td>
    <td align="center"><img src="docs/images/main-mint.png" alt="Main window, Mint theme" width="280"><br>Mint</td>
  </tr>
</table>

<table>
  <tr>
    <td align="center"><img src="docs/images/settings-general.png" alt="Settings, General tab" width="400"><br>Settings</td>
    <td align="center"><img src="docs/images/settings-launch.png" alt="Settings, Launch options tab" width="400"><br>Launch options</td>
  </tr>
</table>

## For developers

### Building

You need Visual Studio 2026 with **Desktop development with C++** (v145 toolset) and the .NET 10 SDK. Then run:

```powershell
.\build.ps1
```

This builds everything into `dist\PetitFpsUnlocker.exe`. If the build fails because of the 260-character path limit, use a short build folder: `.\build.ps1 -BuildDir C:\b`.

### How it works

The project has two parts:

- **`launcher/`** (C#, WinForms) is the app you see. It finds and starts the game, then installs the stub. The stub is installed as a `WH_GETMESSAGE` hook on the game's UI thread, so Windows loads it into the game itself. The launcher and stub share 16 bytes of memory to pass settings (`launcher/Game/SharedState.cs`, `stub/src/shared_state.h`).
- **`stub/`** (C++) runs inside the game. It finds Unity's frame rate settings in `UnityPlayer.dll` by searching for byte patterns, then keeps writing your settings to them.

<details>
<summary>Technical details: signatures and offsets</summary>

Petit Planet uses an unmodified Unity 2022.3.43f1 `UnityPlayer.dll`. In its frame limiter, `targetFrameRate` is a global int that two instructions read right after the call that turns `vSyncCount` into a frame time:

```
E8 ? ? ? ? 0F 28 C8 66 0F 6E 05 ? ? ? ? 0F 5B C0    call; movaps; movd xmm0, [targetFrameRate]; cvtdq2ps
E8 ? ? ? ? 66 0F 6E 15 ? ? ? ? 0F 57 C9 0F 5B D2    call; movd xmm2, [targetFrameRate]; xorps; cvtdq2ps
```

With VSync on, the limiter waits for `max(vSyncCount / refresh, 1 / targetFrameRate)`, so going above the refresh rate also needs `vSyncCount = 0`. That count is in the active quality level, which the stub reaches through the `QualitySettings` global read by the same function:

```
48 8B 15 ? ? ? ? 48 85 D2 74 ? 48 63 42 ? 48 69 C8 ? ? ? ? 48 8B 42 ? 8B ? 01 ? ? ? ?
```

Unity keeps a second copy of the VSync setting. When the game sets VSync through Unity, Unity also passes it to the graphics device, which stores it as the sync interval it presents each frame with. Zeroing only `vSyncCount` leaves the device waiting for each refresh, so the game stays capped at the refresh rate. Petit Planet does this when it loads into the world but not on the title screen. The stub therefore zeroes both copies. It finds the device's copy through the device's VSync setter, which loads the device state global and stores the interval into it:

```
8B DA 48 8B C8 4C 8B 00 41 FF 50 38 48 8B 05 ? ? ? ? 89 98 ? ? ? ?    mov ebx, edx; ...; call [r8+38h]; mov rax, [device_state]; mov [rax+sync_interval], ebx
```

The device state only exists while the graphics device is up, so the stub follows the pointer on every update and skips the device's copy while it's missing. This pattern is optional: if it isn't found, the FPS cap still works, but VSync stays on wherever the game has set it.

In both places the stub remembers the last non-zero value it replaced, including when the game turns VSync back on itself. When Disable VSync is turned off, it writes that value back, unless the game has set a value of its own since.

In game version 1.0.0 these resolve to `UnityPlayer.dll+0x1E01E60` (`targetFrameRate`), `+0x1EBF6A8` (`QualitySettings*`) and `+0x1F2DC40` (device state). The quality level layout there is current at +0x6C, levels at +0x28, stride 0x150 and `vSyncCount` at +0x8C. The device's sync interval is at +0x338 in the device state.

</details>

### After a game update

If the status line says **outdated pattern**, the game's `UnityPlayer.dll` has changed and the byte patterns need updating. Find the frame limiter in the new DLL (see the technical details above), then update the signatures in `stub/src/unity_frame_control.cpp`.

## License

[MIT](LICENSE). Based on [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) by 34736384, also MIT licensed.
