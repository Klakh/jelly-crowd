using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.JellyCrowd.Models;

namespace Jellyfin.Plugin.JellyCrowd.Services;

/// <summary>
/// Orchestrates dispatching approved requests to the configured download backend, honoring the
/// desired time and ensuring each request is dispatched at most once.
/// </summary>
public interface IDownloadDispatcher
{
  /// <summary>
  /// Dispatches a single request if it is eligible (approved, due, not already dispatched) and a
  /// backend is configured. Never throws.
  /// </summary>
  /// <param name="request">The request to dispatch.</param>
  /// <param name="cancellationToken">The cancellation token.</param>
  /// <returns>A task that completes when the attempt has finished.</returns>
  Task DispatchAsync(RequestRecord request, CancellationToken cancellationToken);

  /// <summary>
  /// Dispatches every approved request whose desired time has elapsed and that has not yet been
  /// dispatched. Used by the scheduled backstop task.
  /// </summary>
  /// <param name="cancellationToken">The cancellation token.</param>
  /// <returns>A task that completes when all due requests have been attempted.</returns>
  Task DispatchDueAsync(CancellationToken cancellationToken);
}
