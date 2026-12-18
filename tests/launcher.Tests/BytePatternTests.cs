using PetitFpsUnlocker.Game;

namespace PetitFpsUnlocker.Tests;

public class BytePatternTests
{
    [Fact]
    public void FindsAMatchAtTheStart() =>
        Assert.Equal(0, new BytePattern("48 8B 05").FindIn([0x48, 0x8B, 0x05, 0xC3]));

    [Fact]
    public void WildcardsMatchAnyByte() =>
        Assert.Equal(1, new BytePattern("E8 ? ? C3").FindIn([0x90, 0xE8, 0x12, 0x34, 0xC3]));

    [Fact]
    public void FindsAPatternThatStartsWithWildcards() =>
        Assert.Equal(2, new BytePattern("? ? AA BB").FindIn([0x00, 0x00, 0x01, 0x02, 0xAA, 0xBB]));

    [Fact]
    public void ReturnsTheFirstOfSeveralMatches() =>
        Assert.Equal(1, new BytePattern("AA ? CC").FindIn([0x00, 0xAA, 0x01, 0xCC, 0xAA, 0x02, 0xCC]));

    [Fact]
    public void SkipsAnAnchorWhoseOtherBytesDiffer() =>
        Assert.Equal(4, new BytePattern("AA BB ? DD").FindIn([0xAA, 0xBB, 0x00, 0xEE, 0xAA, 0xBB, 0x00, 0xDD]));

    [Fact]
    public void ReturnsMinusOneWithoutAMatch() =>
        Assert.Equal(-1, new BytePattern("AA BB").FindIn([0xAA, 0x00, 0xBB]));

    [Fact]
    public void ReturnsMinusOneForAMatchCutOffByTheEnd() =>
        Assert.Equal(-1, new BytePattern("AA BB ? ?").FindIn([0x00, 0xAA, 0xBB, 0x01]));
}
