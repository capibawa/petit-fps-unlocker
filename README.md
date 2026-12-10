# Petit Planet FPS Unlocker

Petit Planet caps you at 30 or 60 FPS. This lets you set your own limit or remove it completely.

**[Download the latest release](https://github.com/capibawa/petit-fps-unlocker/releases/latest)**

> [!WARNING]
> This is against HoYoverse's terms of service. Use at your own risk, and see [Is it safe?](#is-it-safe) below.

## Quick start

1. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) if you don't already have it.
2. Download `PetitFpsUnlocker.exe` from the [latest release](https://github.com/capibawa/petit-fps-unlocker/releases/latest) and put it in its own folder, not the game folder.
3. Run it. If SmartScreen warns you, click **More info → Run anyway**. It shows up because the exe isn't signed.
4. Say yes to the admin prompt. The game runs as admin, so the unlocker has to as well.
5. Type in the frame rate you want, or click **Unlimited**.
6. Click **Start Game**. If the game's already running, the unlocker will find it.

The status line at the bottom shows whether it's waiting for the game, active, or if something went wrong.

## Tips

- To go past your monitor's refresh rate, turn on **Disable VSync** in Settings. **Unlimited** turns it on for you.
- To save power, turn on **Limit FPS in background** in Settings. It drops the frame rate (10 FPS by default) while another window is focused.
- The options under **Settings → Launch options** (resolution, monitor and so on) only apply when you start the game from the unlocker.

## Uninstalling

Delete `PetitFpsUnlocker.exe` and the `%LOCALAPPDATA%\PetitFpsUnlocker` folder. That folder holds your settings, and it's the only other place the unlocker writes to.

## Is it safe?

This modifies the game's memory, like the [Genshin FPS Unlock](https://github.com/34736384/genshin-fps-unlock) tool, so it's against HoYoverse's terms of service.

Petit Planet ships with two kernel anti-cheat drivers (`HoYoKProtect.sys` and `KProtect.sys`), but as of game version 1.0.0 neither one is loaded while you play. Tools like this have also been around for years without much sign of bans, but there are no guarantees.

### My antivirus flagged it

Some antivirus programs flag the unlocker as a trojan. It does the same things real malware does: it writes a DLL to `%LOCALAPPDATA%\PetitFpsUnlocker`, loads it into another process and changes that process's memory. It also isn't signed. That's enough for heuristic scanners, even though all it changes is the frame rate.

You don't have to take that on trust. All the source is here, and every release is built by [GitHub Actions](https://github.com/capibawa/petit-fps-unlocker/actions/workflows/release.yml) from a tagged commit. Releases after v1.2.0 list the exe's SHA-256 in their notes, so you can compare it against `Get-FileHash PetitFpsUnlocker.exe`. They also carry a build attestation, which you can check with the [GitHub CLI](https://cli.github.com/):

```powershell
gh attestation verify PetitFpsUnlocker.exe -R capibawa/petit-fps-unlocker
```

Or build it yourself (see [Building](#building)).

If your antivirus flags it, please [open an issue](https://github.com/capibawa/petit-fps-unlocker/issues) and say which antivirus it is and the name of the detection. That's what's needed to report the false positive to the vendor.

## Gallery

There are six themes to pick from in **Settings**:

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

You'll need Visual Studio 2026 with **Desktop development with C++** (v145 toolset) and the .NET 10 SDK. Then run:

```powershell
.\build.ps1
```

The output goes to `dist\PetitFpsUnlocker.exe`. If the build fails on the 260-character path limit, point it at a shorter folder: `.\build.ps1 -BuildDir C:\b`.

### How it works

There are two parts:

- `launcher/` (C#, WinForms) is the app itself. It finds or starts the game, then installs the stub as a `WH_GETMESSAGE` hook on the game's UI thread so Windows loads it into the game process. The launcher and stub pass settings through 16 bytes of shared memory (`launcher/Game/SharedState.cs`, `stub/src/shared_state.h`).
- `stub/` (C++) runs inside the game. It scans `UnityPlayer.dll` for byte patterns to find Unity's frame rate settings, then keeps writing your values to them.

<details>
<summary>Technical details: signatures and offsets</summary>

Petit Planet uses a stock Unity 2022.3.43f1 `UnityPlayer.dll`. In its frame limiter, `targetFrameRate` is a global int read by two instructions right after the call that turns `vSyncCount` into a frame time:

```
E8 ? ? ? ? 0F 28 C8 66 0F 6E 05 ? ? ? ? 0F 5B C0    call; movaps; movd xmm0, [targetFrameRate]; cvtdq2ps
E8 ? ? ? ? 66 0F 6E 15 ? ? ? ? 0F 57 C9 0F 5B D2    call; movd xmm2, [targetFrameRate]; xorps; cvtdq2ps
```

With VSync on, the limiter waits for `max(vSyncCount / refresh, 1 / targetFrameRate)`, so getting past the refresh rate also needs `vSyncCount = 0`. That value lives in the active quality level, which the stub gets to through the `QualitySettings` global that the same function reads:

```
48 8B 15 ? ? ? ? 48 85 D2 74 ? 48 63 42 ? 48 69 C8 ? ? ? ? 48 8B 42 ? 8B ? 01 ? ? ? ?
```

Unity also keeps a second copy of the VSync setting. When the game sets VSync through Unity, Unity passes it on to the graphics device, which stores it as the sync interval it presents with. If you only zero `vSyncCount`, the device still waits for each refresh and you stay capped. Petit Planet does this when it loads into the world, but not on the title screen, so the stub zeroes both. It finds the device's copy through the device's VSync setter, which loads the device state global and stores the interval in it:

```
8B DA 48 8B C8 4C 8B 00 41 FF 50 38 48 8B 05 ? ? ? ? 89 98 ? ? ? ?    mov ebx, edx; ...; call [r8+38h]; mov rax, [device_state]; mov [rax+sync_interval], ebx
```

The device state only exists while the graphics device is up, so the stub re-reads the pointer on every update and skips that copy when it's null. This pattern is optional. If it isn't found, the FPS cap still works, but VSync stays on wherever the game turns it on.

In both places the stub remembers the last non-zero value it overwrote, including when the game turns VSync back on by itself. When you turn Disable VSync off, it restores that value, unless the game has set its own since.

In game version 1.0.0 these resolve to `UnityPlayer.dll+0x1E01E60` (`targetFrameRate`), `+0x1EBF6A8` (`QualitySettings*`) and `+0x1F2DC40` (device state). In the quality settings, the current level index is at +0x6C, the levels array at +0x28, each level is 0x150 bytes, and `vSyncCount` is at +0x8C. The device's sync interval is at +0x338 in the device state.

</details>

### After a game update

If the status line says **outdated pattern**, the game's `UnityPlayer.dll` changed and the byte patterns need updating. Find the frame limiter in the new DLL (see the technical details above) and update the signatures in `stub/src/unity_frame_control.cpp`.

## License

[MIT](LICENSE). Based on [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) by 34736384, also MIT licensed.
