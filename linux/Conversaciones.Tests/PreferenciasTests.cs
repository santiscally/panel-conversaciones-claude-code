using System.IO;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class PreferenciasTests : Entorno
{
    [Fact]
    public void Sin_archivo_arranca_desplegado_y_siempre_arriba()
    {
        var p = Preferencias.Leer();

        Assert.Equal(new Preferencias(), p);
        Assert.Equal((372, 520, true, false, false), (p.Ancho, p.AltoLista, p.Arriba, p.Bloqueado, p.Colapsado));
    }

    [Fact]
    public void Recuerda_posicion_y_tamano()
    {
        var p = new Preferencias { X = -20, Y = 40, Ancho = 500, AltoLista = 300, Bloqueado = true };

        p.Guardar();

        Assert.Equal(p, Preferencias.Leer());
    }

    [Fact]
    public void Un_tamano_imposible_se_acomoda()
    {
        new Preferencias { Ancho = 5000, AltoLista = 1 }.Guardar();

        Assert.Equal((740, 120), (Preferencias.Leer().Ancho, Preferencias.Leer().AltoLista));
    }

    [Fact]
    public void Un_archivo_roto_no_impide_abrir_el_panel()
    {
        new Preferencias().Guardar();
        File.WriteAllText(Preferencias.Ruta, "{");

        Assert.Equal(new Preferencias(), Preferencias.Leer());
    }
}
