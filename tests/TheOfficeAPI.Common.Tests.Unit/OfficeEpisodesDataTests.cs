using System.Globalization;
using TheOfficeAPI.Common.Data;

namespace TheOfficeAPI.Common.Tests.Unit;

/// <summary>
/// Controllers validate ranges by count, so seasons and episodes must be numbered without gaps.
/// </summary>
public class OfficeEpisodesDataTests
{
    [Fact]
    public void Seasons_AreNumberedFromOneWithoutGaps()
    {
        var seasons = OfficeEpisodesData.Episodes.Select(e => e.Season).Distinct();

        Assert.Equal(Enumerable.Range(1, 9).Cast<int?>(), seasons);
    }

    [Fact]
    public void Episodes_AreNumberedFromOneWithoutGapsInEachSeason()
    {
        Assert.All(OfficeEpisodesData.Episodes.GroupBy(e => e.Season), season =>
            Assert.Equal(Enumerable.Range(1, season.Count()).Cast<int?>(), season.Select(e => e.EpisodeNumber)));
    }

    [Fact]
    public void Episodes_HaveTitleAndIsoReleaseDate()
    {
        Assert.All(OfficeEpisodesData.Episodes, episode =>
        {
            Assert.False(string.IsNullOrWhiteSpace(episode.Title));
            Assert.True(DateOnly.TryParseExact(
                episode.ReleasedDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _));
        });
    }
}
