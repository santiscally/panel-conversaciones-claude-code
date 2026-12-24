using System.IO;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class CarpetasTests : Entorno
{
    [Fact]
    public void De_entrada_esta_solo_la_home() => Assert.Equal(new[] { Casa }, Carpetas.Listar());

    [Fact]
    public void Las_agregadas_van_despues_de_la_home_y_quedan_guardadas()
    {
        var a = Carpeta("a");
        var b = Carpeta("b");
        Carpetas.Agregar(a);
        Carpetas.Agregar(b);

        Assert.Equal(new[] { Casa, a, b }, Carpetas.Listar());
    }

    [Fact]
    public void No_se_repiten_ni_con_barra_final_ni_la_home()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Carpetas.Agregar(a + "/");
        Carpetas.Agregar(Casa);

        Assert.Equal(new[] { Casa, a }, Carpetas.Listar());
    }

    [Fact]
    public void Se_quitan_las_agregadas_pero_la_home_no()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Carpetas.Quitar(a);
        Carpetas.Quitar(Casa);

        Assert.Equal(new[] { Casa }, Carpetas.Listar());
    }

    [Fact]
    public void Una_que_no_existe_no_se_agrega() =>
        Assert.Throws<DirectoryNotFoundException>(() => Carpetas.Agregar(Path.Combine(Raiz, "nada")));

    [Fact]
    public void Un_archivo_roto_no_se_pisa_al_agregar()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Ruta)!);
        File.WriteAllText(Carpetas.Ruta, "[roto");

        Assert.Throws<InvalidDataException>(() => Carpetas.Agregar(Carpeta("a")));
        Assert.Equal("[roto", File.ReadAllText(Carpetas.Ruta));
    }

    [Fact]
    public void Las_entradas_vacias_se_ignoran()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Ruta)!);
        File.WriteAllText(Carpetas.Ruta, "[null, \"\"]");

        Assert.Equal(new[] { Casa }, Carpetas.Listar());
    }
}
