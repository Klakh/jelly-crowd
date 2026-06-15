using System;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.JellyCrowd.Configuration;
using Jellyfin.Plugin.JellyCrowd.Models;
using MediaBrowser.Common.Net;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyCrowd.Services;

/// <summary>
/// <see cref="IDownloadClient"/> that dispatches movies to Radarr and shows to Sonarr via their
/// v3 REST APIs (lookup by TMDB id, then add with the configured root folder/quality profile and an
/// immediate search). The actual download mechanism (torrent client, debrid bridge, ...) is Servarr's
/// concern; Jelly Crowd only asks Radarr/Sonarr to acquire the title.
/// </summary>
public sealed class RadarrSonarrDownloadClient : IDownloadClient
{
  private const string ApiKeyHeader = "X-Api-Key";

  private readonly IHttpClientFactory _httpClientFactory;
  private readonly Func<PluginConfiguration> _config;
  private readonly ILogger<RadarrSonarrDownloadClient> _logger;

  /// <summary>
  /// Initializes a new instance of the <see cref="RadarrSonarrDownloadClient"/> class.
  /// </summary>
  /// <param name="httpClientFactory">The HTTP client factory.</param>
  /// <param name="config">Accessor for the current plugin configuration.</param>
  /// <param name="logger">The logger.</param>
  public RadarrSonarrDownloadClient(
    IHttpClientFactory httpClientFactory,
    Func<PluginConfiguration> config,
    ILogger<RadarrSonarrDownloadClient> logger)
  {
    _httpClientFactory = httpClientFactory;
    _config = config;
    _logger = logger;
  }

  /// <inheritdoc />
  public async Task<DownloadResult> SubmitAsync(DownloadTarget target, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(target);
    var config = _config();

    try
    {
      return target.IsMovie
        ? await SubmitMovieAsync(config, target, cancellationToken).ConfigureAwait(false)
        : await SubmitSeriesAsync(config, target, cancellationToken).ConfigureAwait(false);
    }
#pragma warning disable CA1031 // A backend failure must not break the request flow; it is retried later.
    catch (Exception ex)
#pragma warning restore CA1031
    {
      _logger.LogWarning(ex, "Failed to dispatch {Title} to Servarr.", target.Title);
      return DownloadResult.Failed(ex.Message);
    }
  }

  private static JsonObject? FirstObject(JsonNode? node) => node switch
  {
    JsonObject obj => obj,
    JsonArray { Count: > 0 } array => array[0] as JsonObject,
    _ => null
  };

  private async Task<DownloadResult> SubmitMovieAsync(PluginConfiguration config, DownloadTarget target, CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(config.RadarrUrl) || string.IsNullOrWhiteSpace(config.RadarrApiKey))
    {
      return DownloadResult.Failed("Radarr is not configured.");
    }

    var lookupJson = await SendAsync(HttpMethod.Get, ServarrEndpoints.MovieLookup(config.RadarrUrl, target.TmdbId), config.RadarrApiKey, null, cancellationToken).ConfigureAwait(false);
    if (lookupJson is null)
    {
      return DownloadResult.Failed("Radarr lookup failed.");
    }

    var movie = FirstObject(JsonNode.Parse(lookupJson));
    if (movie is null)
    {
      return DownloadResult.Failed(FormattableString.Invariant($"Radarr found no movie for TMDB {target.TmdbId}."));
    }

    var body = ServarrPayloads.BuildMovieAdd(movie, config.RadarrRootFolder, config.RadarrQualityProfileId, config.ServarrMonitor, config.ServarrSearchOnAdd);
    return await PostAddAsync(ServarrEndpoints.AddMovie(config.RadarrUrl), config.RadarrApiKey, body, target.Title, cancellationToken).ConfigureAwait(false);
  }

  private async Task<DownloadResult> SubmitSeriesAsync(PluginConfiguration config, DownloadTarget target, CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(config.SonarrUrl) || string.IsNullOrWhiteSpace(config.SonarrApiKey))
    {
      return DownloadResult.Failed("Sonarr is not configured.");
    }

    var lookupJson = await SendAsync(HttpMethod.Get, ServarrEndpoints.SeriesLookup(config.SonarrUrl, target.TmdbId), config.SonarrApiKey, null, cancellationToken).ConfigureAwait(false);
    if (lookupJson is null)
    {
      return DownloadResult.Failed("Sonarr lookup failed.");
    }

    var series = FirstObject(JsonNode.Parse(lookupJson));
    if (series is null)
    {
      return DownloadResult.Failed(FormattableString.Invariant($"Sonarr found no series for TMDB {target.TmdbId}."));
    }

    var body = ServarrPayloads.BuildSeriesAdd(series, config.SonarrRootFolder, config.SonarrQualityProfileId, config.ServarrMonitor, config.ServarrSearchOnAdd, target.Season);
    return await PostAddAsync(ServarrEndpoints.AddSeries(config.SonarrUrl), config.SonarrApiKey, body, target.Title, cancellationToken).ConfigureAwait(false);
  }

  private async Task<DownloadResult> PostAddAsync(Uri uri, string apiKey, JsonObject body, string title, CancellationToken cancellationToken)
  {
    var client = _httpClientFactory.CreateClient(NamedClient.Default);
    using var request = new HttpRequestMessage(HttpMethod.Post, uri);
    request.Headers.Add(ApiKeyHeader, apiKey);
    request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

    using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
    if (response.IsSuccessStatusCode)
    {
      _logger.LogInformation("Dispatched {Title} to Servarr.", title);
      return DownloadResult.Ok();
    }

    var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

    // Radarr/Sonarr return 400 when the title is already added; treat that as a successful dispatch.
    if (responseBody.Contains("already", StringComparison.OrdinalIgnoreCase)
        || responseBody.Contains("exist", StringComparison.OrdinalIgnoreCase))
    {
      _logger.LogInformation("{Title} is already present in Servarr.", title);
      return DownloadResult.Ok("Already present.");
    }

    _logger.LogWarning("Servarr rejected {Title}: {Status} {Body}", title, (int)response.StatusCode, responseBody);
    return DownloadResult.Failed(FormattableString.Invariant($"Servarr returned {(int)response.StatusCode}."));
  }

  private async Task<string?> SendAsync(HttpMethod method, Uri uri, string apiKey, HttpContent? content, CancellationToken cancellationToken)
  {
    var client = _httpClientFactory.CreateClient(NamedClient.Default);
    using var request = new HttpRequestMessage(method, uri);
    request.Headers.Add(ApiKeyHeader, apiKey);
    if (content is not null)
    {
      request.Content = content;
    }

    using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
    if (!response.IsSuccessStatusCode)
    {
      _logger.LogWarning("Servarr request to {Uri} failed: {Status}", uri, (int)response.StatusCode);
      return null;
    }

    return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
  }
}
