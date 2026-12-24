using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public static class AppDePrueba
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public class PanelTests : Entorno
{
    private static readonly HeadlessUnitTestSession Escritorio = HeadlessUnitTestSession.StartNew(typeof(AppDePrueba));

    private static Task EnPanel(Action<VentanaPanel, Func<Button[]>> prueba) => Escritorio.Dispatch(() =>
    {
        var v = new VentanaPanel();
        v.Show();
        var mas = v.FindControl<Button>("btnNuevo")!;
        mas.Flyout!.ShowAt(mas);
        prueba(v, () => ((Flyout)mas.Flyout).Content is Control c ? c.GetLogicalDescendants().OfType<Button>().ToArray() : []);
        v.Close();
    }, CancellationToken.None);

    private static string Rotulo(Button b) => ((TextBlock)b.Content!).Text!;
    private static void Tocar(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [Fact]
    public Task El_menu_lista_la_home_primero_y_agregar_al_final()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);

        return EnPanel((_, botones) => Assert.Equal(
            new[] { Casa, a, "✕", "Agregar carpeta…" }, botones().Select(Rotulo)));
    }

    [Fact]
    public Task Quitar_saca_la_carpeta_de_la_lista()
    {
        Carpetas.Agregar(Carpeta("a"));

        return EnPanel((_, botones) =>
        {
            Tocar(botones().Single(b => Rotulo(b) == "✕"));
            Assert.Equal(new[] { Casa, "Agregar carpeta…" }, botones().Select(Rotulo));
        });
    }

    [Fact]
    public Task Elegir_una_carpeta_borrada_avisa_en_el_pie()
    {
        var a = Carpeta("a");
        Carpetas.Agregar(a);
        Directory.Delete(a);

        return EnPanel((v, botones) =>
        {
            Tocar(botones().Single(b => Rotulo(b) == a));
            Assert.Contains("ya no existe", v.FindControl<TextBlock>("pie")!.Text);
        });
    }

    [Fact]
    public Task Una_lista_rota_avisa_y_deja_usar_la_home()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Ruta)!);
        File.WriteAllText(Carpetas.Ruta, "[roto");

        return EnPanel((v, botones) =>
        {
            Assert.Equal(Casa, Rotulo(botones()[0]));
            Assert.Contains("carpetas.json", v.FindControl<TextBlock>("pie")!.Text);
        });
    }

    [Fact]
    public Task La_tarjeta_muestra_el_porcentaje_de_Claude()
    {
        var cwd = Carpeta("p");
        Transcript(cwd, Sesion);
        Datos.Guardar("Charla", cwd, Sesion, "p", null, "recap", 0);
        Estados.Registrar(Barra(Sesion, "35", 140200));

        return EnPanel((v, _) => Assert.Contains(
            v.GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == "p  ·  35%  ·  140.2k tokens"));
    }

    [Fact]
    public Task El_panel_usa_el_tema_oscuro() => EnPanel((v, _) =>
        Assert.Equal(Avalonia.Styling.ThemeVariant.Dark, v.ActualThemeVariant));
}
