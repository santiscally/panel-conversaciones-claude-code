using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Conversaciones.Nucleo;

/// <summary>El contexto de una sesion. El porcentaje es el que informa Claude Code; si no lo informo, no hay.</summary>
public sealed record Contexto(int Tokens, double? Porcentaje, string? Recap)
{
    public static readonly Contexto Vacio = new(0, null, null);

    public bool Hay => Tokens > 0;

    public string Texto =>
        (Porcentaje is { } p ? p.ToString("0.#", CultureInfo.InvariantCulture) + "%  ·  " : "") +
        Transcripts.FormatoTokens(Tokens) + " tokens";
}

/// <summary>
/// Lee los transcripts de Claude Code: el recap y los tokens del ultimo turno.
/// </summary>
public static class Transcripts
{
    // Claude Code respeta CLAUDE_CONFIG_DIR; respetarla tambien deja probar esto
    // contra otra carpeta sin tocar la de verdad.
    public static string DirClaude =>
        Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } d
            ? d
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");

    public static string RaizProyectos => Path.Combine(DirClaude, "projects");

    private static readonly string[] Campos =
        { "input_tokens", "cache_creation_input_tokens", "cache_read_input_tokens", "output_tokens" };

    private static readonly ConcurrentDictionary<string, (string Sello, Contexto Valor)> Cache = new();

    /// <summary>"/home/ana/mi proyecto" a "-home-ana-mi-proyecto". Todo lo que no
    /// es alfanumerico pasa a guion: es la regla de Claude Code.</summary>
    public static string CarpetaProyecto(string cwd) =>
        Regex.Replace(cwd.TrimEnd('/'), "[^A-Za-z0-9]", "-");

    public static string? RutaTranscript(string cwd, string sesion)
    {
        var f = Path.Combine(RaizProyectos, CarpetaProyecto(cwd), sesion + ".jsonl");
        return File.Exists(f) ? f : null;
    }

    /// <summary>Donde vive una sesion, sin importar desde que carpeta se pregunte.</summary>
    public static (string Cwd, string Archivo)? Ubicar(string sesion)
    {
        if (!Guid.TryParseExact(sesion, "D", out _) || !Directory.Exists(RaizProyectos)) return null;
        foreach (var dir in Directory.EnumerateDirectories(RaizProyectos))
        {
            var f = Path.Combine(dir, sesion + ".jsonl");
            if (File.Exists(f) && CwdDe(f, Path.GetFileName(dir)) is { } cwd) return (cwd, f);
        }
        return null;
    }

    internal static string? CwdDe(string transcript, string carpeta, int lineas = int.MaxValue)
    {
        string? primera = null;
        foreach (var linea in File.ReadLines(transcript).Take(lineas).Where(l => l.Contains("\"cwd\"")))
        {
            try
            {
                using var doc = JsonDocument.Parse(linea);
                if (Estados.Texto(doc.RootElement, "cwd") is not { } cwd) continue;
                if (CarpetaProyecto(cwd) == carpeta) return cwd;
                primera ??= cwd;
            }
            catch (JsonException) { }
        }
        return primera;
    }

    /// <summary>La cola del archivo, por seek. Leer entero un .jsonl de megas en
    /// cada refresco no es opcion; la primera linea sale partida y se descarta.</summary>
    public static List<string> Cola(string ruta, int bytes = 524288)
    {
        try
        {
            using var fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var desde = Math.Max(0, fs.Length - bytes);
            fs.Seek(desde, SeekOrigin.Begin);
            var buf = new byte[fs.Length - desde];
            var leidos = fs.Read(buf, 0, buf.Length);
            if (leidos <= 0) return new List<string>();
            var lineas = Encoding.UTF8.GetString(buf, 0, leidos).Split('\n').ToList();
            if (desde > 0 && lineas.Count > 1) lineas.RemoveAt(0);
            return lineas.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        }
        catch { return new List<string>(); }
    }

    public static Contexto DeSesion(string cwd, string sesion)
    {
        var f = RutaTranscript(cwd, sesion);
        return f is null ? Contexto.Vacio : DeTranscript(f);
    }

    public static Contexto DeTranscript(string f)
    {
        var leido = LeerTranscript(f);
        if (Estados.Leer(Path.GetFileNameWithoutExtension(f)) is not { } e) return leido;
        return leido with { Tokens = e.Tokens, Porcentaje = e.Porcentaje > 0 ? e.Porcentaje : null };
    }

    private static Contexto LeerTranscript(string f)
    {
        var fi = new FileInfo(f);
        // Mientras el archivo no cambie, el contexto tampoco: de N conversaciones
        // normalmente solo una esta trabajando.
        var sello = fi.LastWriteTimeUtc.Ticks + "|" + fi.Length;
        if (Cache.TryGetValue(f, out var guardado) && guardado.Sello == sello) return guardado.Valor;

        var cola = Cola(f);
        if (cola.Count == 0) return Contexto.Vacio;

        // El recap sale de la cola COMPLETA: en una charla con mucha herramienta,
        // las ultimas lineas pueden ser puros resultados y ningun last-prompt.
        string? recap = null;
        for (var i = cola.Count - 1; i >= 0; i--)
        {
            if (!cola[i].Contains("\"type\":\"last-prompt\"")) continue;
            try
            {
                var texto = JsonDocument.Parse(cola[i]).RootElement.GetProperty("lastPrompt").GetString();
                if (!string.IsNullOrWhiteSpace(texto))
                {
                    recap = Regex.Replace(texto, @"\s+", " ").Trim();
                    if (recap.Length > 200) recap = recap.Substring(0, 200);
                }
            }
            catch { }
            break;
        }

        var lineas = cola.Count > 60 ? cola.GetRange(cola.Count - 60, 60) : cola;

        JsonElement? usage = null;
        for (var i = lineas.Count - 1; i >= 0; i--)
        {
            var l = lineas[i];
            if (!l.Contains("\"type\":\"assistant\"") || !l.Contains("\"usage\"")) continue;
            // Los subagentes tienen su propio contexto chico: no es el de la charla.
            if (l.Contains("\"isSidechain\":true")) continue;
            try
            {
                var raiz = JsonDocument.Parse(l).RootElement;
                if (!raiz.TryGetProperty("message", out var m) || !m.TryGetProperty("usage", out var u)) continue;
                // Un turno interrumpido deja los cuatro campos en cero: existe, pero
                // aceptarlo mostraba 0% con el transcript lleno.
                if (Sumar(u) <= 0) continue;
                usage = u.Clone();
                break;
            }
            catch { }
        }

        var resultado = new Contexto(usage is { } uso ? Sumar(uso) : 0, null, recap);
        Cache[f] = (sello, resultado);
        return resultado;

        static int Sumar(JsonElement u)
        {
            var s = 0;
            foreach (var campo in Campos)
                if (u.TryGetProperty(campo, out var v) && v.TryGetInt32(out var n)) s += n;
            return s;
        }
    }

    /// <summary>Todos los transcripts que hay, del mas recien tocado al mas viejo.</summary>
    public static IEnumerable<FileInfo> Todos()
    {
        if (!Directory.Exists(RaizProyectos)) yield break;
        var archivos = new DirectoryInfo(RaizProyectos)
            .EnumerateDirectories()
            .SelectMany(d => d.EnumerateFiles("*.jsonl"))
            .OrderByDescending(f => f.LastWriteTimeUtc);
        foreach (var f in archivos) yield return f;
    }

    public static string FormatoTokens(int n) => n >= 1000
        ? (n / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "k"
        : n.ToString(CultureInfo.InvariantCulture);
}
