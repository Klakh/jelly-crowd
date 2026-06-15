using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.JellyCrowd.Models;
using Jellyfin.Plugin.JellyCrowd.Services;
using Xunit;

namespace Jellyfin.Plugin.JellyCrowd.Tests.Services;

/// <summary>
/// Tests for the download-dispatch persistence on <see cref="JsonRequestStore"/>
/// (<c>MarkDispatchedAsync</c> and <c>GetDispatchableAsync</c>).
/// </summary>
public sealed class JsonRequestStoreDispatchTests : IDisposable
{
  private readonly string _path = Path.Combine(Path.GetTempPath(), "jellycrowd-tests", Guid.NewGuid() + ".json");
  private readonly JsonRequestStore _store;

  public JsonRequestStoreDispatchTests()
  {
    _store = new JsonRequestStore(_path);
  }

  public void Dispose()
  {
    _store.Dispose();
    if (File.Exists(_path))
    {
      File.Delete(_path);
    }
  }

  [Fact]
  public async Task MarkDispatchedAsync_StampsDispatchedAt()
  {
    var created = await _store.CreateAsync(Approved(), CancellationToken.None);

    var updated = await _store.MarkDispatchedAsync(created.Id, CancellationToken.None);

    Assert.NotNull(updated);
    Assert.NotNull(updated!.DispatchedAt);
  }

  [Fact]
  public async Task GetDispatchableAsync_ReturnsApprovedDueAndUndispatchedOnly()
  {
    var due = await _store.CreateAsync(Approved(), CancellationToken.None);
    await _store.UpdateStatusAsync(due.Id, RequestStatus.Approved, Guid.NewGuid(), CancellationToken.None);

    var pending = await _store.CreateAsync(Approved(), CancellationToken.None); // stays Pending

    var dispatched = await _store.CreateAsync(Approved(), CancellationToken.None);
    await _store.UpdateStatusAsync(dispatched.Id, RequestStatus.Approved, Guid.NewGuid(), CancellationToken.None);
    await _store.MarkDispatchedAsync(dispatched.Id, CancellationToken.None);

    var result = await _store.GetDispatchableAsync(DateTime.UtcNow, CancellationToken.None);

    Assert.Single(result);
    Assert.Equal(due.Id, result[0].Id);
    Assert.DoesNotContain(result, r => r.Id == pending.Id);
    Assert.DoesNotContain(result, r => r.Id == dispatched.Id);
  }

  [Fact]
  public async Task GetDispatchableAsync_ExcludesFutureDesiredDate()
  {
    var future = await _store.CreateAsync(
      new RequestRecord { MediaType = "movie", Title = "Later", TmdbId = 1, DesiredAt = DateTime.UtcNow.AddDays(1) },
      CancellationToken.None);
    await _store.UpdateStatusAsync(future.Id, RequestStatus.Approved, Guid.NewGuid(), CancellationToken.None);

    var result = await _store.GetDispatchableAsync(DateTime.UtcNow, CancellationToken.None);

    Assert.Empty(result);
  }

  private static RequestRecord Approved()
    => new() { MediaType = "movie", Title = "Test", TmdbId = 1, DesiredAt = DateTime.UtcNow.AddMinutes(-1) };
}
