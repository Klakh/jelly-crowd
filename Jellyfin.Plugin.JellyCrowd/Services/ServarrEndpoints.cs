using System;
using System.Globalization;

namespace Jellyfin.Plugin.JellyCrowd.Services;

/// <summary>
/// Pure builders for the Radarr/Sonarr v3 REST endpoints used by the download client. Network-free
/// so they can be unit tested independently of HTTP.
/// </summary>
public static class ServarrEndpoints
{
  /// <summary>
  /// Builds the Radarr movie lookup URL (returns a single movie object for the given TMDB id).
  /// </summary>
  /// <param name="baseUrl">The Radarr base URL (e.g. <c>http://radarr:7878</c>).</param>
  /// <param name="tmdbId">The TMDB identifier.</param>
  /// <returns>The lookup URL.</returns>
  public static Uri MovieLookup(string baseUrl, int tmdbId)
    => new(string.Format(CultureInfo.InvariantCulture, "{0}/api/v3/movie/lookup/tmdb?tmdbId={1}", Normalize(baseUrl), tmdbId));

  /// <summary>
  /// Builds the Radarr "add movie" URL.
  /// </summary>
  /// <param name="baseUrl">The Radarr base URL.</param>
  /// <returns>The add-movie URL.</returns>
  public static Uri AddMovie(string baseUrl)
    => new(string.Format(CultureInfo.InvariantCulture, "{0}/api/v3/movie", Normalize(baseUrl)));

  /// <summary>
  /// Builds the Sonarr series lookup URL (returns an array of candidates for the given TMDB id).
  /// </summary>
  /// <param name="baseUrl">The Sonarr base URL (e.g. <c>http://sonarr:8989</c>).</param>
  /// <param name="tmdbId">The TMDB identifier.</param>
  /// <returns>The lookup URL.</returns>
  public static Uri SeriesLookup(string baseUrl, int tmdbId)
    => new(string.Format(CultureInfo.InvariantCulture, "{0}/api/v3/series/lookup?term=tmdb:{1}", Normalize(baseUrl), tmdbId));

  /// <summary>
  /// Builds the Sonarr "add series" URL.
  /// </summary>
  /// <param name="baseUrl">The Sonarr base URL.</param>
  /// <returns>The add-series URL.</returns>
  public static Uri AddSeries(string baseUrl)
    => new(string.Format(CultureInfo.InvariantCulture, "{0}/api/v3/series", Normalize(baseUrl)));

  private static string Normalize(string baseUrl)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
    return baseUrl.TrimEnd('/');
  }
}
