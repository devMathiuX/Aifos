using Aifos.Core.State;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.State;

public sealed class ItemStateStoreTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingLog _log = new();
    private readonly FixedTimeProvider _time = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Get_ItemDesconocido_NoDescargado()
    {
        var state = CreateStore().Get("pack-mapas");

        Assert.Equal(ItemStatus.NoDescargado, state.Status);
        Assert.Null(state.InstalledVersion);
        Assert.False(state.AutoUpdate);
    }

    [Fact]
    public void Update_PersisteYSeLeeDesdeOtraInstancia()
    {
        CreateStore().Update("pack-mapas", s => s with { Status = ItemStatus.Descargando, TargetVersion = 3, AutoUpdate = true });

        var reloaded = CreateStore().Get("pack-mapas");

        Assert.Equal(ItemStatus.Descargando, reloaded.Status);
        Assert.Equal(3, reloaded.TargetVersion);
        Assert.True(reloaded.AutoUpdate);
        Assert.Equal(FixedTimeProvider.Default, reloaded.UpdatedAt);
    }

    [Fact]
    public void Update_GuardaElEstadoComoTexto()
    {
        CreateStore().Update("a", s => s with { Status = ItemStatus.ActualizacionDisponible });

        Assert.Contains("\"ActualizacionDisponible\"", File.ReadAllText(_temp.Paths.ItemStatesFile), StringComparison.Ordinal);
    }

    [Fact]
    public void Update_NoPermiteCambiarElId()
    {
        var updated = CreateStore().Update("a", s => s with { Id = "b" });

        Assert.Equal("a", updated.Id);
    }

    [Fact]
    public void Remove_BorraYPersiste()
    {
        var store = CreateStore();
        store.Update("a", s => s with { Status = ItemStatus.Instalado });
        store.Update("b", s => s with { Status = ItemStatus.Error });

        Assert.True(store.Remove("a"));
        Assert.False(store.Remove("a"));
        Assert.Equal(["b"], CreateStore().GetAll().Select(s => s.Id));
    }

    [Fact]
    public void Constructor_ArchivoCorrupto_EmpiezaVacioYLoAparta()
    {
        _temp.Paths.EnsureRootExists();
        File.WriteAllText(_temp.Paths.ItemStatesFile, "[{ roto");

        var store = CreateStore();

        Assert.Empty(store.GetAll());
        Assert.Single(Directory.GetFiles(_temp.Path, "items-state.json.corrupto-*"));
        Assert.Single(_log.Errors);
    }

    [Fact]
    public async Task Update_DesdeVariosHilos_NoPierdeCambios()
    {
        var store = CreateStore();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            Task.Run(() => store.Update($"item-{i}", s => s with { InstalledVersion = i }))));

        Assert.Equal(20, CreateStore().GetAll().Count);
    }

    private ItemStateStore CreateStore() => new(_temp.Paths, _log, _time);
}
