using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Conversaciones.Nucleo;

/// <summary>Una charla adentro de su carpeta. Con Ficha si esta guardada, y con Viva si esta abierta.</summary>
public sealed record Hilo(Charla Charla, Ficha? Ficha, SesionViva? Viva)
{
    public string Sesion => Charla.Sesion;

    /// <summary>El ultimo pedido sirve para reconocer una sin nombre, pero nunca se guarda como titulo.</summary>
    public string Titulo { get; } = Ficha?.Titulo ?? Viva?.Nombre ?? Charla.Nombre ?? Pedido(Charla) ?? Charla.Titulo;

    private static string? Pedido(Charla c) => c.Ruta is { } f ? Transcripts.DeTranscript(f).Recap : null;
}

/// <summary>Una carpeta con sus charlas: primero las abiertas y despues las mas recientes.</summary>
public sealed record Grupo(Carpeta Carpeta, IReadOnlyList<Hilo> Hilos);

public static class Grupos
{
    public static IReadOnlyList<Grupo> Leer(IReadOnlyDictionary<string, SesionViva> vivas) => Leer(vivas, Carpetas.Listar());

    public static IReadOnlyList<Grupo> Leer(IReadOnlyDictionary<string, SesionViva> vivas, IReadOnlyList<Carpeta> carpetas)
    {
        var enDisco = Historial.Leer();
        var fechas = enDisco.GroupBy(c => c.Sesion).ToDictionary(g => g.Key, g => g.Max(c => c.Fecha));
        var guardadas = Fichas.Leer(vivas)
            .Select(f => new Hilo(f.Charla with { Fecha = fechas.TryGetValue(f.Conv.Sesion, out var d) ? d : Guardada(f) }, f, f.Viva));
        var archivadas = Datos.Conversaciones(archivadas: true).Select(c => c.Sesion).ToHashSet();
        var sueltas = enDisco.Where(c => c.Conv is null && c.Escrita && !archivadas.Contains(c.Sesion))
            .OrderByDescending(c => c.Fecha)
            .Select(c => new Hilo(c, null, vivas.GetValueOrDefault(c.Sesion)));
        var porCarpeta = guardadas.Concat(sueltas).DistinctBy(h => h.Sesion)
            .ToLookup(h => Carpetas.De(h.Charla.Cwd, carpetas)?.Ruta);
        return carpetas.Select(c => new Grupo(c, porCarpeta[c.Ruta].OrderBy(h => h, Orden).ToList())).ToList();
    }

    // Las abiertas no se ordenan por fecha: saltarian de lugar cada vez que Claude escribe.
    private static readonly IComparer<Hilo> Orden = Comparer<Hilo>.Create((a, b) =>
        (a.Viva, b.Viva) switch
        {
            ({ } x, { } y) => y.Pid.CompareTo(x.Pid),
            (null, null) => b.Charla.Fecha.CompareTo(a.Charla.Fecha),
            var (x, _) => x is null ? 1 : -1
        });

    private static DateTime Guardada(Ficha f) =>
        DateTime.TryParse(f.Conv.Fecha, CultureInfo.InvariantCulture, out var d) ? d : default;
}
