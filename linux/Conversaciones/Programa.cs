using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Threading;
using Conversaciones.Nucleo;
using Microsoft.Data.Sqlite;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("linux")]

namespace Conversaciones;

internal static class Programa
{
    [STAThread]
    public static void Main(string[] args)
    {
        try { Atender(args); }
        catch (Exception ex) when (ex is DatoInvalido or SqliteException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            Environment.ExitCode = 1;
        }
    }

    private static void Atender(string[] args)
    {
        switch (args.Length > 0 ? args[0] : "")
        {
            case "--verificar": Verificar(); return;
            case "--sesiones": Sesiones(args.Length > 1 ? int.Parse(args[1]) : 10); return;
            case "--lista": Lista(); return;
            case "--esquema": Esquema(); return;
            case "--terminal": TerminalElegida(); return;
            case "--ver": Ver(args.Length > 1 ? args[1] : ""); return;
            // Sin guiones: es un comando, no una opcion del panel.
            case "guardar":
                Console.WriteLine();
                Console.WriteLine("  " + Guardado.Guardar(
                    Environment.CurrentDirectory,
                    args.Length > 1 && !args[1].StartsWith("--") ? args[1] : null,
                    Opcion(args, "--recap"), Opcion(args, "--notas")).Replace("\n", "\n  "));
                return;
            case "borrar": Comandos.Borrar(args[1..]); return;
            case "remoto": Comandos.Remoto(args[1..]); return;
            case "cerrar": Comandos.Cerrar(); return;
            case "estado": Responder(e => Estados.Registrar(e), Opcion(args, "--luego")); return;
            case "vigilar": Responder(e => { if (Vigilante.Atender(e) is { } r) Console.Write(r); }); return;
            case "--integrar": Integrar(Integracion.Instalar, args[1]); return;
            case "--desintegrar": Integrar(_ => Integracion.Quitar()); return;
            case "--abrir":
                Console.WriteLine(Terminal.Abrir(args[1], args[2]) ? "lanzado" : "no pude lanzar la terminal");
                return;
            // El escritorio invoca el binario con la URL como unico argumento:
            // ese es el handler de claudeconv://, no una forma de abrir el panel.
            case var u when u.StartsWith("claudeconv://", StringComparison.OrdinalIgnoreCase):
                Enlace(u);
                return;
            case var o when o.StartsWith("--"):
                Console.Error.WriteLine($"No conozco la opcion {o}");
                Environment.ExitCode = 2;
                return;
            default: AbrirPanel(args); return;
        }
    }

    private static void AbrirPanel(string[] args)
    {
        using var instancia = Instancia.Tomar(
            () => Dispatcher.UIThread.Post(App.MostrarPanel), () => Dispatcher.UIThread.Post(App.CerrarPanel));
        if (instancia is null) return;
        ConstruirApp().StartWithClassicDesktopLifetime(args);
    }

