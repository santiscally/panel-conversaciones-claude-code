using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class CarpetasEnPanelTests : EntornoGrafico
{
    private static string Id(int n) => $"{n}{n}{n}{n}{n}{n}{n}{n}-2222-3333-4444-555555555555";

    private string ConCharlas(string nombre, int cuantas, bool desplegada, int desde = 1)
    {
        var cwd = Carpeta(nombre);
        for (var i = desde; i < desde + cuantas; i++)
            File.SetLastWriteTimeUtc(Transcript(cwd, Id(i), $$"""{"type":"user","cwd":"{{cwd}}"}""",
                $$"""{"type":"last-prompt","lastPrompt":"pedido {{i}}"}"""), DateTime.UtcNow.AddDays(-i));
        Carpetas.Agregar(cwd);
        Desplegar(cwd, desplegada);
        return cwd;
    }

    private static Fila[] Filas(GrupoCarpeta g) => g.GetLogicalDescendants().OfType<Fila>().ToArray();

    private static string[] Titulos(GrupoCarpeta g) => Filas(g).Select(f => f.Titulo).ToArray();

    private static BotonIcono Boton(ILogical donde, string icono) =>
        donde.GetLogicalDescendants().OfType<BotonIcono>().Single(b => b.Icono == icono && b.IsVisible);

    private static Control Cabecera(GrupoCarpeta g) => (Control)g.Children[0];

    private static T Abierto<T>(VentanaPanel v) where T : Window
    {
        Hasta(() => v.OwnedWindows.OfType<T>().Any());
        return v.OwnedWindows.OfType<T>().Single();
    }

    private static void Contestar(Window d, string boton) =>
        Tocar(d.GetLogicalDescendants().OfType<Button>().Single(b => b.Content as string == boton));

    [Fact]
    public Task Cada_carpeta_es_una_fila_con_nombre_cantidad_y_mas()
    {
        var p = ConCharlas("p", 3, false);
        Carpetas.Renombrar(p, "Finanzas");

        return EnPanel(v =>
        {
            var g = Grupos(v)[1];
            Assert.Equal(new[] { "casa", "Finanzas" }, Grupos(v).Select(x => Textos(x)[0]));
            Assert.Contains("3", Textos(g));
            Assert.Empty(Filas(g));
            Assert.True(Boton(g, "mas").IsVisible);
            Assert.StartsWith("3 conversaciones", Pie(v));
        });
    }

    [Fact]
    public Task El_mas_de_la_carpeta_empieza_un_chat_ahi()
    {
        var p = ConCharlas("p", 0, false);
        var salida = TerminalFalsa();

        return EnPanel(v =>
        {
            Tocar(Boton(Grupos(v)[1], "mas"));

            Assert.StartsWith(p + "\n", Esperar(salida));
        });
    }

    [Fact]
    public Task Un_doble_click_en_el_mas_empieza_uno_solo()
    {
        ConCharlas("p", 0, false);
        var salida = Path.Combine(Raiz, "veces.txt");
        Fijar("TERMINAL", Ejecutable("cuenta", $"echo una >> '{salida}'"));

        return EnPanel(v =>
        {
            var mas = Boton(Grupos(v)[1], "mas");
            Tocar(mas);
            Tocar(mas);
            Esperar(salida);
            System.Threading.Thread.Sleep(300);

            Assert.Single(File.ReadAllLines(salida));
        });
    }

    [Fact]
    public Task Una_agregada_desde_el_menu_aparece_enseguida()
    {
        var p = Carpeta("p");

        return EnPanel(v =>
        {
            ((MenuNuevo)v.FindControl<Button>("btnNuevo")!.Flyout!).Sumar(p);
            Hasta(() => Grupos(v).Length == 2);

            ((MenuNuevo)v.FindControl<Button>("btnNuevo")!.Flyout!).Sumar(Path.Combine(Raiz, "nada"));
            Assert.Contains("no existe", Pie(v));
        });
    }

    [Fact]
    public Task Desde_la_fila_se_borra_la_que_se_ve()
    {
        ConCharlas("p", 2, true);

        return EnPanel(v =>
        {
            Tocar(Boton(Filas(Grupos(v)[1])[1], "tacho"));
            var d = Abierto<Confirmacion>(v);
            Assert.Contains("pedido 2", Textos(d));
            Contestar(d, "Borrar");

            Hasta(() => Titulos(Grupos(v)[1]).SequenceEqual(["pedido 1"]));
            Assert.Equal(Id(1), Historial.Leer().Single().Sesion);
        });
    }

    [Fact]
    public Task Cuando_otra_se_abre_las_filas_se_acomodan_sin_rehacerse()
    {
        ConCharlas("p", 3, true);

        return EnPanel(v =>
        {
            var sueltas = 0;
            foreach (var f in Filas(Grupos(v)[1])) f.DetachedFromVisualTree += (_, _) => sueltas++;
            SesionAbierta(Id(3));
            Latir(v);

            Assert.Equal(new[] { "pedido 3", "pedido 1", "pedido 2" }, Titulos(Grupos(v)[1]));
            Assert.Equal(0, sueltas);
        });
    }

    [Fact]
    public Task Fijar_el_panel_no_apaga_el_borde_de_la_que_trabaja()
    {
        ConCharlas("p", 1, true);
        SesionAbierta(Id(1));

        return EnPanel(v =>
        {
            Latir(v);
            SesionAbierta(Id(1), "busy");
            Latir(v);
            Tocar(v, "btnCandado");

            Assert.True(Filas(Grupos(v)[1]).Single().GetLogicalDescendants().OfType<Halo>().Single().IsVisible);
        });
    }

    [Fact]
    public async Task Tocar_la_fila_la_despliega_y_queda_asi()
    {
        ConCharlas("p", 2, false);
        await EnPanel(v =>
        {
            Tocar(v, Cabecera(Grupos(v)[1]));
            Hasta(() => Filas(Grupos(v)[1]).Length == 2);
        });
        await EnPanel(v =>
        {
            Assert.Equal(new[] { "pedido 1", "pedido 2" }, Titulos(Grupos(v)[1]));
            Tocar(v, Cabecera(Grupos(v)[1]));
            Hasta(() => Filas(Grupos(v)[1]).Length == 0);
            Assert.False(Carpetas.Listar()[1].Desplegada);
        });
    }

    [Fact]
    public Task Desplegada_muestra_cinco_y_un_ver_todas()
    {
        ConCharlas("p", 7, true);

        return EnPanel(v =>
        {
            var g = Grupos(v)[1];
            Assert.Equal(5, Filas(g).Length);

            Tocar(g.GetLogicalDescendants().OfType<Button>().Single(b => b.Content as string == "Ver las 7"));
            Assert.Equal(7, Filas(g).Length);
            Latir(v);
            Assert.Equal(7, Filas(g).Length);

            Tocar(g.GetLogicalDescendants().OfType<Button>().Single(b => b.Content as string == "Ver menos"));
            Assert.Equal(5, Filas(g).Length);
        });
    }

    [Fact]
    public Task Plegada_se_siguen_viendo_las_abiertas_y_si_trabajan()
    {
        ConCharlas("p", 3, false);
        SesionAbierta(Id(3), "busy");

        return EnPanel(v =>
        {
            var fila = Assert.Single(Filas(Grupos(v)[1]));
            Assert.Equal("pedido 3", fila.Titulo);
            Assert.True(fila.GetLogicalDescendants().OfType<Halo>().Single().IsVisible);

            SesionAbierta(Id(3));
            Latir(v);
            Assert.False(fila.GetLogicalDescendants().OfType<Halo>().Single().IsVisible);
        });
    }

    [Fact]
    public Task Una_sin_guardar_se_abre_y_se_guarda_desde_su_fila()
    {
        ConCharlas("p", 1, true);
        var salida = TerminalFalsa();

        return EnPanel(v =>
        {
            Tocar(v, Filas(Grupos(v)[1]).Single());
            Assert.Contains("claude --resume " + Id(1), Esperar(salida));

            Tocar(Boton(Grupos(v)[1], "guardar"));
            Hasta(() => Tarjetas(v).Length == 1);
            Assert.Empty(Filas(Grupos(v)[1]));
            Assert.DoesNotContain("pedido", Datos.Conversaciones().Single().Titulo);
        });
    }

    [Fact]
    public Task Si_la_charla_se_mudo_la_fila_la_abre_en_su_carpeta_de_ahora()
    {
        var p = ConCharlas("p", 1, true);
        var salida = TerminalFalsa();

        return EnPanel(v =>
        {
            var f = Transcripts.RutaTranscript(p, Id(1))!;
            var fecha = File.GetLastWriteTimeUtc(f);
            File.WriteAllText(f, File.ReadAllText(f).Replace(p, Carpeta("p/adentro")));
            File.SetLastWriteTimeUtc(f, fecha);
            Latir(v);

            Tocar(v, Filas(Grupos(v)[1]).Single());
            Assert.StartsWith(p + "/adentro\n", Esperar(salida));
        });
    }

    [Fact]
    public Task Quitar_lo_guardado_la_deja_como_fila_simple()
    {
        Guardar("Charla");

        return EnPanel(v =>
        {
            Tocar(Boton(Tarjetas(v).Single(), "cerrar"));
            Contestar(Abierto<Confirmacion>(v), "Quitar");

            Hasta(() => Tarjetas(v).Length == 0 && Filas(Grupos(v)[1]).Length == 1);
        });
    }

    [Theory]
    [InlineData("Guardar", "Plata")]
    [InlineData("Cancelar", "p")]
    public Task Se_le_cambia_el_nombre(string boton, string queda)
    {
        ConCharlas("p", 0, false);

        return EnPanel(v =>
        {
            Tocar(Boton(Grupos(v)[1], "lapiz"));
            var d = Abierto<DialogoNombre>(v);
            d.GetLogicalDescendants().OfType<TextBox>().Single().Text = "Plata";
            Contestar(d, boton);

            Hasta(() => Textos(Grupos(v)[1])[0] == queda && !v.OwnedWindows.Any());
            Assert.Equal(queda, Carpetas.Listar()[1].Nombre);
        });
    }

    [Fact]
    public Task Quitar_una_carpeta_no_borra_sus_charlas_y_la_home_no_se_quita()
    {
        var p = ConCharlas("p", 2, true);

        return EnPanel(v =>
        {
            Assert.DoesNotContain(Grupos(v)[0].GetLogicalDescendants().OfType<BotonIcono>(), b => b.Icono == "cerrar" && b.IsVisible);
            Tocar(Boton(Grupos(v)[1], "cerrar"));
            Contestar(Abierto<Confirmacion>(v), "Quitar");

            Hasta(() => Grupos(v).Length == 1);
            Assert.Equal(2, Historial.Leer().Count(c => c.Cwd == p));
        });
    }

    [Fact]
    public Task Arrastrar_cambia_el_orden_de_las_carpetas_y_lo_guarda()
    {
        var p = ConCharlas("p", 0, false);

        return EnPanel(v =>
        {
            Arrastrar(v, Grupos(v)[1], -60);

            Hasta(() => Carpetas.Listar()[0].Ruta == p);
            Latir(v);
            Assert.Equal(new[] { p, Casa }, Grupos(v).Select(g => g.Clave));
        });
    }

    [Fact]
    public Task Una_desplegada_se_baja_sin_arrastrarla_todo_su_alto()
    {
        var p = ConCharlas("p", 5, true);
        var q = ConCharlas("q", 0, false);

        return EnPanel(v =>
        {
            Assert.True(Grupos(v)[1].Bounds.Height > 200);
            Arrastrar(v, Grupos(v)[1], 60);

            Hasta(() => Carpetas.Listar().Select(c => c.Ruta).SequenceEqual([Casa, q, p]));
        });
    }

    private static void Arrastrar(VentanaPanel v, GrupoCarpeta g, int cuanto)
    {
        var desde = Fijo(v, g.GetLogicalDescendants().OfType<Asa>().Single(), new Point(5, 7));
        v.MouseDown(desde, MouseButton.Left);
        for (var paso = 1; paso <= 6; paso++) v.MouseMove(desde + new Point(0, cuanto * paso / 6d));
        v.MouseUp(desde + new Point(0, cuanto), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public Task Una_que_ya_no_existe_avisa_y_no_deja_empezar()
    {
        Directory.Delete(ConCharlas("p", 0, true));

        return EnPanel(v =>
        {
            Assert.Contains("ya no existe", Textos(Grupos(v)[1]));
            Assert.DoesNotContain(Grupos(v)[1].GetLogicalDescendants().OfType<BotonIcono>(), b => b.Icono == "mas" && b.IsVisible);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Una_vacia_lo_dice_salvo_fijado(bool fijado)
    {
        ConCharlas("p", 0, true);
        new Preferencias { Bloqueado = fijado }.Guardar();

        return EnPanel(v => Assert.Equal(!fijado,
            Grupos(v)[1].GetLogicalDescendants().OfType<TextBlock>().Any(t => t.IsVisible && t.Text!.StartsWith("Todavía no hay charlas"))));
    }

    [Fact]
    public Task Una_lista_rota_muestra_la_home_y_lo_dice()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Archivo)!);
        File.WriteAllText(Carpetas.Archivo, "[roto");

        return EnPanel(v =>
        {
            Assert.Equal(Casa, Assert.Single(Grupos(v)).Clave);
            Assert.Contains("carpetas.json", Pie(v));
            File.Delete(Carpetas.Archivo);
            Latir(v);
            Assert.StartsWith("0 conversaciones", Pie(v));
        });
    }

    [Fact]
    public Task Guardar_una_de_otra_carpeta_dice_donde_verla()
    {
        var suelta = Carpeta("suelta");
        Transcript(suelta, Sesion);

        return EnPanel(v =>
        {
            Assert.DoesNotContain(Grupos(v), g => Filas(g).Length > 0);
            ((IAcciones)v).Sumar(Historial.Leer().Single());

            Hasta(() => Pie(v).Contains("agregá su carpeta"));
            Assert.Empty(Tarjetas(v));
            Assert.Single(Datos.Conversaciones());
        });
    }
}
