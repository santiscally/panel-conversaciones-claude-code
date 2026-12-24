using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Conversaciones.Nucleo;

/// <summary>
/// Guardar la conversacion en curso, que es lo que en Windows hace guardar.ps1.
/// Deduce todo lo que puede: la sesion, el proyecto, la rama y el titulo.
/// </summary>
public static class Guardado
{
    /// <summary>
    /// La sesion en curso y su carpeta. Manda el id que Claude Code publica en el
    /// entorno; sin eso, el transcript mas reciente de esta carpeta.
    /// </summary>
    private static (string Cwd, string Sesion)? SesionActual(string cwd, string? sesion)
    {
        sesion ??= Environment.GetEnvironmentVariable("CLAUDE_CODE_SESSION_ID");
        if (!string.IsNullOrWhiteSpace(sesion))
            return Transcripts.Ubicar(sesion) is { } u ? (u.Cwd, sesion) : null;

        var dir = Path.Combine(Transcripts.RaizProyectos, Transcripts.CarpetaProyecto(cwd));
        if (!Directory.Exists(dir)) return null;
        var ultimo = new DirectoryInfo(dir).EnumerateFiles("*.jsonl")
            .Where(f => Guid.TryParseExact(Path.GetFileNameWithoutExtension(f.Name), "D", out _)).MaxBy(f => f.LastWriteTimeUtc);
        return ultimo is null ? null : (cwd, Path.GetFileNameWithoutExtension(ultimo.Name));
    }

    /// <summary>
    /// El nombre real de la sesion: el que se puso con /rename si sobrevive en
    /// disco, y si no el titulo automatico que Claude Code escribe en el
    /// transcript, que es el mismo que muestra la pestaña de la terminal.
    /// </summary>
    public static string? NombreSesion(string cwd, string sesion) =>
        Transcripts.RutaTranscript(cwd, sesion) is { } f ? NombreEn(f) : null;

    public static string? NombreEn(string transcript) =>
        Puesto(Path.Combine(transcript[..^".jsonl".Length], "custom-title.json")) ?? Automatico(transcript);

    private static string? Puesto(string archivo)
    {
        if (!File.Exists(archivo)) return null;
        try
        {
            using var j = JsonDocument.Parse(File.ReadAllText(archivo));
            return Estados.Texto(j.RootElement, "customTitle") is { Length: > 0 } s ? s : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { return null; }
    }

    private static string? Automatico(string transcript)
    {
        // El ai-title se escribe cerca del arranque de la conversacion, asi que
        // se busca desde el principio y no desde la cola.
        try
        {
            var linea = File.ReadLines(transcript).Take(400).LastOrDefault(l => l.Contains("\"type\":\"ai-title\""));
            if (linea is null) return null;
            using var j = JsonDocument.Parse(linea);
            return Estados.Texto(j.RootElement, "aiTitle") is { Length: > 0 } s ? s : null;
        }
        catch { }
        return null;
    }

    public static string? Rama(string cwd)
    {
        try
        {
            var psi = new ProcessStartInfo("git", "rev-parse --abbrev-ref HEAD")
            {
                WorkingDirectory = cwd,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            using var p = Process.Start(psi);
            if (p is null) return null;
            if (!p.WaitForExit(4000))
            {
                p.Kill();
                return null;
            }
            var salida = p.StandardOutput.ReadToEnd().Trim();
            return p.ExitCode == 0 && salida.Length > 0 ? salida : null;
        }
        catch { return null; }
    }

    /// <summary>Guarda la conversacion en curso. Devuelve el texto a mostrar.</summary>
    public static string Guardar(string cwd, string? titulo, string? recap, string? notas = null,
                                 string? sesion = null)
    {
        if (SesionActual(cwd, sesion) is not { } actual)
            return $"No encuentro ninguna sesion de Claude Code para esta carpeta.\nBuscaba en: " +
                   Path.Combine(Transcripts.RaizProyectos, Transcripts.CarpetaProyecto(cwd));

        (cwd, sesion) = actual;
        var proyecto = new DirectoryInfo(cwd).Name;
        titulo = string.IsNullOrWhiteSpace(titulo)
            ? NombreSesion(cwd, sesion) ?? $"{proyecto} - {DateTime.Now:dd/MM/yyyy HH:mm}"
            : titulo;

        var ctx = Transcripts.DeSesion(cwd, sesion);
        var rama = Rama(cwd);
        var (id, nueva, antes) = Datos.Guardar(titulo, cwd, sesion, proyecto, rama, recap, 0, notas);

        var texto = $"Conversacion {(nueva ? "agregada" : "actualizada")}\n" +
                    $"    id       : {id}\n" +
                    $"    titulo   : {titulo}\n" +
                    $"    proyecto : {proyecto}{(rama is null ? "" : $"  ({rama})")}\n" +
                    $"    sesion   : {sesion}\n";
        if (ctx.Hay)
            texto += $"    contexto : {ctx.Texto}\n";
        if (antes is not null) texto += $"\n    Antes se llamaba: {antes}\n";
        return texto;
    }
}
