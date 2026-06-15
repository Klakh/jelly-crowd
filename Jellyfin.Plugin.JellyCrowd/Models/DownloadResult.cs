namespace Jellyfin.Plugin.JellyCrowd.Models;

/// <summary>
/// The outcome of dispatching a <see cref="DownloadTarget"/> to a download backend.
/// </summary>
public class DownloadResult
{
  /// <summary>
  /// Gets a value indicating whether the dispatch succeeded (the title was accepted by the backend,
  /// or was already present there).
  /// </summary>
  public bool Success { get; init; }

  /// <summary>
  /// Gets a human-readable message describing the outcome (used for logging and the admin queue).
  /// </summary>
  public string Message { get; init; } = string.Empty;

  /// <summary>
  /// Creates a successful result.
  /// </summary>
  /// <param name="message">An optional descriptive message.</param>
  /// <returns>A successful <see cref="DownloadResult"/>.</returns>
  public static DownloadResult Ok(string message = "") => new() { Success = true, Message = message };

  /// <summary>
  /// Creates a failed result.
  /// </summary>
  /// <param name="message">A message describing why the dispatch failed.</param>
  /// <returns>A failed <see cref="DownloadResult"/>.</returns>
  public static DownloadResult Failed(string message) => new() { Success = false, Message = message };
}
