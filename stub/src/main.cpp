#include <Windows.h>
#include <algorithm>
#include <memory>
#include <string_view>
#include "shared_state.h"
#include "unity_frame_control.h"

#pragma comment(lib, "ntdll.lib")
EXTERN_C LONG NTAPI LdrAddRefDll(ULONG flags, PVOID base_address);

namespace
{
	constexpr ULONG ldr_addref_dll_pin = 1;
	constexpr DWORD tick_ms = 62; // not tied to how often the launcher publishes settings
	constexpr int32_t unity_unlimited_fps = -1; // Unity's targetFrameRate for no cap

	struct handle_closer { void operator()(HANDLE handle) const { CloseHandle(handle); } };
	struct view_unmapper { void operator()(void* view) const { UnmapViewOfFile(view); } };

	bool is_game_process()
	{
		wchar_t path[MAX_PATH]{};
		GetModuleFileNameW(nullptr, path, MAX_PATH);
		return std::wstring_view(path).ends_with(L"\\PetitPlanet.exe");
	}

	// The game's main window. It is looked up again whenever the old one is gone, because the game
	// recreates it when switching between windowed and fullscreen.
	class game_window
	{
	public:
		// False while the window can't be found, so power saving never throttles a game it can't see.
		bool is_in_background()
		{
			if (!IsWindow(hwnd_))
				hwnd_ = find();
			return hwnd_ && GetForegroundWindow() != hwnd_;
		}

	private:
		static HWND find()
		{
			HWND found = nullptr;
			EnumWindows([](HWND hwnd, LPARAM param) -> BOOL
			{
				DWORD pid = 0;
				GetWindowThreadProcessId(hwnd, &pid);

				char class_name[32]{};
				GetClassNameA(hwnd, class_name, sizeof(class_name));

				if (pid != GetCurrentProcessId() || std::string_view(class_name) != "UnityWndClass")
					return TRUE;

				*reinterpret_cast<HWND*>(param) = hwnd;
				return FALSE;
			}, reinterpret_cast<LPARAM>(&found));
			return found;
		}

		HWND hwnd_ = nullptr;
	};

	int32_t effective_fps(int32_t requested, bool in_background)
	{
		if (in_background)
			return shared_state::fps::background;
		return requested <= 0 ? unity_unlimited_fps : std::clamp(requested, shared_state::fps::min, shared_state::fps::max);
	}

	DWORD WINAPI run(LPVOID self)
	{
		if (!is_game_process())
			return 0;

		// Stay loaded after the launcher removes its hook.
		LdrAddRefDll(ldr_addref_dll_pin, self);

		const std::unique_ptr<void, handle_closer> mapping(OpenFileMappingA(FILE_MAP_ALL_ACCESS, FALSE, shared_state::name));
		const std::unique_ptr<void, view_unmapper> view(mapping ? MapViewOfFile(mapping.get(), FILE_MAP_ALL_ACCESS, 0, 0, sizeof(shared_state::layout)) : nullptr);
		if (!view)
		{
			MessageBoxW(nullptr, L"Could not connect to the launcher (shared memory unavailable).", L"Petit FPS Unlocker", MB_ICONERROR);
			return 0;
		}

		auto& shared = *static_cast<shared_state::layout*>(view.get());

		const auto unity_player = GetModuleHandleW(L"UnityPlayer.dll");
		if (!unity_player)
		{
			shared.status = shared_state::status::unity_player_not_loaded;
			return 0;
		}

		auto control = unity_frame_control::locate(unity_player);
		if (!control)
		{
			shared.status = control.error();
			return 0;
		}

		shared.status = shared_state::status::ready;

		game_window window;
		while (true)
		{
			const auto flags = shared.flags.load();
			const bool in_background = (flags & shared_state::flags::power_save) && window.is_in_background();

			control->set_target_frame_rate(effective_fps(shared.target_fps, in_background));
			control->set_vsync_disabled((flags & shared_state::flags::disable_vsync) != 0);

			Sleep(tick_ms);
		}
	}
}

BOOL WINAPI DllMain(HINSTANCE instance, DWORD reason, LPVOID)
{
	if (reason == DLL_PROCESS_ATTACH)
	{
		DisableThreadLibraryCalls(instance);
		if (const auto thread = CreateThread(nullptr, 0, run, instance, 0, nullptr))
			CloseHandle(thread);
	}
	return TRUE;
}

// The hook procedure the launcher installs to get this DLL loaded into the game's UI thread.
// Exported under this exact name: launcher/Game/StubInjector.cs looks it up.
EXTERN_C __declspec(dllexport) LRESULT CALLBACK hook_proc(int code, WPARAM w_param, LPARAM l_param)
{
	return CallNextHookEx(nullptr, code, w_param, l_param);
}
