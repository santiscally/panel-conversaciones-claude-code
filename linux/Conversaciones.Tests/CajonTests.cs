using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class CajonTests : EntornoGrafico
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    private static Cajon CajonDe(VentanaPanel v) => v.FindControl<Cajon>("cajon")!;

    private static Fila[] Filas(VentanaPanel v) => CajonDe(v).GetLogicalDescendants().OfType<Fila>().ToArray();

    private static string[] Titulos(VentanaPanel v) => Filas(v).Select(f => f.Titulo).ToArray();

    private static void TocarIcono(ILogical desde, string icono) =>
        Tocar(desde.GetLogicalDescendants().OfType<BotonIcono>().Single(b => b.Icono == icono && b.IsEffectivelyVisible));

    private static void Contestar(VentanaPanel v, string boton)
    {
        Hasta(() => v.OwnedWindows.Any());
        Tocar(v.OwnedWindows.Single().GetLogicalDescendants().OfType<Button>().Single(b => Equals(b.Content, boton)));
        Hasta(() => !v.OwnedWindows.Any());
    }

    private void Suelta(string titulo, string sesion)
    {
        var cwd = Carpeta("suelta-" + sesion[..4]);
        Transcript(cwd, sesion, $$"""{"type":"user","cwd":"{{cwd}}"}""", $$"""{"type":"ai-title","aiTitle":"{{titulo}}"}""");
    }

    private static void AbrirHistorial(VentanaPanel v, int filas)
    {
        Tocar(v, "btnHistorial");
        Hasta(() => Filas(v).Length == filas);
    }

    [Fact]
    public Task El_archivo_se_abre_al_costado_y_devuelve()
    {
        Guardar("Vieja");
        Datos.Archivar(Datos.Conversaciones().Single().Id, true);
        return EnPanel(v =>
        {
            var ancho = v.Width;
            Tocar(v, "btnArchivo");
            Assert.Equal(["Vieja"], Titulos(v));
            Assert.True(v.Width > ancho);

            TocarIcono(Filas(v).Single(), "devolver");
            Hasta(() => Tarjetas(v).Length == 1 && Filas(v).Length == 0);
            Assert.Contains(Textos(CajonDe(v)), t => t.StartsWith("Nada archivado"));

            Tocar(v, "btnArchivo");
            Assert.Equal(ancho, v.Width);
        });
    }

    [Theory]
    [InlineData("cerrar", "Quitar", true)]
    [InlineData("tacho", "Borrar", false)]
    public Task Del_archivo_se_quita_o_se_borra(string icono, string respuesta, bool quedaEnDisco)
    {
        var cwd = Guardar("Vieja");
        Datos.Archivar(Datos.Conversaciones().Single().Id, true);
        return EnPanel(v =>
        {
            Tocar(v, "btnArchivo");
            TocarIcono(Filas(v).Single(), icono);
            Contestar(v, respuesta);
            Hasta(() => Filas(v).Length == 0);
            Assert.Empty(Datos.Conversaciones(archivadas: true));
            Assert.Equal(quedaEnDisco, Transcripts.RutaTranscript(cwd, Sesion) is not null);
        });
    }

    [Fact]
    public Task El_historial_muestra_todo_y_se_filtra()
    {
        Guardar("Del panel");
        Suelta("Suelta", Otra);
        return EnPanel(v =>
        {
            AbrirHistorial(v, 2);
            Assert.Contains("2 en disco  ·  1 sin guardar", Textos(CajonDe(v)));
            CajonDe(v).GetLogicalDescendants().OfType<TextBox>().Single().Text = "suel";
            Hasta(() => Titulos(v) is ["Suelta"]);
        });
    }

    [Fact]
    public Task Desde_el_historial_se_suma_al_panel()
    {
        Suelta("Suelta", Otra);
        Carpetas.Agregar(Carpeta("suelta-" + Otra[..4]));
        Desplegar(Carpeta("suelta-" + Otra[..4]), true);
        return EnPanel(v =>
        {
            AbrirHistorial(v, 1);
            TocarIcono(Filas(v).Single(), "mas");
            Hasta(() => Tarjetas(v).Length == 1);
            Assert.Equal("Suelta", Tarjetas(v).Single().Ficha.Titulo);
            Hasta(() => Filas(v).Single().GetLogicalDescendants().OfType<BotonIcono>().All(b => b.Icono != "mas"));
        });
    }

    [Fact]
    public Task Una_guardada_con_el_historial_abierto_se_borra_con_su_tarjeta()
    {
        Suelta("Suelta", Otra);
        return EnPanel(v =>
        {
            AbrirHistorial(v, 1);
            Guardado.Guardar(Carpeta("suelta-" + Otra[..4]), "Guardada recién", null, null, Otra);
            TocarIcono(Filas(v).Single(), "tacho");
            Hasta(() => v.OwnedWindows.Any());
            Assert.Contains("la entrada del panel", Textos(v.OwnedWindows.Single()));
            Contestar(v, "Borrar");
            Hasta(() => Filas(v).Length == 0);
            Assert.Empty(Datos.Conversaciones());
        });
    }

    [Fact]
    public Task Una_sin_carpeta_no_se_puede_sumar_y_se_dice()
    {
        Transcript(Carpeta("x"), Otra, "{}");
        return EnPanel(v =>
        {
            AbrirHistorial(v, 1);
            TocarIcono(Filas(v).Single(), "mas");
            Contestar(v, "Entendido");
            Assert.Empty(Tarjetas(v));
        });
    }

    [Fact]
    public Task Sin_cambios_las_filas_no_se_rehacen()
    {
        Guardar("Vieja");
        Datos.Archivar(Datos.Conversaciones().Single().Id, true);
        Guardar("Otra", Otra);
        return EnPanel(v =>
        {
            Tocar(v, "btnArchivo");
            var antes = Filas(v).Single();
            Estados.Registrar(Barra(Otra, "10", 1000));
            Latir(v);
            Assert.Same(antes, Filas(v).Single());
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Contra_el_borde_se_corre_para_entrar_y_despues_vuelve(bool estirado)
    {
        Guardar("Charla");
        return EnPanel(v =>
        {
            var area = v.Screens.Primary!.WorkingArea;
            v.Position = new Avalonia.PixelPoint(area.Right - (int)v.Width, 0);
            var (x, ancho) = (v.Position.X, v.Width);
            Tocar(v, "btnArchivo");
            Assert.Equal(area.Right, v.Position.X + (int)v.Width);
            if (estirado)
            {
                Dispatcher.UIThread.RunJobs();
                Arrastrar(v, new Avalonia.Point(3, 80), new Avalonia.Point(-37, 80));
            }
            Tocar(v, "btnArchivo");
            Assert.Equal(area.Right, v.Position.X + (int)v.Width);
            Assert.Equal(estirado ? x - 40 : x, v.Position.X);
            Assert.Equal(estirado ? ancho + 40 : ancho, v.Width);
        });
    }

    private static void Arrastrar(VentanaPanel v, Avalonia.Point desde, Avalonia.Point hasta)
    {
        v.MouseDown(desde, MouseButton.Left);
        v.MouseMove(hasta);
        v.MouseUp(hasta, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public Task Desde_el_historial_se_abre()
    {
        Suelta("Suelta", Otra);
        var salida = TerminalFalsa();
        return EnPanel(v =>
        {
            AbrirHistorial(v, 1);
            Filas(v).Single().Tocar();
            Assert.Contains($"claude --resume {Otra}", Esperar(salida));
        });
    }

    [Fact]
    public Task Se_borran_varias_con_una_sola_pregunta_y_solo_las_que_se_ven()
    {
        Guardar("Del panel");
        Suelta("Suelta", Otra);
        Suelta("Tercera", "88888888-2222-3333-4444-555555555555");
        return EnPanel(v =>
        {
            AbrirHistorial(v, 3);
            foreach (var f in Filas(v)) f.Tildar(true);
            CajonDe(v).GetLogicalDescendants().OfType<TextBox>().Single().Text = "del";
            Hasta(() => Titulos(v) is ["Del panel"]);
            Assert.Contains(Textos(CajonDe(v)), t => t.StartsWith("1 tildada"));

            CajonDe(v).GetLogicalDescendants().OfType<TextBox>().Single().Text = "";
            Hasta(() => Filas(v).Length == 3);
            Filas(v).Single(f => f.Titulo == "Tercera").Tildar(false);
            Tocar(CajonDe(v).BorrarTildadas);
            Contestar(v, "Borrar las 2");

            Hasta(() => Titulos(v) is ["Tercera"]);
            Assert.Empty(Tarjetas(v));
            Assert.Empty(Datos.Conversaciones());
        });
    }

    [Fact]
    public Task Las_abiertas_se_saltean_y_se_dice()
    {
        Guardar("Abierta");
        SesionAbierta(Sesion);
        Suelta("Suelta", Otra);
        return EnPanel(v =>
        {
            AbrirHistorial(v, 2);
            foreach (var f in Filas(v)) f.Tildar(true);
            Tocar(CajonDe(v).BorrarTildadas);
            Contestar(v, "Borrar las 2");
            Contestar(v, "Entendido");
            Hasta(() => Titulos(v) is ["Abierta"]);
            Assert.Single(Tarjetas(v));
        });
    }

    [Fact]
    public Task Con_el_cajon_abierto_se_recuerda_el_ancho_del_panel_solo()
    {
        Guardar("Charla");
        return EnPanel(v =>
        {
            var ancho = v.Width;
            Tocar(v, "btnHistorial");
            v.Close();
            Assert.Equal(ancho, Preferencias.Leer().Ancho);
        });
    }

    [Fact]
    public Task Colapsar_cierra_el_cajon_y_abrirlo_despliega()
    {
        Guardar("Charla");
        return EnPanel(v =>
        {
            Tocar(v, "btnArchivo");
            Tocar(v, "btnColapsar");
            Assert.False(CajonDe(v).IsVisible);
            Tocar(v, "btnArchivo");
            Assert.True(CajonDe(v).IsVisible);
            Assert.True(v.FindControl<ScrollViewer>("deslizador")!.IsVisible);
        });
    }
}
