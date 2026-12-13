using Aifos.Core.Storage;

namespace Aifos.Core.Tests.Support;

public sealed class FakeDiskSpace(long available) : IDiskSpaceProvider
{
    public long Available { get; set; } = available;

    public long GetAvailableFreeSpace(string path) => Available;
}
