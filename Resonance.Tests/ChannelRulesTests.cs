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

    [Theory]
    [InlineData(0, 1)]
    [InlineData(239, 1)]
    [InlineData(240, 2)]
    [InlineData(256, 2)] // fenêtre Windows à sa taille de lancement
    [InlineData(359, 2)]
    [InlineData(360, 3)]
    [InlineData(1200, 3)]
    public void ChannelRules_EffectPadColumns_FollowTheWidth(double availableWidth, int expected) =>
        Assert.Equal(expected, ChannelRules.EffectPadColumns(availableWidth));
}
