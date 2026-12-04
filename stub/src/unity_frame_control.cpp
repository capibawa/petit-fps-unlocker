#include "unity_frame_control.h"
#include <algorithm>
#include <array>
#include "memory.h"

namespace
{
	// An instruction that reads `targetFrameRate` with a RIP-relative operand.
	struct rip_reference
	{
		const char* signature;
		size_t instruction_offset; // where the instruction starts inside the match
		size_t disp_offset;        // displacement position inside the instruction
		size_t length;             // instruction length
	};

	// Both are in the frame limiter, right after the call that turns vSyncCount into a frame time:
	//   call <vsync_frame_time>; movaps xmm1, xmm0; movd xmm0, [targetFrameRate]; cvtdq2ps xmm0, xmm0
	//   call <vsync_frame_time>; movd xmm2, [targetFrameRate]; xorps xmm1, xmm1; cvtdq2ps xmm2, xmm2
	constexpr std::array target_frame_rate_readers{
		rip_reference{ "E8 ? ? ? ? 0F 28 C8 66 0F 6E 05 ? ? ? ? 0F 5B C0", 8, 4, 8 },
		rip_reference{ "E8 ? ? ? ? 66 0F 6E 15 ? ? ? ? 0F 57 C9 0F 5B D2", 5, 4, 8 },
	};

	//  0: mov rdx, [QualitySettings]       7: test rdx, rdx      10: je ...
	// 12: movsxd rax, [rdx + current]     16: imul rcx, rax, stride
	// 23: mov rax, [rdx + levels]         27: mov reg, [rcx + rax + vSyncCount]
	constexpr auto vsync_reader =
		"48 8B 15 ? ? ? ? 48 85 D2 74 ? 48 63 42 ? 48 69 C8 ? ? ? ? 48 8B 42 ? 8B ? 01 ? ? ? ?";

	// Byte positions of each operand inside a vsync_reader match.
	namespace vsync_operand
	{
		constexpr size_t quality_settings_at = 3;     // disp32 of the 7-byte mov at 0
		constexpr size_t quality_settings_length = 7;
		constexpr size_t current_level_at = 15;       // disp8 of the movsxd at 12
		constexpr size_t level_stride_at = 19;        // imm32 of the imul at 16
		constexpr size_t levels_at = 26;              // disp8 of the mov at 23
		constexpr size_t vsync_count_at = 30;         // disp32 of the mov at 27
	}
}

std::expected<unity_frame_control, shared_state::status> unity_frame_control::locate(HMODULE unity_player)
{
	const auto code = memory::section(unity_player, ".text");

	unity_frame_control control;
	for (const auto& reader : target_frame_rate_readers)
	{
		if (const auto match = memory::pattern(reader.signature).find_in(code))
		{
			control.target_frame_rate_ = memory::resolve_relative<int32_t>(match + reader.instruction_offset, reader.disp_offset, reader.length);
			break;
		}
	}

	if (!control.target_frame_rate_)
		return std::unexpected(shared_state::status::pattern_outdated);

	if (!memory::is_writable(control.target_frame_rate_, sizeof(int32_t)))
		return std::unexpected(shared_state::status::not_writable);

	// Optional: without it "Disable VSync" does nothing, but the frame rate cap still works.
	if (const auto match = memory::pattern(vsync_reader).find_in(code))
	{
		using namespace vsync_operand;
		control.vsync_ = {
			.quality_settings = memory::resolve_relative<uint8_t*>(match, quality_settings_at, quality_settings_length),
			.current_level_offset = match[current_level_at],
			.levels_offset = match[levels_at],
			.level_stride = memory::read<uint32_t>(match + level_stride_at),
			.vsync_count_offset = memory::read<uint32_t>(match + vsync_count_at),
		};
	}

	return control;
}

void unity_frame_control::set_target_frame_rate(int32_t fps) const
{
	*target_frame_rate_ = fps;
}

void unity_frame_control::set_vsync_disabled(bool disabled)
{
	const auto slot = vsync_.resolve();
	if (!slot)
		return;

	auto& count = *slot->vsync_count;
	auto& saved = saved_vsync_counts_[slot->level];
	if (disabled)
	{
		// Also catches the game turning VSync back on itself: that becomes the value to restore.
		if (count != 0)
		{
			saved = count;
			count = 0;
		}
	}
	else if (saved)
	{
		// Leave it alone if the game has set its own value since.
		if (count == 0)
			count = *saved;
		saved.reset();
	}
}

// Quality settings are heap objects that can be rebuilt at runtime, so walk the chain every time.
std::optional<unity_frame_control::vsync_slot> unity_frame_control::vsync_path::resolve() const
{
	if (!quality_settings || !memory::is_readable(quality_settings, sizeof(void*)))
		return std::nullopt;

	// Both fields read below must be readable, whichever of them comes later in the object.
	const auto settings = *quality_settings;
	const auto fields_end = std::max<size_t>(current_level_offset + sizeof(int32_t), levels_offset + sizeof(void*));
	if (!settings || !memory::is_readable(settings, fields_end))
		return std::nullopt;

	const auto current = *reinterpret_cast<const int32_t*>(settings + current_level_offset);
	const auto levels = *reinterpret_cast<uint8_t* const*>(settings + levels_offset);
	if (current < 0 || current >= max_quality_levels || !levels)
		return std::nullopt;

	const auto vsync_count = reinterpret_cast<int32_t*>(levels + current * level_stride + vsync_count_offset);
	if (!memory::is_writable(vsync_count, sizeof(int32_t)))
		return std::nullopt;
	return vsync_slot{ vsync_count, current };
}
