using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Conversaciones.Nucleo;

/// <summary>Un resumen barato de todo lo que haria cambiar al panel, para releer solo si hace falta.</summary>
public static class Novedades
{
    public static string Sello(IReadOnlyDictionary<string, SesionViva> vivas)
    {
        var archivos = new[] { Datos.Ruta, Datos.Ruta + "-wal", Carpetas.Archivo }.Select(f => new FileInfo(f)).ToList();
        if (Directory.Exists(Estados.Dir)) archivos.AddRange(new DirectoryInfo(Estados.Dir).EnumerateFiles("*.json"));
        var disco = archivos.Where(f => f is { Exists: true, Length: > 0 }).OrderBy(f => f.Name).Select(f => $"{f.Name}:{f.LastWriteTimeUtc.Ticks}:{f.Length}");
        var abiertas = vivas.OrderBy(v => v.Key).Select(v => $"{v.Key}:{v.Value.Nombre}:{v.Value.Remota}");
        return string.Join("|", disco.Concat(abiertas));
    }
}

/// <summary>Una pasada de lectura del panel. Sin novedades, Grupos queda en null.</summary>
public sealed record Lectura(
    IReadOnlyDictionary<string, SesionViva> Vivas, string Sello, IReadOnlyList<Grupo>? Grupos,
    IReadOnlyList<Conversacion> Archivadas, Cuota? Cuota, DateTime CuotaDe, bool RemotoPermitido, string? Problema)
{
    public CuentaClaude? Claude { get; } = Cuentas.Claude();
    public string? GitHub { get; } = Cuentas.GitHub();

    public static Lectura Hacer(string selloAnterior, bool forzar)
    {
        var vivas = Sesiones.Vivas();
        var remoto = Terminal.RemotoPermitido();
        var problema = Nuevas.Recoger(vivas);
        // El sello va antes de leer: lo que llegue en el medio se ve en la pasada siguiente.
        var sello = Novedades.Sello(vivas);
        if (sello == selloAnterior && !forzar) return new Lectura(vivas, sello, null, [], null, default, remoto, problema);
        Datos.Inicializar();
        var cuota = Cuota.Leer();
        var (carpetas, rota) = ListarCarpetas();
        return new Lectura(vivas, sello, Conversaciones.Nucleo.Grupos.Leer(vivas, carpetas),
            Datos.Conversaciones(archivadas: true), cuota,
            cuota is null ? DateTime.Now : Cuota.Cuando(), remoto, problema ?? rota);
    }

    private static (IReadOnlyList<Carpeta> Carpetas, string? Problema) ListarCarpetas()
    {
        try { return (Carpetas.Listar(), null); }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return (Carpetas.SoloHome, ex.Message);
        }
    }
}
