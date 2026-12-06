using Resonance.Features.Campaigns;

namespace Resonance.Tests;

public class CampaignRulesTests
{
    [Theory]
    [InlineData(null, CampaignLevel.Campaign)]
    [InlineData(CampaignLevel.Campaign, CampaignLevel.Chapter)]
    [InlineData(CampaignLevel.Chapter, CampaignLevel.Scene)]
    [InlineData(CampaignLevel.Scene, CampaignLevel.Scene)]
    public void DefaultCreateLevel_FollowsTheSelectedRow(CampaignLevel? selected, CampaignLevel expected) =>
        Assert.Equal(expected, CampaignRules.DefaultCreateLevel(selected));

    [Fact]
    public void CleanName_TrimsAndCapitalizes()
    {
        Assert.Equal("Dragon rouge", CampaignRules.CleanName("  dragon rouge "));
        Assert.Equal("A", CampaignRules.CleanName("a"));
        Assert.Equal("Éclipse", CampaignRules.CleanName("Éclipse"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CleanName_Blank_IsNull(string? raw) =>
        Assert.Null(CampaignRules.CleanName(raw));

    [Fact]
    public void CanReorder_OnlyBetweenSiblings()
    {
        var chapter1OfCampaign1 = new TreeItemKey(CampaignLevel.Chapter, 1, 1);
        var chapter2OfCampaign1 = new TreeItemKey(CampaignLevel.Chapter, 2, 1);
        var chapter3OfCampaign2 = new TreeItemKey(CampaignLevel.Chapter, 3, 2);
        var sceneOfChapter1 = new TreeItemKey(CampaignLevel.Scene, 4, 1);

        Assert.True(CampaignRules.CanReorder(chapter1OfCampaign1, chapter2OfCampaign1));
        Assert.False(CampaignRules.CanReorder(chapter1OfCampaign1, chapter3OfCampaign2));
        Assert.False(CampaignRules.CanReorder(chapter1OfCampaign1, sceneOfChapter1));
        Assert.False(CampaignRules.CanReorder(chapter1OfCampaign1, chapter1OfCampaign1));
        Assert.True(CampaignRules.CanReorder(
            new TreeItemKey(CampaignLevel.Campaign, 1, 0),
            new TreeItemKey(CampaignLevel.Campaign, 2, 0)));
    }
}
