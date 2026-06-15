using Jellyfin.Plugin.JellyCrowd.Services;
using Xunit;

namespace Jellyfin.Plugin.JellyCrowd.Tests.Services;

/// <summary>
/// Tests for <see cref="ServarrEndpoints"/>.
/// </summary>
public class ServarrEndpointsTests
{
  [Fact]
  public void MovieLookup_BuildsTmdbLookupUrl()
  {
    var uri = ServarrEndpoints.MovieLookup("http://radarr:7878", 603);

    Assert.Equal("http://radarr:7878/api/v3/movie/lookup/tmdb?tmdbId=603", uri.ToString());
  }

  [Fact]
  public void AddMovie_BuildsMovieUrl()
  {
    var uri = ServarrEndpoints.AddMovie("http://radarr:7878");

    Assert.Equal("http://radarr:7878/api/v3/movie", uri.ToString());
  }

  [Fact]
  public void SeriesLookup_BuildsTmdbTermUrl()
  {
    var uri = ServarrEndpoints.SeriesLookup("http://sonarr:8989", 1396);

    Assert.Equal("http://sonarr:8989/api/v3/series/lookup?term=tmdb:1396", uri.ToString());
  }

  [Fact]
  public void AddSeries_BuildsSeriesUrl()
  {
    var uri = ServarrEndpoints.AddSeries("http://sonarr:8989");

    Assert.Equal("http://sonarr:8989/api/v3/series", uri.ToString());
  }

  [Fact]
  public void TrailingSlashInBaseUrl_IsNormalized()
  {
    var uri = ServarrEndpoints.AddMovie("http://radarr:7878/");

    Assert.Equal("http://radarr:7878/api/v3/movie", uri.ToString());
  }
}
