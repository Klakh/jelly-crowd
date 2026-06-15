namespace Jellyfin.Plugin.JellyCrowd.Models;

/// <summary>
/// The backend used to automatically fulfill approved requests.
/// </summary>
public enum DownloadBackend
{
  /// <summary>
  /// No automatic download; requests are fulfilled manually (default, the historical behavior).
  /// </summary>
  None = 0,

  /// <summary>
  /// Dispatch approved requests to Radarr (movies) / Sonarr (shows).
  /// </summary>
  Servarr = 1
}
