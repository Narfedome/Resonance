using Resonance.Features.AudioMixer;

namespace Resonance.Tests;

public class SceneNavigatorTests
{
    [Fact]
    public void Next_InsideTheChapter_GoesToTheNextScene() =>
        Assert.Equal(new SceneTarget(0, 1), SceneNavigator.Target(0, 3, new(null, null), SceneMove.Next));

    [Fact]
    public void Previous_InsideTheChapter_GoesToThePreviousScene() =>
        Assert.Equal(new SceneTarget(0, 1), SceneNavigator.Target(2, 3, new(null, null), SceneMove.Previous));

    [Fact]
    public void Next_OnTheLastScene_GoesToTheFirstSceneOfTheNextChapter() =>
        Assert.Equal(new SceneTarget(1, 0), SceneNavigator.Target(2, 3, new(null, 4), SceneMove.Next));

    [Fact]
    public void Previous_OnTheFirstScene_GoesToTheLastSceneOfThePreviousChapter() =>
        Assert.Equal(new SceneTarget(-1, 4), SceneNavigator.Target(0, 3, new(5, null), SceneMove.Previous));

    [Fact]
    public void Next_WhenTheNextChapterIsEmpty_GoesNowhere() =>
        Assert.Null(SceneNavigator.Target(2, 3, new(null, 0), SceneMove.Next));

    [Fact]
    public void Previous_WithoutAPreviousChapter_GoesNowhere()
    {
        Assert.Null(SceneNavigator.Target(0, 3, new(null, 2), SceneMove.Previous));
        Assert.Null(SceneNavigator.Target(0, 3, new(0, 2), SceneMove.Previous));
    }

    [Fact]
    public void EmptyChapter_FallsThroughToTheNeighbourChapter()
    {
        Assert.Equal(new SceneTarget(1, 0), SceneNavigator.Target(0, 0, new(null, 2), SceneMove.Next));
        Assert.Null(SceneNavigator.Target(0, 0, new(null, 2), SceneMove.Previous));
        Assert.Equal(new SceneTarget(-1, 2), SceneNavigator.Target(0, 0, new(3, null), SceneMove.Previous));
    }

    [Fact]
    public void NoSelectedScene_NextGoesToTheFirstScene_PreviousToThePreviousChapter()
    {
        Assert.Equal(new SceneTarget(0, 0), SceneNavigator.Target(-1, 3, new(2, null), SceneMove.Next));
        Assert.Equal(new SceneTarget(-1, 1), SceneNavigator.Target(-1, 3, new(2, null), SceneMove.Previous));
    }
}
