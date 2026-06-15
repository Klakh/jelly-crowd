using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.JellyCrowd.Models;

namespace Jellyfin.Plugin.JellyCrowd.Services;

/// <summary>
/// Submits a title to an external download backend (e.g. Radarr/Sonarr). Implementations never throw;
/// failures are returned as an unsuccessful <see cref="DownloadResult"/> so the request can be retried.
/// </summary>
public interface IDownloadClient
{
  /// <summary>
  /// Submits a title to the backend for acquisition.
  /// </summary>
  /// <param name="target">The title to acquire.</param>
  /// <param name="cancellationToken">The cancellation token.</param>
  /// <returns>The outcome of the submission.</returns>
  Task<DownloadResult> SubmitAsync(DownloadTarget target, CancellationToken cancellationToken);
}
