using Resonance.Features.AudioMixer;

namespace Resonance.Tests;

public class ChannelRulesTests
{
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public void ChannelRules_CanReorder_OnlyWithinAFamily(bool draggedIsOneShot, bool targetIsOneShot, bool expected) =>
        Assert.Equal(expected, ChannelRules.CanReorder(draggedIsOneShot, targetIsOneShot));
}