    // Codigo 1 y no 2: con 2 Claude Code frena lo que estaba haciendo.
    private static void Responder(Action<string> atender, string? luego = null)
    {
        var entrada = Console.In.ReadToEnd();
        try { atender(entrada); }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Hilos de Claudio: " + ex.Message);
            Environment.ExitCode = 1;
        }
        if (luego is not null) Environment.ExitCode = Encadenar(luego, entrada);
    }

    private static int Encadenar(string comando, string entrada)
    {
        var psi = new ProcessStartInfo("bash") { RedirectStandardInput = true, UseShellExecute = false };
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add(comando);
        using var p = Process.Start(psi)!;
        try
        {
            p.StandardInput.Write(entrada);
            p.StandardInput.Close();
        }
        catch (IOException) { }
        p.WaitForExit();
        return p.ExitCode;
    }

    private static void Integrar(Action<string> accion, string binario = "")
    {
        try { accion(binario); }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            Environment.ExitCode = 1;
        }
    }

    // Una conversacion entera, notas incluidas. El panel no las muestra a
    // proposito, pero desde la terminal se tienen que poder leer.
    private static void Ver(string id)
    {
        var c = Datos.PorId(id);
        if (c is null) { Console.WriteLine($"no hay ninguna conversacion con id '{id}'"); return; }
        var ctx = Transcripts.DeSesion(c.Cwd, c.Sesion);
        Console.WriteLine($"  {c.Titulo}");
        Console.WriteLine($"    id       : {c.Id}");
        Console.WriteLine($"    proyecto : {c.Proyecto}{(c.Rama is null ? "" : $"  ({c.Rama})")}");
        Console.WriteLine($"    carpeta  : {c.Cwd}");
        Console.WriteLine($"    sesion   : {c.Sesion}");
        Console.WriteLine($"    fecha    : {c.Fecha}");
        if (ctx.Hay)
            Console.WriteLine($"    contexto : {ctx.Texto}");
        if (c.Recap is { Length: > 0 }) Console.WriteLine($"    recap    : {c.Recap}");
        if (Datos.Notas(c.Id) is { Length: > 0 } n) Console.WriteLine($"    notas    : {n}");
    }

    // El valor de una opcion --algo, o null si no vino.
    private static string? Opcion(string[] args, string nombre)
    {
        var i = Array.IndexOf(args, nombre);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    // UsePlatformDetect elige el backend solo: X11 en Linux (tambien bajo
    // XWayland en una sesion Wayland), Win32 en Windows.
    public static AppBuilder ConstruirApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();

    // Arma la ventana SIN mostrarla y dice como quedo. Un error de XAML no se ve
    // al compilar, solo al correr: esto lo saca a la luz desde una terminal.
    private static void Verificar()
    {
        ConstruirApp().SetupWithoutStarting();
        var v = new VentanaPanel();
        Console.WriteLine($"ventana ok  {v.Width}x{v.Height}  topmost={v.Topmost}  " +
                          $"decoraciones={v.WindowDecorations}  enBarra={v.ShowInTaskbar}  " +
                          $"transparencia={v.ActualTransparencyLevel}");
    }

    // Las sesiones que hay en disco, esten guardadas o no. Sirve para comparar
    // numero por numero contra la version de Windows sin abrir ninguna ventana.
    private static void Sesiones(int cuantas)
    {
        Console.WriteLine($"raiz: {Transcripts.RaizProyectos}");
        if (!Directory.Exists(Transcripts.RaizProyectos))
        {
            Console.WriteLine("no existe: no hay transcripts de Claude Code en esta cuenta");
            return;
        }

        foreach (var f in Transcripts.Todos().Take(cuantas))
        {
            var c = Transcripts.DeTranscript(f.FullName);
            var uso = c.Hay ? c.Texto : "sin datos de contexto";
            Console.WriteLine($"{f.Name[..8]}  {f.LastWriteTime:dd/MM HH:mm}  {uso}");
            if (c.Recap is { Length: > 0 } r)
                Console.WriteLine($"          {(r.Length > 90 ? r[..90] : r)}");
        }
    }

    // claudeconv://abrir?id=<slug>[&remoto=1]
    //
    // SEGURIDAD: de la URL solo se acepta un id contra lista blanca y el flag
    // remoto comparado contra el literal "1". La carpeta y el uuid salen de la
    // base local, que es de confianza, y el comando esta fijo en Terminal.
    private static void Enlace(string url)
    {
        var m = System.Text.RegularExpressions.Regex.Match(url, "id=([^&/]+)");
        var id = m.Success ? Uri.UnescapeDataString(m.Groups[1].Value) : "";
        if (!System.Text.RegularExpressions.Regex.IsMatch(id, "^[A-Za-z0-9._-]{1,64}$"))
        {
            Console.Error.WriteLine($"URL sin un id valido: {url}");
            Environment.ExitCode = 1;
            return;
        }

        var c = Datos.PorId(id);
        if (c is null)
        {
            Console.Error.WriteLine($"No hay ninguna conversacion con id '{id}' en el panel");
            Environment.ExitCode = 1;
            return;
        }

        var remoto = System.Text.RegularExpressions.Regex.IsMatch(url, "[?&]remoto=1(&|$)");
        if (!Terminal.Abrir(c.Cwd, c.Sesion, remoto))
        {
            Console.Error.WriteLine("No encontre ninguna terminal para abrirla: " +
                                    string.Join(", ", Terminal.Soportadas()));
            Environment.ExitCode = 1;
        }
    }

    // Que terminal se va a usar y con que argumentos, SIN abrirla. En Linux no
    // hay una sola terminal, asi que conviene poder ver cual gano.
    private static void TerminalElegida()
    {
        var exe = Terminal.Cual();
        if (exe is null)
        {
            Console.WriteLine("no hay ninguna terminal instalada de las que conozco:");
            Console.WriteLine("  " + string.Join(", ", Terminal.Soportadas()));
            return;
        }
        Console.WriteLine("terminal: " + exe);
        var plan = Terminal.Preparar("/home/ana/mi proyecto", "11111111-2222-3333-4444-555555555555");
        if (plan is { } p)
            Console.WriteLine("lanzaria: " + p.Exe + " " + string.Join(" ", p.Args.Select(a => a.Contains(' ') ? "\"" + a + "\"" : a)));
    }

    // El esquema tal como quedo en disco. Comparable contra el de Windows:
    // si las dos bases no son iguales, los datos dejan de ser intercambiables.
    private static void Esquema()
    {
        Datos.Inicializar();
        foreach (var linea in Datos.Esquema()) Console.WriteLine(linea);
    }

    // Lo que va a mostrar el panel: las conversaciones GUARDADAS, con su
    // contexto al dia. Es la misma lectura que hara la ventana.
    private static void Lista()
    {
        Console.WriteLine($"base: {Datos.Ruta}");
        Datos.Inicializar();
        var todas = Datos.Conversaciones();
        if (todas.Count == 0)
        {
            Console.WriteLine("la base esta vacia: todavia no hay conversaciones guardadas");
            return;
        }

        foreach (var c in todas)
        {
            var ctx = Transcripts.DeSesion(c.Cwd, c.Sesion);
            var uso = ctx.Porcentaje is { } p ? $"{p,5:0.#}%" : "     -";
            var etiquetas = c.Etiquetas.Count > 0
                ? "  [" + string.Join(" ", c.Etiquetas.Select(e => e.Nombre)) + "]"
                : "";
            Console.WriteLine($"{uso}  {c.Titulo}{etiquetas}");
            Console.WriteLine($"        {c.Proyecto ?? "-"}  ·  {c.Id}");
            if ((c.Recap ?? ctx.Recap) is { Length: > 0 } r)
                Console.WriteLine($"        {(r.Length > 88 ? r[..88] : r)}");
        }
        Console.WriteLine($"\n{todas.Count} conversacion{(todas.Count == 1 ? "" : "es")}");
    }
}
