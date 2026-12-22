using TaskKeep.Core.Map;

namespace TaskKeep.Core.Tests.Map;

public class TownMapTests
{
    [Fact]
    public void Default_map_is_8_by_8()
    {
        var map = TownMap.CreateDefault();

        Assert.Equal(8, map.Size);
        Assert.Equal(64, map.AllPositions().Count());
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(7, 7)]
    [InlineData(3, 5)]
    public void Positions_on_the_map_are_inside(int x, int y)
    {
        var map = TownMap.CreateDefault();

        Assert.True(map.IsInside(new GridPosition(x, y)));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(8, 0)]
    [InlineData(0, 8)]
    public void Positions_off_the_map_are_not_inside(int x, int y)
    {
        var map = TownMap.CreateDefault();

        Assert.False(map.IsInside(new GridPosition(x, y)));
        Assert.False(map.IsBuildableGround(new GridPosition(x, y)));
    }

    [Fact]
    public void Pond_is_water_and_not_buildable()
    {
        var map = TownMap.CreateDefault();
        var pond = new GridPosition(0, 7);

        Assert.Equal(Terrain.Water, map.TerrainAt(pond));
        Assert.False(map.IsBuildableGround(pond));
    }

    [Fact]
    public void Grass_is_buildable()
    {
        var map = TownMap.CreateDefault();

        Assert.True(map.IsBuildableGround(new GridPosition(3, 3)));
    }

    [Fact]
    public void Asking_for_terrain_off_the_map_throws()
    {
        var map = TownMap.CreateDefault();

        Assert.Throws<ArgumentOutOfRangeException>(() => map.TerrainAt(new GridPosition(9, 9)));
    }

    [Fact]
    public void Same_coordinates_are_the_same_position()
    {
        Assert.Equal(new GridPosition(2, 3), new GridPosition(2, 3));
    }
}