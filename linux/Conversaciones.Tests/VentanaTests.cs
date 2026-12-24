using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class VentanaTests : EntornoGrafico
{
    private static void Arrastrar(VentanaPanel v, Point desde, Vector cuanto)
    {
        v.MouseDown(desde, MouseButton.Left);
        v.MouseMove(desde + cuanto / 2);
        v.MouseMove(desde + cuanto);
        v.MouseUp(desde + cuanto, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static double Alto(VentanaPanel v) => v.FindControl<ScrollViewer>("deslizador")!.MaxHeight;

    [Fact]
    public Task Usa_el_tema_oscuro() => EnPanel(v =>
        Assert.Equal(Avalonia.Styling.ThemeVariant.Dark, v.ActualThemeVariant));

    [Theory]
    [InlineData(100, 472)]
    [InlineData(-300, 278)]
    [InlineData(900, 740)]
    public Task El_costado_derecho_cambia_el_ancho(double cuanto, double ancho) => EnPanel(v =>
    {
        Arrastrar(v, new Point(v.Width - 4, 60), new Vector(cuanto, 0));

        Assert.Equal(ancho, v.Width);
        Assert.Equal(ancho, Preferencias.Leer().Ancho);
    });

    [Fact]
    public Task El_borde_de_abajo_cambia_cuanta_lista_se_ve() => EnPanel(v =>
    {
        Arrastrar(v, new Point(150, v.Bounds.Height - 4), new Vector(0, -100));

        Assert.Equal(420, Alto(v));
        Assert.Equal(420, Preferencias.Leer().AltoLista);
    });

    [Fact]
    public Task Colapsado_el_borde_de_abajo_no_hace_nada() => EnPanel(v =>
    {
        Tocar(v, "btnColapsar");
        Arrastrar(v, new Point(150, v.Bounds.Height - 4), new Vector(0, 100));

        Assert.Equal(520, Alto(v));
    });

    [Fact]
    public async Task El_candado_quita_el_fondo_y_no_deja_estirar()
    {
        Guardar("Charla");
        await EnPanel(v =>
        {
            Tocar(v, "btnCandado");
            Arrastrar(v, new Point(v.Width - 4, 60), new Vector(100, 0));

            Assert.Null(v.FindControl<Border>("fondo")!.Background);
            Assert.False(v.FindControl<TextBlock>("pie")!.IsVisible);
            Assert.Equal(372, v.Width);
        });
        await EnPanel(v => Assert.Null(v.FindControl<Border>("fondo")!.Background));
    }

    [Fact]
    public async Task Colapsado_deja_solo_la_cabecera_y_se_recuerda()
    {
        await EnPanel(v =>
        {
            Tocar(v, "btnColapsar");
            Assert.False(v.FindControl<ScrollViewer>("deslizador")!.IsVisible);
        });
        await EnPanel(v =>
        {
            Assert.False(v.FindControl<ScrollViewer>("deslizador")!.IsVisible);
            Tocar(v, "btnColapsar");
            Assert.True(v.FindControl<ScrollViewer>("deslizador")!.IsVisible);
        });
    }

    [Fact]
    public Task Plegar_y_desplegar_siempre_ajusta_el_alto()
    {
        Guardar("Charla");
        return EnPanel(v =>
        {
            var desplegado = v.Bounds.Height;
            foreach (var _ in new[] { 1, 2 })
            {
                Tocar(v, "btnColapsar");
                AvisoDelEscritorio(v, new Size(v.Width, v.Bounds.Height + 1));
                Assert.True(v.Bounds.Height < desplegado - 50, $"plegado mide {v.Bounds.Height} de {desplegado}");

                Tocar(v, "btnColapsar");
                AvisoDelEscritorio(v, new Size(v.Width, v.Bounds.Height - 1));
                Assert.Equal(desplegado, v.Bounds.Height);
            }
        });
    }

    // En X11 todo cambio de tamano vuelve asi, hasta los que pidio el propio panel.
    private static void AvisoDelEscritorio(Window v, Size medida)
    {
        typeof(Window).GetMethod("HandleResized", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(v, [medida, WindowResizeReason.Unspecified]);
        v.InvalidateMeasure();
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public Task Siempre_arriba_se_puede_soltar() => EnPanel(v =>
    {
        Assert.True(v.Topmost);
        Tocar(v, "btnArriba");
        Assert.False(v.Topmost);
        Assert.False(Preferencias.Leer().Arriba);
    });

    [Fact]
    public Task Minimizar_minimiza() => EnPanel(v =>
    {
        Tocar(v, "btnMinimizar");
        Assert.Equal(WindowState.Minimized, v.WindowState);
    });

    [Fact]
    public async Task Vuelve_a_donde_estaba()
    {
        await EnPanel(v => v.Position = new PixelPoint(120, 80));
        await EnPanel(v => Assert.Equal(new PixelPoint(120, 80), v.Position));
    }

    [Fact]
    public async Task Fuera_de_la_pantalla_vuelve_a_entrar()
    {
        new Preferencias { X = 90000, Y = 90000 }.Guardar();
        await EnPanel(v =>
        {
            var area = v.Screens.Primary!.WorkingArea;
            Assert.InRange(v.Position.X, area.X, area.Right);
            Assert.InRange(v.Position.Y, area.Y, area.Bottom);
        });
    }
}
