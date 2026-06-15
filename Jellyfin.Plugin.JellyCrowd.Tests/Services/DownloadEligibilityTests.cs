using System;
using Jellyfin.Plugin.JellyCrowd.Models;
using Jellyfin.Plugin.JellyCrowd.Services;
using Xunit;

namespace Jellyfin.Plugin.JellyCrowd.Tests.Services;

/// <summary>
/// Tests for <see cref="DownloadEligibility"/>.
/// </summary>
public class DownloadEligibilityTests
{
  private static readonly DateTime Now = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

  [Fact]
  public void Approved_Due_NotDispatched_IsDispatchable()
  {
    var request = new RequestRecord { Status = RequestStatus.Approved, DesiredAt = Now.AddHours(-1) };

    Assert.True(DownloadEligibility.IsDispatchable(request, Now));
  }

  [Fact]
  public void Pending_IsNotDispatchable()
  {
    var request = new RequestRecord { Status = RequestStatus.Pending, DesiredAt = Now.AddHours(-1) };

    Assert.False(DownloadEligibility.IsDispatchable(request, Now));
  }

  [Fact]
  public void AlreadyDispatched_IsNotDispatchable()
  {
    var request = new RequestRecord { Status = RequestStatus.Approved, DesiredAt = Now.AddHours(-1), DispatchedAt = Now.AddMinutes(-5) };

    Assert.False(DownloadEligibility.IsDispatchable(request, Now));
  }

  [Fact]
  public void FutureDesiredDate_IsNotDispatchable()
  {
    var request = new RequestRecord { Status = RequestStatus.Approved, DesiredAt = Now.AddHours(1) };

    Assert.False(DownloadEligibility.IsDispatchable(request, Now));
  }

  [Fact]
  public void NullDesiredDate_FallsBackToRequestedAt()
  {
    var request = new RequestRecord { Status = RequestStatus.Approved, DesiredAt = null, RequestedAt = Now.AddHours(-2) };

    Assert.True(DownloadEligibility.IsDispatchable(request, Now));
  }

  [Fact]
  public void Null_IsNotDispatchable()
  {
    Assert.False(DownloadEligibility.IsDispatchable(null!, Now));
  }
}
