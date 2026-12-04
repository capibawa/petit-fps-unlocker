#pragma once
#include <atomic>
#include <cstdint>

// Shared memory between the launcher and the stub. Mirrored by launcher/Game/SharedState.cs:
// keep the field order, sizes and values identical on both sides.
//
// Each field has one writer: the stub owns `status`, the launcher owns everything else.
namespace shared_state
{
	inline constexpr auto name = "Global\\PetitFpsUnlocker.SharedState.v1";

	enum class status : int32_t
	{
		none = 0,
		ready = 1,
		unity_player_not_loaded = 2,
		pattern_outdated = 3,
		not_writable = 4,
	};

	// Frame rate limits the stub enforces; the launcher shows the same numbers.
	namespace fps
	{
		inline constexpr int32_t min = 10;
		inline constexpr int32_t max = 1000;
		inline constexpr int32_t unlimited = -1; // the launcher sends this; any target <= 0 means the same
		inline constexpr int32_t background = 10; // with power saving, while the game is not the active window
	}

	namespace flags
	{
		inline constexpr int32_t power_save = 1 << 0;
		inline constexpr int32_t disable_vsync = 1 << 1;
	}

	struct layout
	{
		std::atomic<status> status;
		std::atomic<int32_t> target_fps; // <= 0 means unlimited
		std::atomic<int32_t> flags;
	};

	static_assert(sizeof(layout) == 12, "layout must match SharedState.cs");
}
