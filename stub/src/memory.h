#pragma once
#include <Windows.h>
#include <cstdint>
#include <span>
#include <string_view>
#include <vector>

namespace memory
{
	// The bytes of one PE section of a loaded module, or an empty span if it has none by that name.
	std::span<uint8_t> section(HMODULE module, std::string_view name);

	// The value of type T stored at `at`, which need not be aligned.
	template <typename T>
	T read(const uint8_t* at)
	{
		return *reinterpret_cast<const T*>(at);
	}

	// Resolves a RIP-relative operand: the 32-bit displacement at `instruction + disp_offset`
	// is relative to the end of the instruction, `instruction + length`.
	template <typename T>
	T* resolve_relative(const uint8_t* instruction, size_t disp_offset, size_t length)
	{
		const auto disp = read<int32_t>(instruction + disp_offset);
		return reinterpret_cast<T*>(const_cast<uint8_t*>(instruction) + length + disp);
	}

	bool is_readable(const void* address, size_t size);
	bool is_writable(const void* address, size_t size);

	// A byte signature in IDA style, e.g. "48 8B 05 ? ? ? ? C3", where ? matches any byte.
	class pattern
	{
	public:
		explicit pattern(std::string_view signature);

		// The address of the first match, or nullptr.
		uint8_t* find_in(std::span<uint8_t> haystack) const;

	private:
		std::vector<int16_t> bytes_; // -1 is a wildcard
	};
}
