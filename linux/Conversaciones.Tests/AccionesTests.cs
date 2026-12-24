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

public class AccionesTests : EntornoGrafico
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    private static void Tocar(VentanaPanel v, int tarjeta, string icono) =>
        Tocar(Tarjetas(v)[tarjeta].GetLogicalDescendants().OfType<BotonIcono>().Single(b => b.Icono == icono));

    private static T Abierto<T>(VentanaPanel v) where T : Window
    {
        Hasta(() => v.OwnedWindows.OfType<T>().Any());
        return v.OwnedWindows.OfType<T>().Single();
    }

    private static void Contestar(Window dialogo, string boton)
    {
        Tocar(dialogo.GetLogicalDescendants().OfType<Button>().Single(b => b.IsEffectivelyVisible && Equals(b.Content, boton)));
    }

    [Fact]
    public Task Archivar_la_saca_de_la_lista()
    {
        Guardar("Charla");
        return EnPanel(v =>
        {
            Tocar(v, 0, "archivar");
            Hasta(() => Tarjetas(v).Length == 0);
            Assert.Single(Datos.Conversaciones(archivadas: true));
        });
    }

    [Theory]
    [InlineData("Cancelar", 1)]
    [InlineData("Quitar", 0)]
    public Task Quitar_pregunta_antes_y_no_toca_la_charla(string respuesta, int quedan)
    {
        var cwd = Guardar("Charla");
        return EnPanel(v =>
        {
            Tocar(v, 0, "cerrar");
            Contestar(Abierto<Confirmacion>(v), respuesta);
            Hasta(() => Tarjetas(v).Length == quedan);
            Assert.NotNull(Transcripts.RutaTranscript(cwd, Sesion));
        });
    }

    [Theory]
    [InlineData("Cancelar", 1)]
    [InlineData("Borrar", 0)]
    public Task Borrar_pregunta_antes_y_borra_la_charla(string respuesta, int quedan)
    {
        var cwd = Guardar("Charla");
        return EnPanel(v =>
        {
            Tocar(v, 0, "tacho");
            var dialogo = Abierto<Confirmacion>(v);
            Assert.Contains(Sesion + ".jsonl", Textos(dialogo));
            Contestar(dialogo, respuesta);
            Hasta(() => Tarjetas(v).Length == quedan);
            Assert.Equal(quedan, Transcripts.RutaTranscript(cwd, Sesion) is null ? 0 : 1);
        });
    }

    [Fact]
    public Task Borrar_una_abierta_explica_que_hay_que_cerrarla()
    {
        Guardar("Charla");
        SesionAbierta(Sesion);
        return EnPanel(v =>
        {
            Tocar(v, 0, "tacho");
            var dialogo = Abierto<Confirmacion>(v);
            Assert.Contains(Textos(dialogo), t => t.Contains("Cerrala"));
            Contestar(dialogo, "Entendido");
            Assert.Single(Tarjetas(v));
        });
    }

    [Fact]
    public Task Una_recien_abierta_no_se_borra_aunque_Claude_no_avise_todavia()
    {
        Guardar("Charla");
        var salida = TerminalFalsa();
        return EnPanel(v =>
        {
            Tocar(v, Tarjetas(v).Single());
            Esperar(salida);
            Tocar(v, 0, "tacho");
            Contestar(Abierto<Confirmacion>(v), "Entendido");

            Tocar(v, 0, "antena");
            Assert.StartsWith("Ya la estoy abriendo", Pie(v));
        });
    }

    [Fact]
    public Task Si_no_se_puede_respaldar_la_etiqueta_no_se_borra_y_se_dice()
    {
        Guardar("Charla");
        Datos.CrearEtiqueta("cliente", "verde");
        Directory.CreateDirectory(Datos.Ruta + ".bak");
        return EnPanel(v =>
        {
            Tocar(v, 0, "etiqueta");
            var d = Abierto<DialogoEtiquetas>(v);
            Tocar(d.GetLogicalDescendants().OfType<BotonIcono>().Single(b => b.Icono == "tacho"));
            Hasta(() => d.OwnedWindows.Any());
            Contestar(d.OwnedWindows.Single(), "Borrar");
            Hasta(() => d.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.IsVisible && t.Foreground == Estilo.Pincel(Estilo.Rojo)));
            Assert.Single(Datos.Etiquetas());
            Contestar(d, "Listo");
        });
    }

    [Fact]
    public Task Escape_cancela()
    {
        Guardar("Charla");
        return EnPanel(v =>
        {
            Tocar(v, 0, "tacho");
            var dialogo = Abierto<Confirmacion>(v);
            dialogo.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Hasta(() => !v.OwnedWindows.Any());
            Assert.Single(Tarjetas(v));
        });
    }

    [Fact]
    public Task Remote_Control_abre_la_charla_con_su_nombre()
    {
        Guardar("Mi charla");
        var salida = TerminalFalsa();
        return EnPanel(v =>
        {
            Tocar(v, 0, "antena");
            Assert.Contains($"claude --resume {Sesion} --remote-control 'Mi charla'", Esperar(salida));
        });
    }

    [Theory]
    [InlineData("", "/remote-control")]
    [InlineData(",\"bridgeSessionId\":\"abc\"", "celular")]
    public Task Remote_Control_en_una_abierta_explica_que_hacer(string extra, string explica)
    {
        Guardar("Charla");
        SesionAbierta(Sesion, extra: extra);
        return EnPanel(v =>
        {
            Tocar(v, 0, "antena");
            var dialogo = Abierto<Confirmacion>(v);
            Assert.Contains(Textos(dialogo), t => t.Contains(explica));
            Contestar(dialogo, "Entendido");
        });
    }

    [Fact]
    public Task Tocar_un_boton_no_abre_la_charla()
    {
        Guardar("Charla");
        var salida = TerminalFalsa();
        return EnPanel(v =>
        {
            var boton = Tarjetas(v)[0].GetLogicalDescendants().OfType<BotonIcono>().Single(b => b.Icono == "archivar");
            var punto = boton.TranslatePoint(new Point(10, 10), v)!.Value;
            v.MouseDown(punto, MouseButton.Left);
            v.MouseUp(punto, MouseButton.Left);
            Hasta(() => Tarjetas(v).Length == 0);
            Assert.False(File.Exists(salida));
        });
    }

    [Fact]
    public Task Arrastrar_cambia_el_orden_y_lo_guarda()
    {
        Guardar("Primera");
        Guardar("Segunda", Otra);
        return EnPanel(v =>
        {
            var asa = Tarjetas(v)[0].GetLogicalDescendants().OfType<Asa>().Single();
            var desde = asa.TranslatePoint(new Point(5, 7), v)!.Value;
            v.MouseDown(desde, MouseButton.Left);
            for (var y = 0; y <= 120; y += 20) v.MouseMove(desde + new Point(0, y));
            v.MouseUp(desde + new Point(0, 120), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(["Segunda", "Primera"], Tarjetas(v).Select(t => t.Ficha.Titulo));
            Hasta(() => Datos.Conversaciones().First().Titulo == "Segunda");
            Latir(v);
            Assert.Equal(["Segunda", "Primera"], Tarjetas(v).Select(t => t.Ficha.Titulo));
        });
    }

    [Fact]
    public Task Las_etiquetas_se_manejan_desde_la_tarjeta()
    {
        Guardar("Charla");
        return EnPanel(v =>
        {
            Tocar(v, 0, "etiqueta");
            var d = Abierto<DialogoEtiquetas>(v);
            Contestar(d, "Crear");
            Assert.Contains(Textos(d), t => t.Contains("necesita un nombre"));

            d.GetLogicalDescendants().OfType<TextBox>().Single().Text = "cliente";
            Contestar(d, "Crear");
            Contestar(d, "Listo");
            Hasta(() => Textos(Tarjetas(v)[0]).Contains("cliente"));
        });
    }

    [Fact]
    public Task Una_etiqueta_se_edita_se_saca_y_se_borra()
    {
        Guardar("Charla");
        var conv = Datos.Conversaciones().Single();
        Datos.PonerEtiquetas(conv.Id, [Datos.CrearEtiqueta("cliente", "verde")]);
        return EnPanel(v =>
        {
            Tocar(v, 0, "etiqueta");
            var d = Abierto<DialogoEtiquetas>(v);
            BotonIcono Icono(string nombre) => d.GetLogicalDescendants().OfType<BotonIcono>().Single(b => b.Icono == nombre);

            Tocar(Icono("lapiz"));
            d.GetLogicalDescendants().OfType<TextBox>().Single().Text = "proveedor";
            Contestar(d, "Guardar");
            Assert.Equal("proveedor", Datos.Etiquetas().Single().Etiqueta.Nombre);

            var fila = d.GetLogicalDescendants().OfType<Border>().First(b => b.Child is TextBlock { Text: "proveedor" });
            var punto = fila.TranslatePoint(new Point(4, 4), d)!.Value;
            d.MouseDown(punto, MouseButton.Left);
            d.MouseUp(punto, MouseButton.Left);
            Hasta(() => Datos.Etiquetas().Single().Usos == 0);

            Tocar(Icono("tacho"));
            Hasta(() => d.OwnedWindows.Any());
            Contestar(d.OwnedWindows.Single(), "Borrar");
            Hasta(() => Datos.Etiquetas().Count == 0);
            Contestar(d, "Listo");
        });
    }
}
