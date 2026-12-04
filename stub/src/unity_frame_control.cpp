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

	// The graphics device's VSync setter, storing the sync interval it presents with:
	//  0: mov ebx, edx                     2: mov rcx, rax       5: mov r8, [rax]
	//  8: call [r8 + 38h]                 12: mov rax, [device_state]
	// 19: mov [rax + sync_interval], ebx
	constexpr auto device_vsync_writer =
		"8B DA 48 8B C8 4C 8B 00 41 FF 50 38 48 8B 05 ? ? ? ? 89 98 ? ? ? ?";

	namespace device_vsync_operand
	{
		constexpr size_t device_state_instruction = 12; // the 7-byte mov
		constexpr size_t device_state_disp = 3;
		constexpr size_t device_state_length = 7;
		constexpr size_t sync_interval_at = 21;         // disp32 of the mov at 19
	}

	// Keeps value at 0 while disabled, remembering what it was so it can be put back afterwards.
	void keep_zero(int32_t& value, std::optional<int32_t>& saved, bool disabled)
	{
		if (disabled)
		{
			// Also catches the game turning VSync back on itself: that becomes the value to restore.
			if (value != 0)
			{
				saved = value;
				value = 0;
			}
		}
		else if (saved)
		{
			// Leave it alone if the game has set its own value since.
			if (value == 0)
				value = *saved;
			saved.reset();
		}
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

	// Optional as well: without it VSync stays on wherever the game has set it through Unity.
	if (const auto match = memory::pattern(device_vsync_writer).find_in(code))
	{
		using namespace device_vsync_operand;
		control.device_vsync_ = {
			.device_state = memory::resolve_relative<uint8_t*>(match + device_state_instruction, device_state_disp, device_state_length),
			.sync_interval_offset = memory::read<uint32_t>(match + sync_interval_at),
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
	if (const auto slot = vsync_.resolve())
		keep_zero(*slot->vsync_count, saved_vsync_counts_[slot->level], disabled);

	if (const auto sync_interval = device_vsync_.resolve())
		keep_zero(*sync_interval, saved_sync_interval_, disabled);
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

// The device state only exists once the graphics device is up, and goes away with it.
int32_t* unity_frame_control::device_vsync_path::resolve() const
{
	if (!device_state || !memory::is_readable(device_state, sizeof(void*)))
		return nullptr;

	const auto state = *device_state;
	if (!state)
		return nullptr;

	const auto sync_interval = reinterpret_cast<int32_t*>(state + sync_interval_offset);
	return memory::is_writable(sync_interval, sizeof(int32_t)) ? sync_interval : nullptr;
}
