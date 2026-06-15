using System;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.JellyCrowd.Configuration;
using Jellyfin.Plugin.JellyCrowd.Models;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyCrowd.Services;

/// <summary>
/// Default <see cref="IDownloadDispatcher"/>. On success it stamps <see cref="RequestRecord.DispatchedAt"/>
/// (so the request is never dispatched twice) and emits a <see cref="NotificationEvent.Dispatched"/>
/// notification. On failure the request keeps its <see cref="RequestStatus.Approved"/> status and is
/// retried at the next scheduled pass.
/// </summary>
public sealed class DownloadDispatcher : IDownloadDispatcher
{
  private readonly IRequestStore _store;
  private readonly IDownloadClient _client;
  private readonly INotificationService _notificationService;
  private readonly Func<PluginConfiguration> _config;
  private readonly ILogger<DownloadDispatcher> _logger;

  /// <summary>
  /// Initializes a new instance of the <see cref="DownloadDispatcher"/> class.
  /// </summary>
  /// <param name="store">The request store.</param>
  /// <param name="client">The download backend client.</param>
  /// <param name="notificationService">The notification service.</param>
  /// <param name="config">Accessor for the current plugin configuration.</param>
  /// <param name="logger">The logger.</param>
  public DownloadDispatcher(
    IRequestStore store,
    IDownloadClient client,
    INotificationService notificationService,
    Func<PluginConfiguration> config,
    ILogger<DownloadDispatcher> logger)
  {
    _store = store;
    _client = client;
    _notificationService = notificationService;
    _config = config;
    _logger = logger;
  }

  /// <inheritdoc />
  public async Task DispatchAsync(RequestRecord request, CancellationToken cancellationToken)
  {
    if (request is null || _config().DownloadBackend == DownloadBackend.None)
    {
      return;
    }

    if (!DownloadEligibility.IsDispatchable(request, DateTime.UtcNow))
    {
      return;
    }

    try
    {
      var result = await _client.SubmitAsync(DownloadTarget.FromRequest(request), cancellationToken).ConfigureAwait(false);
      if (!result.Success)
      {
        _logger.LogWarning("Download dispatch for \"{Title}\" did not succeed: {Message}", request.Title, result.Message);
        return;
      }

      await _store.MarkDispatchedAsync(request.Id, cancellationToken).ConfigureAwait(false);
      _ = _notificationService.NotifyRequestEventAsync(request, NotificationEvent.Dispatched, CancellationToken.None);
      _logger.LogInformation("Dispatched \"{Title}\" to the download backend.", request.Title);
    }
#pragma warning disable CA1031 // Dispatch is best-effort; any failure leaves the request approved for retry.
    catch (Exception ex)
#pragma warning restore CA1031
    {
      _logger.LogWarning(ex, "Unexpected error dispatching \"{Title}\".", request.Title);
    }
  }

  /// <inheritdoc />
  public async Task DispatchDueAsync(CancellationToken cancellationToken)
  {
    if (_config().DownloadBackend == DownloadBackend.None)
    {
      return;
    }

    var due = await _store.GetDispatchableAsync(DateTime.UtcNow, cancellationToken).ConfigureAwait(false);
    foreach (var request in due)
    {
      await DispatchAsync(request, cancellationToken).ConfigureAwait(false);
    }
  }
}
