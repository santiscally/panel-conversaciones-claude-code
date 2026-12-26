using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class MenuNuevoTests : EntornoGrafico
{
    private static Task EnMenu(Action<VentanaPanel, Func<Button[]>> prueba) => EnPanel(v =>
    {
        var mas = v.FindControl<Button>("btnNuevo")!;
        mas.Flyout!.ShowAt(mas);
        prueba(v, () => ((Flyout)mas.Flyout).Content is Control c ? c.GetLogicalDescendants().OfType<Button>().ToArray() : []);
    });

    private static string Rotulo(Button b) => ((TextBlock)b.Content!).Text!;

    [Fact]
    public Task Lista_la_home_primero_y_agregar_al_final()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Carpetas.Renombrar(a, "Finanzas");

        return EnMenu((_, botones) => Assert.Equal(
            new[] { "casa", "Finanzas", "Agregar carpeta…" }, botones().Select(Rotulo)));
    }

    [Fact]
    public Task Elegir_una_carpeta_borrada_avisa_en_el_pie()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Directory.Delete(a);

        return EnMenu((v, botones) =>
        {
            Tocar(botones().Single(b => Rotulo(b) == "a"));
            Assert.Contains("ya no existe", Pie(v));
        });
    }

    [Fact]
    public Task Una_lista_rota_avisa_y_deja_usar_la_home()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Archivo)!);
        File.WriteAllText(Carpetas.Archivo, "[roto");

        return EnMenu((v, botones) =>
        {
            Assert.Equal("casa", Rotulo(botones()[0]));
            Assert.Contains("carpetas.json", Pie(v));
        });
    }

    [Fact]
    public Task Una_lista_que_no_se_puede_leer_tambien_deja_usar_la_home()
    {
        Carpetas.Agregar(Carpeta("a"));
        File.SetUnixFileMode(Carpetas.Archivo, UnixFileMode.None);

        return EnMenu((_, botones) => Assert.Equal(new[] { "casa", "Agregar carpeta…" }, botones().Select(Rotulo)));
    }
}
