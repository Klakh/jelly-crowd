using System;

namespace Jellyfin.Plugin.JellyCrowd.Models;

/// <summary>
/// The minimal, backend-agnostic description of a title to acquire, derived from a request.
/// </summary>
public class DownloadTarget
{
  /// <summary>
  /// Gets or sets the TMDB identifier of the title.
  /// </summary>
  public int TmdbId { get; set; }

  /// <summary>
  /// Gets or sets the media type, either <c>movie</c> or <c>tv</c>.
  /// </summary>
  public string MediaType { get; set; } = string.Empty;

  /// <summary>
  /// Gets or sets the display title (captured at request time).
  /// </summary>
  public string Title { get; set; } = string.Empty;

  /// <summary>
  /// Gets or sets the requested season number for shows (null = movie or whole show).
  /// </summary>
  public int? Season { get; set; }

  /// <summary>
  /// Gets a value indicating whether the target is a movie.
  /// </summary>
  public bool IsMovie => string.Equals(MediaType, "movie", StringComparison.Ordinal);

  /// <summary>
  /// Creates a <see cref="DownloadTarget"/> from a request record.
  /// </summary>
  /// <param name="request">The source request.</param>
  /// <returns>The download target.</returns>
  public static DownloadTarget FromRequest(RequestRecord request)
  {
    ArgumentNullException.ThrowIfNull(request);
    return new DownloadTarget
    {
      TmdbId = request.TmdbId,
      MediaType = request.MediaType,
      Title = request.Title,
      Season = request.Season
    };
  }
}
