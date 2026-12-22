using TaskKeep.Core.Kingdom;

namespace TaskKeep.Core.Tests.Kingdom;

public class RulerTests
{
    [Theory]
    [InlineData(RulerTitle.King, "Misi", "King Misi")]
    [InlineData(RulerTitle.Queen, "Aura", "Queen Aura")]
    [InlineData(RulerTitle.Monarch, "Alex", "Monarch Alex")]
    public void DisplayName_CombinesTitleAndName(RulerTitle title, string name, string expected)
    {
        var ruler = new Ruler(name, title);

        Assert.Equal(expected, ruler.DisplayName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NewRuler_WithEmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Ruler(name, RulerTitle.King));
    }
}