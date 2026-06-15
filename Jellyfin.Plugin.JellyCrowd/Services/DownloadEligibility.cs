using System;
using Jellyfin.Plugin.JellyCrowd.Models;

namespace Jellyfin.Plugin.JellyCrowd.Services;

/// <summary>
/// Pure eligibility rules deciding whether an approved request should be dispatched to a download
/// backend. Network-free so it can be unit tested and reused by the store and the dispatcher.
/// </summary>
public static class DownloadEligibility
{
  /// <summary>
  /// Determines whether a request is ready to be dispatched: it must be approved, not already
  /// dispatched, and its desired time must have elapsed.
  /// </summary>
  /// <param name="request">The request to evaluate.</param>
  /// <param name="nowUtc">The current UTC instant.</param>
  /// <returns><c>true</c> when the request should be dispatched.</returns>
  public static bool IsDispatchable(RequestRecord request, DateTime nowUtc)
  {
    if (request is null)
    {
      return false;
    }

    return request.Status == RequestStatus.Approved
      && request.DispatchedAt is null
      && (request.DesiredAt ?? request.RequestedAt) <= nowUtc;
  }
}
