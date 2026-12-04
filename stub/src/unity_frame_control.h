#pragma once
#include <Windows.h>
#include <array>
#include <cstdint>
#include <expected>
#include <optional>
#include "shared_state.h"

// Direct access to Unity's frame pacing state inside UnityPlayer.dll (Unity 2022.3).
//
// Unity's frame limiter waits for max(vSyncCount / refreshRate, 1 / targetFrameRate) when VSync
// is on, and 1 / targetFrameRate otherwise. A value <= 0 means no limit. So a target above the
// monitor's refresh rate also needs vSyncCount = 0.
class unity_frame_control
{
public:
	// Finds the variables by signature in a loaded UnityPlayer.dll.
	// The error is reported back to the launcher as-is.
	static std::expected<unity_frame_control, shared_state::status> locate(HMODULE unity_player);

	void set_target_frame_rate(int32_t fps) const;

	// While disabled, keeps vSyncCount = 0 on the active quality level, and the sync interval the
	// graphics device presents with at 0 too. The values they had are remembered and put back once
	// VSync is no longer disabled. Each part that couldn't be located is skipped.
	void set_vsync_disabled(bool disabled);

private:
	static constexpr int32_t max_quality_levels = 32;

	struct vsync_slot
	{
		int32_t* vsync_count;
		int32_t level;
	};

	// QualitySettings* -> levels[current].vSyncCount. The offsets come from the code that reads it.
	struct vsync_path
	{
		uint8_t** quality_settings = nullptr;
		uint8_t current_level_offset = 0;
		uint8_t levels_offset = 0;
		uint32_t level_stride = 0;
		uint32_t vsync_count_offset = 0;

		std::optional<vsync_slot> resolve() const;
	};

	// Setting vSyncCount through Unity also hands it to the graphics device, which keeps its own copy
	// and presents with that one. This is where the device keeps it: [*device_state + offset].
	struct device_vsync_path
	{
		uint8_t** device_state = nullptr;
		uint32_t sync_interval_offset = 0;

		int32_t* resolve() const;
	};

	int32_t* target_frame_rate_ = nullptr;
	vsync_path vsync_{};
	device_vsync_path device_vsync_{};
	std::array<std::optional<int32_t>, max_quality_levels> saved_vsync_counts_{};
	std::optional<int32_t> saved_sync_interval_;
};
