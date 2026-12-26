using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Conversaciones.Nucleo;

/// <summary>Un lugar donde se empiezan charlas.</summary>
public sealed record Carpeta(string Ruta, string Nombre, bool Desplegada = false)
{
    public bool Existe => Directory.Exists(Ruta);
}

/// <summary>Las carpetas del panel, en su orden. La home esta siempre.</summary>
public static class Carpetas
{
    public const int LargoDeNombre = 40;

    private static readonly object Turno = new();

    public static string Home => Limpia(Environment.GetEnvironmentVariable("HOME") is { Length: > 0 } h
        ? h
        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    public static string Archivo => Path.Combine(
        Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } c ? c : Path.Combine(Home, ".config"),
        "conversaciones", "carpetas.json");

    public static IReadOnlyList<Carpeta> SoloHome => [Nueva(Home) with { Desplegada = true }];

    public static IReadOnlyList<Carpeta> Listar()
    {
        var guardadas = Guardadas();
        return guardadas.Any(c => c.Ruta == Home) ? guardadas : [.. SoloHome, .. guardadas];
    }

    public static void Agregar(string ruta)
    {
        var limpia = Limpia(ruta);
        if (!Directory.Exists(limpia)) throw new DirectoryNotFoundException($"La carpeta no existe: {limpia}");
        Editar(todas => todas.Any(c => c.Ruta == limpia) ? todas : todas.Append(Nueva(limpia)));
    }

    public static void Quitar(string ruta) => Editar(todas => todas.Where(c => c.Ruta != ruta));

    public static void Renombrar(string ruta, string nombre)
    {
        nombre = nombre.Trim();
        if (nombre.Length > LargoDeNombre)
            throw new DatoInvalido($"El nombre de la carpeta no puede pasar de {LargoDeNombre} caracteres.");
        Cambiar(ruta, c => c with { Nombre = nombre.Length > 0 ? nombre : Nueva(ruta).Nombre });
    }

    public static void Alternar(string ruta) => Cambiar(ruta, c => c with { Desplegada = !c.Desplegada });

    /// <summary>Las que no se nombran quedan al final, como estaban.</summary>
    public static void Ordenar(IReadOnlyList<string> rutas) =>
        Editar(todas => todas.OrderBy(c => rutas.Contains(c.Ruta) ? rutas.ToList().IndexOf(c.Ruta) : int.MaxValue));

    /// <summary>La carpeta de una charla es la mas cercana. La home solo toma las que arrancaron justo ahi.</summary>
    public static Carpeta? De(string cwd, IReadOnlyList<Carpeta> carpetas)
    {
        var donde = cwd.Length > 1 ? cwd.TrimEnd('/') : cwd;
        return carpetas
            .Where(c => donde == c.Ruta || (c.Ruta != Home && donde.StartsWith(c.Ruta.TrimEnd('/') + "/", StringComparison.Ordinal)))
            .MaxBy(c => c.Ruta.Length);
    }

    private static string Limpia(string ruta) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(ruta));

    private static Carpeta Nueva(string ruta)
    {
        var limpia = Limpia(ruta);
        return new Carpeta(limpia, Path.GetFileName(limpia) is { Length: > 0 } n ? n : limpia);
    }

    private static void Cambiar(string ruta, Func<Carpeta, Carpeta> cambio) =>
        Editar(todas => todas.Select(c => c.Ruta == ruta ? cambio(c) : c));

    private static void Editar(Func<IReadOnlyList<Carpeta>, IEnumerable<Carpeta>> cambio)
    {
        lock (Turno) Escribir(cambio(Listar()));
    }

    private static IReadOnlyList<Carpeta> Guardadas()
    {
        if (!File.Exists(Archivo)) return [];
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Archivo));
            if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new JsonException("no es una lista");
            return doc.RootElement.EnumerateArray().Select(Leer).OfType<Carpeta>().DistinctBy(c => c.Ruta).ToList();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { throw new InvalidDataException($"No pude leer {Archivo}: {ex.Message}", ex); }
    }

    // Antes la lista eran solo las rutas. Lo que no se entiende no se descarta: al escribir se perderia.
    private static Carpeta? Leer(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Null) return null;
        var ruta = e.ValueKind == JsonValueKind.Object ? Estados.Texto(e, "ruta") : e.GetString();
        if (ruta is not null && string.IsNullOrWhiteSpace(ruta)) return null;
        if (ruta is null || !ruta.StartsWith('/') || ruta.Contains('\0')) throw new JsonException($"no es una carpeta: {e.GetRawText()}");
        var nueva = Nueva(ruta);
        if (e.ValueKind == JsonValueKind.String) return nueva;
        return nueva with
        {
            Nombre = Estados.Texto(e, "nombre") is { Length: > 0 } n ? n : nueva.Nombre,
            Desplegada = e.TryGetProperty("desplegada", out var d) && d.ValueKind == JsonValueKind.True
        };
    }

    private static void Escribir(IEnumerable<Carpeta> carpetas)
    {
        var texto = JsonSerializer.Serialize(
            carpetas.Select(c => new { ruta = c.Ruta, nombre = c.Nombre, desplegada = c.Desplegada }), Integracion.Formato);
        Directory.CreateDirectory(Path.GetDirectoryName(Archivo)!);
        var real = new FileInfo(Archivo).LinkTarget is null ? Archivo : File.ResolveLinkTarget(Archivo, true)!.FullName;
        File.WriteAllText(real + ".tmp", texto + "\n");
        File.Move(real + ".tmp", real, true);
    }
}
