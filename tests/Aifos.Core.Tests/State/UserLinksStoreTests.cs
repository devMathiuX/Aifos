using Aifos.Core.State;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.State;

public sealed class UserLinksStoreTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Add_LinkValido_PersisteDespuesDeReiniciar()
    {
        var link = UserLinkFactory.Create("https://example.com/archivo.zip", "Mi archivo", null, null, () => "abc123");

        Assert.Empty(CreateStore().Add(link));

        var reloaded = Assert.Single(CreateStore().GetAll());
        Assert.Equal("user-abc123", reloaded.Id);
        Assert.True(reloaded.Extract);
        Assert.Equal("Mi archivo", reloaded.DestFolder);
        Assert.Equal("https://example.com/archivo.zip", Assert.Single(reloaded.Parts).Url);
    }

    [Fact]
    public void Add_UrlHttp_SeRechaza()
    {
        var link = UserLinkFactory.Create("http://example.com/archivo.zip", "X", null, null);

        Assert.NotEmpty(CreateStore().Add(link));
        Assert.Empty(CreateStore().GetAll());
    }

    [Fact]
    public void Add_ShaMalFormado_SeRechaza()
    {
        var link = UserLinkFactory.Create("https://example.com/a.bin", "X", false, "no-es-un-hash");

        Assert.NotEmpty(CreateStore().Add(link));
    }

    [Fact]
    public void Add_MismoIdDosVeces_SegundoSeRechaza()
    {
        var store = CreateStore();
        var link = UserLinkFactory.Create("https://example.com/a.bin", "X", false, null, () => "fijo");

        Assert.Empty(store.Add(link));
        Assert.NotEmpty(store.Add(link));
    }

    [Fact]
    public void Remove_BorraYPersiste()
    {
        var store = CreateStore();
        store.Add(UserLinkFactory.Create("https://example.com/a.bin", "X", false, null, () => "uno"));

        Assert.True(store.Remove("user-uno"));
        Assert.Empty(CreateStore().GetAll());
    }

    [Fact]
    public void Constructor_LinkInvalidoEnDisco_SeIgnoraYSeLoguea()
    {
        _temp.Paths.EnsureRootExists();
        File.WriteAllText(_temp.Paths.UserLinksFile, """
            [ { "id": "user-x", "name": "X", "version": 1, "destFolder": "..", "parts": [ { "url": "https://example.com/a" } ] } ]
            """);

        Assert.Empty(CreateStore().GetAll());
        Assert.Single(_log.Warnings);
    }

    private UserLinksStore CreateStore() => new(_temp.Paths, _log, new FixedTimeProvider());
}
