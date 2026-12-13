using System.Text;
using Aifos.Core.Extract;

namespace Aifos.Core.Tests.Extract;

public class Crc32Tests
{
    [Fact]
    public void Crc32_VectorEstandar()
    {
        var crc = new Crc32();
        crc.Append(Encoding.ASCII.GetBytes("123456789"));

        Assert.Equal(0xCBF43926u, crc.Value);
    }

    [Fact]
    public void Crc32_EnPedazos_IgualQueDeUnaVez()
    {
        var data = Encoding.ASCII.GetBytes("Aifos descarga archivos grandes");
        var whole = new Crc32();
        whole.Append(data);
        var pieces = new Crc32();
        pieces.Append(data.AsSpan(0, 7));
        pieces.Append(data.AsSpan(7));

        Assert.Equal(whole.Value, pieces.Value);
    }
}
