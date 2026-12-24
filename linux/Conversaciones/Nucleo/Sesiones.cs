using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Conversaciones.Nucleo;

public sealed record SesionViva(int Pid, string? Nombre, bool Remota, bool Trabajando);

/// <summary>Las charlas abiertas ahora mismo, segun lo que publica cada Claude Code.</summary>
public static class Sesiones
{
    private sealed record Publicada(int Pid, string Sesion, string? Nombre, string? Origen, string? Estado,
                                    string? Clase, string? Trabajo, string? TrabajoAlFondo, bool Puente);

    private static string Dir => Path.Combine(Transcripts.DirClaude, "sessions");

    public static IReadOnlyDictionary<string, SesionViva> Vivas()
    {
        if (!Directory.Exists(Dir)) return new Dictionary<string, SesionViva>();
        var publicadas = Directory.EnumerateFiles(Dir, "*.json").Select(Leer).OfType<Publicada>().ToList();
        return publicadas
            .GroupBy(p => p.Sesion, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Resumir(g.ToList(), publicadas), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Antes de borrar: si un aviso de Claude no se puede leer, cuenta como abierta.</summary>
    public static bool PuedeEstarAbierta(string sesion) => Vivas().ContainsKey(sesion) ||
        (Directory.Exists(Dir) && Directory.EnumerateFiles(Dir, "*.json").Any(f =>
            int.TryParse(Path.GetFileNameWithoutExtension(f), out var pid) && Vive(pid, null) && Parsear(f, _ => "") is null));

    private static SesionViva Resumir(IReadOnlyList<Publicada> propias, IReadOnlyList<Publicada> todas)
    {
        var p = propias.LastOrDefault(x => x.Clase != "bg") ?? propias[^1];
        return new SesionViva(
            p.Pid,
            p.Origen == "derived" || string.IsNullOrWhiteSpace(p.Nombre) ? null : p.Nombre,
            propias.Any(x => x.Puente),
            propias.Any(x => Trabaja(x, todas)));
    }

    private static bool Trabaja(Publicada p, IReadOnlyList<Publicada> todas) =>
        p.TrabajoAlFondo is not { } trabajo
            ? p.Estado == "busy"
            : Ritmo(trabajo) is { } ritmo
                ? ritmo == "active"
                : todas.Any(x => x.Clase == "bg" && x.Trabajo == trabajo && x.Estado == "busy");

    private static string? Ritmo(string trabajo)
    {
        var f = Path.Combine(Transcripts.DirClaude, "jobs", Path.GetFileName(trabajo), "state.json");
        return File.Exists(f) ? Parsear(f, r => Estados.Texto(r, "tempo")) : null;
    }

    private static Publicada? Leer(string archivo) => Parsear(archivo, r =>
    {
        var sesion = Estados.Texto(r, "sessionId");
        if (sesion is null || !r.TryGetProperty("pid", out var n) || !n.TryGetInt32(out var pid)) return null;
        if (!Vive(pid, Estados.Texto(r, "procStart"))) return null;
        return new Publicada(pid, sesion, Estados.Texto(r, "name"), Estados.Texto(r, "nameSource"),
            Estados.Texto(r, "status"), Estados.Texto(r, "kind"), Estados.Texto(r, "jobId"),
            Estados.Texto(r, "parkedJobId"), Estados.Texto(r, "bridgeSessionId") is { Length: > 0 });
    });

    private static T? Parsear<T>(string archivo, Func<JsonElement, T?> leer) where T : class
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(archivo));
            return leer(doc.RootElement);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { return null; }
    }

    // Linux recicla los pid: sin comparar el arranque, otro programa podria pasar por la charla.
    private static bool Vive(int pid, string? arranque)
    {
        try
        {
            var stat = File.ReadAllText($"/proc/{pid}/stat");
            var campos = stat[(stat.LastIndexOf(')') + 2)..].Split(' ');
            return arranque is null || campos[19] == arranque;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
}
