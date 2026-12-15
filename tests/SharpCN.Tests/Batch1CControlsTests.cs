using System.Windows;
using SharpCN.Controls;

namespace SharpCN.Tests;

public sealed class Batch1CControlsTests
{
    [Fact]
    public void Select_FindTypeaheadMatch_FindsCaseInsensitiveWithWrap()
    {
        string[] labels = ["Apple", "Banana", "Blueberry", "Cherry"];

        Assert.Equal(1, Select.FindTypeaheadMatch(labels, "ba", 0));
        Assert.Equal(2, Select.FindTypeaheadMatch(labels, "b", 2));
        Assert.Equal(0, Select.FindTypeaheadMatch(labels, "ap", 2));
        Assert.Equal(-1, Select.FindTypeaheadMatch(labels, "xyz", 0));
    }

    [Fact]
    public void Avatar_ResolveDiameterAndCornerRadius_MatchesPresets()
    {
        Assert.Equal(24, Avatar.ResolveDiameter(AvatarSize.Xs));
        Assert.Equal(32, Avatar.ResolveDiameter(AvatarSize.Sm));
        Assert.Equal(40, Avatar.ResolveDiameter(AvatarSize.Default));
        Assert.Equal(48, Avatar.ResolveDiameter(AvatarSize.Lg));
        Assert.Equal(64, Avatar.ResolveDiameter(AvatarSize.Xl));

        Assert.Equal(new CornerRadius(20), Avatar.ResolveCornerRadius(AvatarShape.Circle, 40));
        Assert.Equal(new CornerRadius(8), Avatar.ResolveCornerRadius(AvatarShape.Rounded, 40));
    }

    [Fact]
    public void Select_SelectedValue_SyncsBidirectionally()
    {
        RunSta(() =>
        {
            var item1 = new SelectItem { Value = "id", Content = "Indonesia (WIB)" };
            var item2 = new SelectItem { Value = "jp", Content = "Japan (JST)" };
            var select = new Select { SelectedValue = "jp" };
            select.Items.Add(item1);
            select.Items.Add(item2);

            select.SelectedValue = "id";
            Assert.Equal("Indonesia (WIB)", select.SelectedText);
            Assert.True(item1.IsSelected);
            Assert.False(item2.IsSelected);
        });
    }

    [Fact]
    public void Avatar_FallbackVisibleWhenSourceIsNull()
    {
        RunSta(() =>
        {
            var avatar = new Avatar { Fallback = "CN", Size = AvatarSize.Lg, Shape = AvatarShape.Rounded };
            Assert.False(avatar.IsImageLoaded);
            Assert.Equal(48, avatar.Diameter);
            Assert.Equal(new CornerRadius(9.6), avatar.ResolvedCornerRadius);
        });
    }

    private static void RunSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
        }
    }
}
