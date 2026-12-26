using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class CarpetasTests : Entorno
{
    private static string[] Rutas() => Carpetas.Listar().Select(c => c.Ruta).ToArray();

    private static void Escribir(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Archivo)!);
        File.WriteAllText(Carpetas.Archivo, json);
    }

    [Fact]
    public void De_entrada_esta_solo_la_home_y_desplegada() =>
        Assert.Equal(new Carpeta(Casa, "casa", true), Assert.Single(Carpetas.Listar()));

    [Fact]
    public void Las_agregadas_van_al_final_con_el_nombre_de_la_carpeta()
    {
        var a = Carpeta("a");
        var b = Carpeta("b");
        Carpetas.Agregar(a);
        Carpetas.Agregar(b);

        Assert.Equal(new[] { Casa, a, b }, Rutas());
        Assert.Equal(new Carpeta(a, "a"), Carpetas.Listar()[1]);
    }

    [Fact]
    public void No_se_repiten_ni_con_barra_final_ni_la_home()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Carpetas.Agregar(a + "/");
        Carpetas.Agregar(Casa);

        Assert.Equal(new[] { Casa, a }, Rutas());
    }

    [Fact]
    public void Se_quitan_las_agregadas_pero_la_home_no()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Carpetas.Quitar(a);
        Carpetas.Quitar(Casa);

        Assert.Equal(new[] { Casa }, Rutas());
    }

    [Fact]
    public void Se_renombran_se_despliegan_y_se_ordenan()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Carpetas.Renombrar(a, "  Finanzas ");
        Carpetas.Alternar(a);
        Carpetas.Alternar(Casa);
        Carpetas.Ordenar([a, Casa]);

        Assert.Equal(new[] { new Carpeta(a, "Finanzas", true), new Carpeta(Casa, "casa") }, Carpetas.Listar());
    }

    [Fact]
    public void Sin_nombre_vuelve_al_de_la_carpeta_y_uno_eterno_se_rechaza()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Carpetas.Renombrar(a, "Finanzas");
        Carpetas.Renombrar(a, " ");

        Assert.Equal("a", Carpetas.Listar()[1].Nombre);
        Assert.Throws<DatoInvalido>(() => Carpetas.Renombrar(a, new string('x', Carpetas.LargoDeNombre + 1)));
    }

    [Fact]
    public void Una_que_no_existe_no_se_agrega() =>
        Assert.Throws<DirectoryNotFoundException>(() => Carpetas.Agregar(Path.Combine(Raiz, "nada")));

    [Theory]
    [InlineData("[roto")]
    [InlineData("{\"ruta\":\"/a\"}")]
    [InlineData("[3]")]
    [InlineData("[{\"nombre\":\"a\"}]")]
    [InlineData("[\"~/relativa\"]")]
    [InlineData("[\"/tmp/ro\\u0000ta\"]")]
    public void Un_archivo_roto_no_se_pisa_al_agregar(string roto)
    {
        Escribir(roto);

        Assert.Throws<InvalidDataException>(() => Carpetas.Agregar(Carpeta("a")));
        Assert.Equal(roto, File.ReadAllText(Carpetas.Archivo));
    }

    [Fact]
    public void La_lista_de_antes_eran_solo_rutas_y_se_sigue_leyendo()
    {
        Escribir("[null, \"\", \"/tmp/vieja\"]");

        Assert.Equal(new[] { new Carpeta(Casa, "casa", true), new Carpeta("/tmp/vieja", "vieja") }, Carpetas.Listar());
    }

    [Fact]
    public void Con_la_raiz_agregada_entra_todo_y_la_home_puede_terminar_en_barra()
    {
        Fijar("HOME", Casa + "/");

        Assert.Equal(Casa, Carpetas.Home);
        Assert.Equal("/", Carpetas.De("/etc/algo", [new Carpeta("/", "/")])?.Ruta);
    }

    [Fact]
    public void Dos_cambios_a_la_vez_no_se_pisan()
    {
        var rutas = Enumerable.Range(0, 30).Select(i => Carpeta("c" + i)).ToArray();

        Parallel.ForEach(rutas, Carpetas.Agregar);

        Assert.Equal(rutas.Append(Casa).Order(), Rutas().Order());
    }

    [Fact]
    public void Si_el_archivo_es_un_enlace_lo_sigue_siendo()
    {
        var real = Path.Combine(Carpeta("sincronizado"), "carpetas.json");
        File.WriteAllText(real, "[]");
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Archivo)!);
        File.CreateSymbolicLink(Carpetas.Archivo, real);

        Carpetas.Agregar(Carpeta("a"));

        Assert.NotNull(new FileInfo(Carpetas.Archivo).LinkTarget);
        Assert.Contains(Path.Combine(Raiz, "a"), File.ReadAllText(real));
    }

    [Theory]
    [InlineData("p", "p")]
    [InlineData("p/adentro", "p/adentro")]
    [InlineData("p/adentro/mas", "p/adentro")]
    [InlineData("p/otra", "p")]
    [InlineData("pa", null)]
    [InlineData("casa", "casa")]
    [InlineData("casa/suelta", null)]
    public void Cada_charla_va_a_la_carpeta_mas_cercana(string donde, string? carpeta)
    {
        Carpetas.Agregar(Carpeta("p"));
        Carpetas.Agregar(Carpeta("p/adentro"));

        var suya = Carpetas.De(Path.Combine(Raiz, donde), Carpetas.Listar());

        Assert.Equal(carpeta is null ? null : Path.Combine(Raiz, carpeta), suya?.Ruta);
    }
}
