#include "memory.h"
#include <algorithm>
#include <charconv>

std::span<uint8_t> memory::section(HMODULE module, std::string_view name)
{
	const auto base = reinterpret_cast<uint8_t*>(module);
	const auto dos = reinterpret_cast<const IMAGE_DOS_HEADER*>(base);
	const auto nt = reinterpret_cast<const IMAGE_NT_HEADERS*>(base + dos->e_lfanew);

	for (const auto& header : std::span(IMAGE_FIRST_SECTION(nt), nt->FileHeader.NumberOfSections))
	{
		const auto raw_name = reinterpret_cast<const char*>(header.Name);
		if (std::string_view(raw_name, strnlen(raw_name, IMAGE_SIZEOF_SHORT_NAME)) == name)
			return { base + header.VirtualAddress, header.Misc.VirtualSize };
	}

	return {};
}

namespace
{
	bool has_access(const void* address, size_t size, DWORD allowed)
	{
		MEMORY_BASIC_INFORMATION info{};
		if (!VirtualQuery(address, &info, sizeof(info)) || info.State != MEM_COMMIT)
			return false;

		if ((info.Protect & (PAGE_GUARD | PAGE_NOACCESS)) || !(info.Protect & allowed))
			return false;

		const auto region_end = static_cast<const uint8_t*>(info.BaseAddress) + info.RegionSize;
		return static_cast<const uint8_t*>(address) + size <= region_end;
	}
}

bool memory::is_readable(const void* address, size_t size)
{
	return has_access(address, size, PAGE_READONLY | PAGE_READWRITE | PAGE_WRITECOPY |
		PAGE_EXECUTE_READ | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY);
}

bool memory::is_writable(const void* address, size_t size)
{
	return has_access(address, size, PAGE_READWRITE | PAGE_WRITECOPY |
		PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY);
}

memory::pattern::pattern(std::string_view signature)
{
	for (size_t pos = 0; pos < signature.size();)
	{
		const auto end = std::min(signature.find(' ', pos), signature.size());
		if (const auto token = signature.substr(pos, end - pos); !token.empty())
		{
			// Anything that isn't a hex byte ("?", "??") is a wildcard.
			uint8_t value = 0;
			const bool is_byte = std::from_chars(token.data(), token.data() + token.size(), value, 16).ec == std::errc{};
			bytes_.push_back(is_byte ? value : int16_t{ -1 });
		}
		pos = end + 1;
	}
}

uint8_t* memory::pattern::find_in(std::span<uint8_t> haystack) const
{
	const auto matches = [](uint8_t actual, int16_t expected) { return expected < 0 || actual == expected; };
	const auto it = std::search(haystack.begin(), haystack.end(), bytes_.begin(), bytes_.end(), matches);
	return it == haystack.end() ? nullptr : std::to_address(it);
}
