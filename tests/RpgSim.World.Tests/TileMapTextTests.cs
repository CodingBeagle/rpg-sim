namespace RpgSim.World.Tests;

public sealed class TileMapTextTests
{
    [Fact]
    public void Each_character_becomes_one_tile_read_row_by_row()
    {
        var map = TileMapText.Parse(".T,\n:~^");

        Assert.Equal(3, map.Width);
        Assert.Equal(2, map.Height);
        Assert.Equal(Terrain.Grass, map[0, 0]);
        Assert.Equal(Terrain.Trees, map[1, 0]);
        Assert.Equal(Terrain.Dirt, map[2, 0]);
        Assert.Equal(Terrain.Sand, map[0, 1]);
        Assert.Equal(Terrain.ShallowWater, map[1, 1]);
        Assert.Equal(Terrain.Rock, map[2, 1]);
    }

    [Theory]
    [InlineData("..\n~~\n")]
    [InlineData("..\r\n~~\r\n")]
    [InlineData("..\r\n~~")]
    public void Windows_line_endings_and_a_final_newline_are_accepted(string text)
    {
        var map = TileMapText.Parse(text);

        Assert.Equal(2, map.Width);
        Assert.Equal(2, map.Height);
        Assert.Equal(Terrain.ShallowWater, map[1, 1]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    public void Empty_text_is_rejected(string text)
    {
        Assert.Throws<FormatException>(() => TileMapText.Parse(text));
    }

    [Fact]
    public void Rows_of_different_lengths_are_rejected()
    {
        var error = Assert.Throws<FormatException>(() => TileMapText.Parse("...\n..\n..."));

        Assert.Contains("Line 2", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_characters_are_rejected_with_their_position()
    {
        var error = Assert.Throws<FormatException>(() => TileMapText.Parse("..\n.X"));

        Assert.Contains("Line 2, column 2", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Formatting_writes_every_terrain_so_parsing_reads_it_back()
    {
        var terrains = Enum.GetValues<Terrain>();
        var map = new TileMap(terrains.Length, 1);
        for (int x = 0; x < terrains.Length; x++)
        {
            map[x, 0] = terrains[x];
        }

        var readBack = TileMapText.Parse(TileMapText.Format(map));

        Assert.Equal(terrains, Enumerable.Range(0, terrains.Length).Select(x => readBack[x, 0]));
    }
}
