using Conversaciones.Nucleo;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]
[assembly: System.Runtime.Versioning.SupportedOSPlatform("linux")]

namespace Conversaciones.Tests;

public abstract class Entorno : IDisposable
{
    protected const string Sesion = "11111111-2222-3333-4444-555555555555";

    private static readonly string[] Variables =
    {
        "HOME", "CLAUDE_CONFIG_DIR", "CONVERSACIONES_DATOS", "XDG_CONFIG_HOME", "XDG_DATA_HOME",
        "XDG_RUNTIME_DIR", "CLAUDE_CODE_SESSION_ID", "TERMINAL", "PATH", "GH_CONFIG_DIR"
    };

    // Con la maquina cargada, arrancar un bash puede tardar varios segundos.
    protected static readonly TimeSpan Paciencia = TimeSpan.FromSeconds(20);

    private readonly string?[] _previas;

    protected string Raiz { get; }
    protected string Casa => Path.Combine(Raiz, "casa");
    protected string DirClaude => Path.Combine(Raiz, "claude");

    protected Entorno()
    {
        _previas = Array.ConvertAll(Variables, Environment.GetEnvironmentVariable);
        Raiz = Path.Combine(Path.GetTempPath(), "hilos-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Casa);
        Directory.CreateDirectory(DirClaude);
        Fijar("HOME", Casa);
        Fijar("CLAUDE_CONFIG_DIR", DirClaude);
        Fijar("CONVERSACIONES_DATOS", Path.Combine(Raiz, "datos", "conversaciones.db"));
        Fijar("XDG_CONFIG_HOME", Path.Combine(Raiz, "config"));
        Fijar("XDG_DATA_HOME", null);
        Fijar("XDG_RUNTIME_DIR", Raiz);
        Fijar("CLAUDE_CODE_SESSION_ID", null);
        Fijar("TERMINAL", null);
        Fijar("GH_CONFIG_DIR", null);
    }

    protected static void Fijar(string nombre, string? valor) => Environment.SetEnvironmentVariable(nombre, valor);

    protected string Carpeta(string nombre) => Directory.CreateDirectory(Path.Combine(Raiz, nombre)).FullName;

    protected string Transcript(string cwd, string sesion, params string[] lineas)
    {
        var dir = Path.Combine(DirClaude, "projects", Nucleo.Transcripts.CarpetaProyecto(cwd));
        Directory.CreateDirectory(dir);
        var f = Path.Combine(dir, sesion + ".jsonl");
        File.WriteAllLines(f, lineas.Length > 0
            ? lineas
            : new[] { $$"""{"type":"user","cwd":"{{cwd}}","sessionId":"{{sesion}}"}""" });
        return f;
    }

    protected static string Barra(string sesion, string porcentaje, int tokens, int ventana = 1000000, string extra = "") =>
        $$"""
        {"session_id":"{{sesion}}","context_window":{"used_percentage":{{porcentaje}},
         "total_input_tokens":{{tokens}},"context_window_size":{{ventana}} }{{extra}} }
        """;

    protected static string Limites(double diario, long renuevaDiario, double semanal, long renuevaSemanal) =>
        FormattableString.Invariant($$"""
        ,"rate_limits":{"five_hour":{"used_percentage":{{diario}},"resets_at":{{renuevaDiario}} },
         "seven_day":{"used_percentage":{{semanal}},"resets_at":{{renuevaSemanal}} } }
        """);

    protected void SesionAbierta(string sesion, string estado = "idle", string nombre = "", string origen = "auto",
                                 string extra = "", int? pid = null, string? inicio = null, string? archivo = null)
    {
        var id = pid ?? Environment.ProcessId;
        var dir = Path.Combine(DirClaude, "sessions");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, (archivo ?? sesion) + ".json"),
            $$"""
            {"pid":{{id}},"sessionId":"{{sesion}}","procStart":"{{inicio ?? Inicio(id)}}","status":"{{estado}}",
             "name":"{{nombre}}","nameSource":"{{origen}}"{{extra}} }
            """);
    }

    private static string Inicio(int pid)
    {
        var stat = File.ReadAllText($"/proc/{pid}/stat");
        return stat[(stat.LastIndexOf(')') + 2)..].Split(' ')[19];
    }

    protected string Ejecutable(string nombre, string cuerpo)
    {
        var exe = Path.Combine(Raiz, nombre);
        File.WriteAllText(exe, "#!/bin/bash\n" + cuerpo + "\n");
        File.SetUnixFileMode(exe, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return exe;
    }

    protected static void Desplegar(string ruta, bool desplegada = true)
    {
        if (Carpetas.Listar().Single(c => c.Ruta == ruta).Desplegada != desplegada) Carpetas.Alternar(ruta);
    }

    protected string TerminalFalsa()
    {
        var salida = Path.Combine(Raiz, "args.txt");
        Fijar("TERMINAL", Ejecutable("terminal-falsa",
            $"printf '%s\\n' \"$PWD\" \"$@\" > '{salida}.tmp'; mv '{salida}.tmp' '{salida}'"));
        return salida;
    }

    protected static string Esperar(string archivo)
    {
        var reloj = Stopwatch.StartNew();
        while (!File.Exists(archivo) && reloj.Elapsed < Paciencia) Thread.Sleep(20);
        return File.ReadAllText(archivo);
    }

    protected static Process Dormido(string? pantalla)
    {
        var psi = new ProcessStartInfo("/usr/bin/sleep", "30");
        psi.Environment.Remove("GNOME_TERMINAL_SCREEN");
        if (pantalla is not null) psi.Environment["GNOME_TERMINAL_SCREEN"] = pantalla;
        var p = Process.Start(psi)!;
        SpinWait.SpinUntil(() => File.ReadAllText($"/proc/{p.Id}/cmdline").StartsWith("/usr/bin/sleep"), 2000);
        return p;
    }

    protected Process EnGnomeTerminal(string pantalla)
    {
        var hijo = Path.Combine(Raiz, "hijo.pid");
        var psi = new ProcessStartInfo(Ejecutable("gnome-terminal-server", $"/usr/bin/sleep 30 & echo $! > '{hijo}.tmp'; mv '{hijo}.tmp' '{hijo}'; wait"));
        psi.Environment["GNOME_TERMINAL_SCREEN"] = pantalla;
        Process.Start(psi)!.Dispose();
        var p = Process.GetProcessById(int.Parse(Esperar(hijo)));
        SpinWait.SpinUntil(() => File.ReadAllText($"/proc/{p.Id}/cmdline").StartsWith("/usr/bin/sleep"), 2000);
        return p;
    }

    public void Dispose()
    {
        for (var i = 0; i < Variables.Length; i++) Fijar(Variables[i], _previas[i]);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(Raiz, true);
        GC.SuppressFinalize(this);
    }
}
