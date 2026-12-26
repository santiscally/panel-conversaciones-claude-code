using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public static class AppDePrueba
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public abstract class EntornoGrafico : Entorno
{
    private static readonly HeadlessUnitTestSession Escritorio = HeadlessUnitTestSession.StartNew(typeof(AppDePrueba));

    protected static Task EnPanel(Action<VentanaPanel> prueba) => Escritorio.Dispatch(() =>
    {
        var v = new VentanaPanel();
        v.Show();
        Dispatcher.UIThread.RunJobs();
        prueba(v);
        v.Close();
    }, CancellationToken.None);

    protected static void Tocar(Button b)
    {
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    protected static void Tocar(VentanaPanel v, string boton) => Tocar(v.FindControl<Button>(boton)!);

    internal static Tarjeta[] Tarjetas(VentanaPanel v) => v.GetLogicalDescendants().OfType<Tarjeta>().ToArray();

    // El panel entra agrandandose, y Avalonia no toma como click uno que se corrio: se lo agranda desde ese punto.
    protected static Point Fijo(VentanaPanel v, Control t, Point en)
    {
        var fondo = v.FindControl<Border>("fondo")!;
        var ahi = t.TranslatePoint(en, fondo)!.Value;
        fondo.RenderTransformOrigin = new RelativePoint(ahi, RelativeUnit.Absolute);
        return fondo.TranslatePoint(ahi, v)!.Value;
    }

    internal static void Tocar(VentanaPanel v, Control t)
    {
        var punto = Fijo(v, t, new Point(20, 14));
        v.MouseDown(punto, MouseButton.Left);
        v.MouseUp(punto, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    internal static GrupoCarpeta[] Grupos(VentanaPanel v) => v.GetLogicalDescendants().OfType<GrupoCarpeta>().ToArray();

    protected static string[] Textos(ILogical desde) =>
        desde.GetLogicalDescendants().OfType<TextBlock>()
            .Select(t => t.Inlines is { Count: > 0 } i ? i.Text! : t.Text ?? "").ToArray();

    protected static void Latir(VentanaPanel v)
    {
        var latido = v.Latir();
        while (!latido.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(2);
        }
        latido.GetAwaiter().GetResult();
    }

    protected static void Hasta(Func<bool> condicion, Func<string>? contexto = null)
    {
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        while (!condicion() && reloj.Elapsed < Paciencia)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }
        Assert.True(condicion(), contexto?.Invoke());
    }

    protected static string Pie(VentanaPanel v) => v.FindControl<TextBlock>("pie")!.Text!;

    protected string Guardar(string titulo, string sesion = Sesion, string? recap = "recap")
    {
        var cwd = Carpeta("p");
        Transcript(cwd, sesion);
        Datos.Guardar(titulo, cwd, sesion, "p", null, recap, 0);
        Carpetas.Agregar(cwd);
        Desplegar(cwd, true);
        return cwd;
    }
}

public class PanelTests : EntornoGrafico
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    private string EscritorioFalso(int codigo)
    {
        var salida = Path.Combine(Raiz, "gdbus.txt");
        Ejecutable("gdbus", $"echo activada > '{salida}'; exit {codigo}");
        Fijar("PATH", Raiz + ":/usr/bin:/bin");
        return salida;
    }

    [Fact]
    public Task Vacio_explica_como_empezar() => EnPanel(v =>
        Assert.Contains(Textos(v), t => t.StartsWith("Todavía no hay charlas")));

    [Fact]
    public Task La_tarjeta_muestra_lo_que_informa_Claude()
    {
        Guardar("Charla", recap: "Estamos con esto.");
        Estados.Registrar(Barra(Sesion, "35", 140200));

        return EnPanel(v =>
        {
            var textos = Textos(Tarjetas(v).Single());
            Assert.Contains("Charla", textos);
            Assert.Contains("recap: Estamos con esto.", textos);
            Assert.Contains("35%  ·  140.2k tokens", textos);
            Assert.StartsWith("1 conversación  ·  ", Pie(v));
        });
    }

    [Fact]
    public Task La_cuota_se_ve_arriba()
    {
        var luego = DateTimeOffset.Now.AddHours(1).ToUnixTimeSeconds();
        Estados.Registrar(Barra(Sesion, "35", 1000, extra: Limites(12.5, luego, 64, DateTimeOffset.Now.ToUnixTimeSeconds() - 5)));

        return EnPanel(v =>
        {
            var textos = Textos(v.FindControl<PanelCuota>("cuota")!);
            Assert.Contains("diario 12.5%", textos);
            Assert.Contains($"↻ {DateTimeOffset.FromUnixTimeSeconds(luego).ToLocalTime():HH:mm}", textos);
            Assert.Contains("semanal –", textos);
        });
    }

    [Fact]
    public Task El_borde_se_enciende_mientras_Claude_trabaja_sin_rehacer_la_tarjeta()
    {
        Guardar("Charla");
        SesionAbierta(Sesion, "idle");

        return EnPanel(v =>
        {
            var tarjeta = Tarjetas(v).Single();
            Assert.False(tarjeta.Trabajando);

            SesionAbierta(Sesion, "busy");
            Latir(v);

            Assert.Same(tarjeta, Tarjetas(v).Single());
            Assert.True(tarjeta.Trabajando);
        });
    }

    [Fact]
    public Task Un_dato_nuevo_se_ve_sin_rehacer_las_tarjetas()
    {
        Guardar("Una");
        Guardar("Otra", Otra);

        return EnPanel(v =>
        {
            var antes = Tarjetas(v);
            Estados.Registrar(Barra(Otra, "61", 244000));
            Latir(v);

            Assert.Equal(antes, Tarjetas(v));
            Assert.Contains("61%  ·  244k tokens", Textos(antes.Single(t => t.Ficha.Titulo == "Otra")));
        });
    }

    [Fact]
    public Task Al_borrarse_una_conversacion_se_va_su_tarjeta()
    {
        Guardar("Una");

        return EnPanel(v =>
        {
            File.Delete(Datos.Ruta);
            File.Delete(Datos.Ruta + "-wal");
            File.Delete(Datos.Ruta + "-shm");
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Latir(v);

            Assert.Empty(Tarjetas(v));
        });
    }

    [Fact]
    public Task Tocar_una_charla_cerrada_la_abre_una_sola_vez()
    {
        Guardar("Charla");
        var salida = TerminalFalsa();

        return EnPanel(v =>
        {
            Tocar(v, Tarjetas(v).Single());
            Assert.Contains("claude --resume " + Sesion, Esperar(salida));
            File.Delete(salida);

            Tocar(v, Tarjetas(v).Single());
            Thread.Sleep(200);
            Assert.False(File.Exists(salida));
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Tocar_una_charla_abierta_trae_su_terminal_o_avisa(int codigo)
    {
        Guardar("Charla");
        var terminal = TerminalFalsa();
        var frente = EscritorioFalso(codigo);
        using var claude = EnGnomeTerminal("/org/gnome/Terminal/screen/10ab43f0_6672_4898_b20f_46a946f56069");
        SesionAbierta(Sesion, pid: claude.Id);

        await EnPanel(v =>
        {
            Tocar(v, Tarjetas(v).Single());

            Hasta(() => File.Exists(frente));
            Hasta(() => codigo != 0 == Pie(v).StartsWith("Ya está abierta"), () => Pie(v));
            Assert.False(File.Exists(terminal));
        });
        claude.Kill();
    }

    [Fact]
    public Task Sin_terminales_avisa_en_el_pie()
    {
        Guardar("Charla");
        Fijar("PATH", Raiz);

        return EnPanel(v =>
        {
            Tocar(v, Tarjetas(v).Single());
            Assert.StartsWith("No pude abrir una terminal", Pie(v));
        });
    }

    [Fact]
    public Task Un_chat_del_mas_aparece_al_escribirle()
    {
        var cwd = Carpeta("nuevo");
        Nuevas.Anotar(Sesion, cwd);
        Carpetas.Agregar(cwd);
        SesionAbierta(Sesion);

        return EnPanel(v =>
        {
            Assert.Empty(Tarjetas(v));
            Transcript(cwd, Sesion);
            Latir(v);
            Assert.Single(Tarjetas(v));
        });
    }

    [Fact]
    public Task Un_error_pasajero_no_borra_las_tarjetas()
    {
        Guardar("Charla");

        return EnPanel(v =>
        {
            Directory.CreateDirectory(Path.Combine(Raiz, "aparte"));
            File.Move(Datos.Ruta, Path.Combine(Raiz, "aparte", "base"));
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.CreateDirectory(Datos.Ruta);
            Latir(v);

            Assert.Single(Tarjetas(v));
            Assert.StartsWith("No pude leer las conversaciones", Pie(v));

            Directory.Delete(Datos.Ruta);
            File.Move(Path.Combine(Raiz, "aparte", "base"), Datos.Ruta);
            Latir(v);
            Assert.Single(Tarjetas(v));
        });
    }

    [Fact]
    public Task Una_base_ilegible_lo_dice_en_la_lista()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Datos.Ruta)!);
        File.WriteAllText(Datos.Ruta, new string('x', 4096));

        return EnPanel(v => Assert.Contains(Textos(v), t => t.StartsWith("No pude leer las conversaciones")));
    }
}
