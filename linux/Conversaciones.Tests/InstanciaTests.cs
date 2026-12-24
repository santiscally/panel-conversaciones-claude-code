using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class InstanciaTests : Entorno
{
    [Fact]
    public void La_segunda_no_arranca_y_hace_aparecer_a_la_primera()
    {
        using var avisada = new ManualResetEventSlim();
        using var primera = Instancia.Tomar(avisada.Set);

        Assert.NotNull(primera);
        Assert.Null(Instancia.Tomar(() => { }));
        Assert.True(avisada.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Al_cerrar_queda_libre()
    {
        Instancia.Tomar(() => { })!.Dispose();

        using var otra = Instancia.Tomar(() => { });
        Assert.NotNull(otra);
    }

    [Fact]
    public void Un_socket_huerfano_no_bloquea_el_arranque()
    {
        File.WriteAllText(Instancia.Ruta, "");

        using var i = Instancia.Tomar(() => { });
        Assert.NotNull(i);
    }

    [Fact]
    public async Task Arrancando_varias_a_la_vez_queda_una_sola()
    {
        var intentos = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => Instancia.Tomar(() => { })));

        var tomadas = (await Task.WhenAll(intentos)).Where(i => i is not null).ToArray();

        Assert.Single(tomadas);
        Assert.True(File.Exists(Instancia.Ruta));
        tomadas[0]!.Dispose();
    }
}
