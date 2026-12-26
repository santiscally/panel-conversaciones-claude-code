using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Conversaciones.Nucleo;

/// <summary>Todo lo que muestra una tarjeta.</summary>
public sealed record Ficha(Conversacion Conv, string Titulo, Contexto Contexto, SesionViva? Viva)
{
    public string? Recap => string.IsNullOrWhiteSpace(Conv.Recap) ? null : Conv.Recap;

    public string? UltimoPedido => Recap is null ? Contexto.Recap : null;

    public Charla Charla => new(Conv.Sesion, Conv.Cwd, Titulo, 0, default, Conv);

    public string Subtitulo
    {
        get
        {
            var partes = new[] { Conv.Proyecto, Conv.Rama }.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
            return partes.Count > 0 ? string.Join("  ·  ", partes) : Conv.Cwd;
        }
    }
}

public static class Fichas
{
    private static readonly ConcurrentDictionary<string, (string Sello, string? Nombre)> Nombres = new();

    public static List<Ficha> Leer(IReadOnlyDictionary<string, SesionViva> vivas, bool anotar = true) =>
        Datos.Conversaciones().Select(c => Armar(c, vivas.GetValueOrDefault(c.Sesion), anotar)).ToList();

    private static Ficha Armar(Conversacion c, SesionViva? viva, bool anotar)
    {
        var titulo = viva?.Nombre ?? Estados.Leer(c.Sesion)?.Nombre ?? NombreEnDisco(c) ?? c.Titulo;
        if (anotar && titulo != c.Titulo) Renombrar(c.Id, titulo);
        return new Ficha(c, titulo, Transcripts.DeSesion(c.Cwd, c.Sesion), viva);
    }

    private static string? NombreEnDisco(Conversacion c)
    {
        if (Transcripts.RutaTranscript(c.Cwd, c.Sesion) is not { } f) return null;
        var info = new FileInfo(f);
        var sello = $"{info.LastWriteTimeUtc.Ticks}|{info.Length}";
        if (Nombres.TryGetValue(f, out var visto) && visto.Sello == sello) return visto.Nombre;
        var nombre = Guardado.NombreSesion(c.Cwd, c.Sesion);
        Nombres[f] = (sello, nombre);
        return nombre;
    }

    // Con la base ocupada se reintenta en la proxima lectura: el titulo va a seguir distinto.
    private static void Renombrar(string id, string titulo)
    {
        try { Datos.Renombrar(id, titulo); }
        catch (SqliteException) { }
    }
}
