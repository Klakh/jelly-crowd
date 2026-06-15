using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.JellyCrowd.Configuration;
using Jellyfin.Plugin.JellyCrowd.Models;
using Jellyfin.Plugin.JellyCrowd.Services;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Jellyfin.Plugin.JellyCrowd.Tests.Services;

/// <summary>
/// Tests for <see cref="DownloadDispatcher"/>.
/// </summary>
public class DownloadDispatcherTests
{
  private readonly Mock<IRequestStore> _store = new();
  private readonly Mock<IDownloadClient> _client = new();
  private readonly Mock<INotificationService> _notifications = new();

  private static RequestRecord ApprovedDue()
    => new()
    {
      Id = Guid.NewGuid(),
      Status = RequestStatus.Approved,
      MediaType = "movie",
      Title = "Dune",
      TmdbId = 438631,
      DesiredAt = DateTime.UtcNow.AddMinutes(-1)
    };

  private DownloadDispatcher CreateDispatcher(DownloadBackend backend)
  {
    var config = new PluginConfiguration { DownloadBackend = backend };
    return new DownloadDispatcher(_store.Object, _client.Object, _notifications.Object, () => config, new Mock<ILogger<DownloadDispatcher>>().Object);
  }

  [Fact]
  public async Task DispatchAsync_BackendNone_DoesNotSubmit()
  {
    await CreateDispatcher(DownloadBackend.None).DispatchAsync(ApprovedDue(), CancellationToken.None);

    _client.Verify(c => c.SubmitAsync(It.IsAny<DownloadTarget>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact]
  public async Task DispatchAsync_Eligible_Success_MarksDispatchedAndNotifies()
  {
    var request = ApprovedDue();
    _client.Setup(c => c.SubmitAsync(It.IsAny<DownloadTarget>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(DownloadResult.Ok());

    await CreateDispatcher(DownloadBackend.Servarr).DispatchAsync(request, CancellationToken.None);

    _store.Verify(s => s.MarkDispatchedAsync(request.Id, It.IsAny<CancellationToken>()), Times.Once);
    _notifications.Verify(n => n.NotifyRequestEventAsync(request, NotificationEvent.Dispatched, It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact]
  public async Task DispatchAsync_ClientFails_DoesNotMarkDispatched()
  {
    _client.Setup(c => c.SubmitAsync(It.IsAny<DownloadTarget>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(DownloadResult.Failed("nope"));

    await CreateDispatcher(DownloadBackend.Servarr).DispatchAsync(ApprovedDue(), CancellationToken.None);

    _store.Verify(s => s.MarkDispatchedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact]
  public async Task DispatchAsync_NotEligible_DoesNotSubmit()
  {
    var request = ApprovedDue();
    request.DispatchedAt = DateTime.UtcNow.AddMinutes(-5);

    await CreateDispatcher(DownloadBackend.Servarr).DispatchAsync(request, CancellationToken.None);

    _client.Verify(c => c.SubmitAsync(It.IsAny<DownloadTarget>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact]
  public async Task DispatchDueAsync_SubmitsEveryDueRequest()
  {
    var due = new List<RequestRecord> { ApprovedDue(), ApprovedDue() };
    _store.Setup(s => s.GetDispatchableAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(due);
    _client.Setup(c => c.SubmitAsync(It.IsAny<DownloadTarget>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(DownloadResult.Ok());

    await CreateDispatcher(DownloadBackend.Servarr).DispatchDueAsync(CancellationToken.None);

    _client.Verify(c => c.SubmitAsync(It.IsAny<DownloadTarget>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
  }
}
