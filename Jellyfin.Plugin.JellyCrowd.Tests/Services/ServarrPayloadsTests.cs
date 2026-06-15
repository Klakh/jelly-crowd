using System.Text.Json.Nodes;
using Jellyfin.Plugin.JellyCrowd.Services;
using Xunit;

namespace Jellyfin.Plugin.JellyCrowd.Tests.Services;

/// <summary>
/// Tests for <see cref="ServarrPayloads"/>.
/// </summary>
public class ServarrPayloadsTests
{
  [Fact]
  public void BuildMovieAdd_SetsRootFolderProfileMonitorAndSearch()
  {
    var lookup = new JsonObject { ["title"] = "Dune", ["tmdbId"] = 438631, ["year"] = 2021 };

    var body = ServarrPayloads.BuildMovieAdd(lookup, "/data/media/mov", 4, true, true);

    Assert.Equal("/data/media/mov", (string?)body["rootFolderPath"]);
    Assert.Equal(4, (int)body["qualityProfileId"]!);
    Assert.True((bool)body["monitored"]!);
    Assert.True((bool)body["addOptions"]!["searchForMovie"]!);
    // Preserves the original lookup fields.
    Assert.Equal("Dune", (string?)body["title"]);
  }

  [Fact]
  public void BuildSeriesAdd_WholeShow_MonitorsAllSeasons()
  {
    var lookup = BuildSeriesLookup();

    var body = ServarrPayloads.BuildSeriesAdd(lookup, "/data/media/tv", 5, true, true, null);

    Assert.Equal("/data/media/tv", (string?)body["rootFolderPath"]);
    Assert.Equal(5, (int)body["qualityProfileId"]!);
    Assert.True((bool)body["addOptions"]!["searchForMissingEpisodes"]!);

    var seasons = body["seasons"]!.AsArray();
    foreach (var season in seasons)
    {
      Assert.True((bool)season!["monitored"]!);
    }
  }

  [Fact]
  public void BuildSeriesAdd_SingleSeason_MonitorsOnlyThatSeason()
  {
    var lookup = BuildSeriesLookup();

    var body = ServarrPayloads.BuildSeriesAdd(lookup, "/data/media/tv", 5, true, true, 2);

    var seasons = body["seasons"]!.AsArray();
    foreach (var season in seasons)
    {
      var number = (int)season!["seasonNumber"]!;
      Assert.Equal(number == 2, (bool)season["monitored"]!);
    }
  }

  private static JsonObject BuildSeriesLookup()
    => new()
    {
      ["title"] = "Breaking Bad",
      ["tvdbId"] = 81189,
      ["seasons"] = new JsonArray
      {
        new JsonObject { ["seasonNumber"] = 1, ["monitored"] = false },
        new JsonObject { ["seasonNumber"] = 2, ["monitored"] = false },
        new JsonObject { ["seasonNumber"] = 3, ["monitored"] = false }
      }
    };
}
