using System;
using System.IO;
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
        "XDG_RUNTIME_DIR", "CLAUDE_CODE_SESSION_ID", "TERMINAL"
    };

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

    protected static string Barra(string sesion, string porcentaje, int tokens, int ventana = 1000000) =>
        $$"""
        {"session_id":"{{sesion}}","context_window":{"used_percentage":{{porcentaje}},
         "total_input_tokens":{{tokens}},"context_window_size":{{ventana}} } }
        """;

    public void Dispose()
    {
        for (var i = 0; i < Variables.Length; i++) Fijar(Variables[i], _previas[i]);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(Raiz, true);
        GC.SuppressFinalize(this);
    }
}
