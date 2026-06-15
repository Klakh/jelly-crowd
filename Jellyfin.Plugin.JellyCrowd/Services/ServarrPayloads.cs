using System;
using System.Text.Json.Nodes;

namespace Jellyfin.Plugin.JellyCrowd.Services;

/// <summary>
/// Pure builders that turn a Radarr/Sonarr lookup result into the body for the corresponding "add"
/// request, by enriching the looked-up object with the configured root folder, quality profile and
/// monitoring options. Operating on the lookup object preserves backend-required fields
/// (titleSlug, images, year, tvdbId, ...). Network-free and unit tested.
/// </summary>
public static class ServarrPayloads
{
  /// <summary>
  /// Builds the Radarr "add movie" body from a movie lookup object.
  /// </summary>
  /// <param name="lookup">The movie object returned by Radarr's lookup endpoint.</param>
  /// <param name="rootFolderPath">The Radarr root folder the movie should live in.</param>
  /// <param name="qualityProfileId">The Radarr quality profile id.</param>
  /// <param name="monitored">Whether the movie should be monitored.</param>
  /// <param name="search">Whether Radarr should search for the movie immediately after adding.</param>
  /// <returns>The same object, enriched and ready to POST.</returns>
  public static JsonObject BuildMovieAdd(JsonObject lookup, string rootFolderPath, int qualityProfileId, bool monitored, bool search)
  {
    ArgumentNullException.ThrowIfNull(lookup);

    lookup["qualityProfileId"] = qualityProfileId;
    lookup["rootFolderPath"] = rootFolderPath;
    lookup["monitored"] = monitored;
    lookup["addOptions"] = new JsonObject
    {
      ["searchForMovie"] = search
    };
    return lookup;
  }

  /// <summary>
  /// Builds the Sonarr "add series" body from a series lookup object. When <paramref name="season"/>
  /// is set, only that season is monitored; otherwise all seasons are monitored.
  /// </summary>
  /// <param name="lookup">The series object returned by Sonarr's lookup endpoint.</param>
  /// <param name="rootFolderPath">The Sonarr root folder the series should live in.</param>
  /// <param name="qualityProfileId">The Sonarr quality profile id.</param>
  /// <param name="monitored">Whether the series should be monitored.</param>
  /// <param name="search">Whether Sonarr should search for missing episodes after adding.</param>
  /// <param name="season">The single season to monitor, or null to monitor all seasons.</param>
  /// <returns>The same object, enriched and ready to POST.</returns>
  public static JsonObject BuildSeriesAdd(JsonObject lookup, string rootFolderPath, int qualityProfileId, bool monitored, bool search, int? season)
  {
    ArgumentNullException.ThrowIfNull(lookup);

    lookup["qualityProfileId"] = qualityProfileId;
    lookup["rootFolderPath"] = rootFolderPath;
    lookup["monitored"] = monitored;
    lookup["addOptions"] = new JsonObject
    {
      ["searchForMissingEpisodes"] = search
    };

    if (lookup["seasons"] is JsonArray seasons)
    {
      foreach (var node in seasons)
      {
        if (node is not JsonObject seasonObject)
        {
          continue;
        }

        var number = seasonObject["seasonNumber"]?.GetValue<int>();
        seasonObject["monitored"] = !season.HasValue || number == season.Value;
      }
    }

    return lookup;
  }
}
