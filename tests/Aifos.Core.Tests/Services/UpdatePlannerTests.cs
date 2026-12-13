using Aifos.Core.Services;
using Aifos.Core.State;
using Aifos.Core.Tests.Support;

namespace Aifos.Core.Tests.Services;

public class UpdatePlannerTests
{
    [Theory]
    [InlineData(true, 2, ItemStatus.Instalado, true)]
    [InlineData(false, 2, ItemStatus.Instalado, false)]
    [InlineData(true, 3, ItemStatus.Instalado, false)]
    [InlineData(true, null, ItemStatus.NoDescargado, true)]
    [InlineData(true, 2, ItemStatus.Pausado, false)]
    [InlineData(true, 2, ItemStatus.Error, true)]
    [InlineData(true, 2, ItemStatus.SinEspacio, true)]
    public void ShouldAutoDownload(bool auto, int? installed, ItemStatus status, bool expected)
    {
        var view = new ItemView(Samples.Item(), new ItemState { Id = "pack-mapas", AutoUpdate = auto, InstalledVersion = installed, Status = status }, false);

        Assert.Equal(expected, UpdatePlanner.ShouldAutoDownload(view));
    }

    [Fact]
    public void ItemsToAutoDownload_SaltaLosQueYaEstanEnCola()
    {
        var view = new ItemView(Samples.Item(), new ItemState { Id = "pack-mapas", AutoUpdate = true }, false);

        Assert.Empty(UpdatePlanner.ItemsToAutoDownload([view], _ => true));
        Assert.Single(UpdatePlanner.ItemsToAutoDownload([view], _ => false));
    }

    [Theory]
    [InlineData(ItemStatus.Instalado, 2, ItemStatus.ActualizacionDisponible)]
    [InlineData(ItemStatus.Instalado, 3, ItemStatus.Instalado)]
    [InlineData(ItemStatus.Descargando, 2, ItemStatus.Descargando)]
    [InlineData(ItemStatus.ActualizacionDisponible, 3, ItemStatus.Instalado)]
    public void DisplayStatus_CalculaActualizacionDisponible(ItemStatus stored, int installed, ItemStatus expected)
    {
        var view = new ItemView(Samples.Item(), new ItemState { Id = "pack-mapas", Status = stored, InstalledVersion = installed }, false);

        Assert.Equal(expected, view.DisplayStatus);
    }
}
