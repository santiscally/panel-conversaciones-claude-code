using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Conversaciones.Nucleo;

public static class Carpetas
{
    public static string Home => Environment.GetEnvironmentVariable("HOME") is { Length: > 0 } h
        ? h
        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public static string Ruta => Path.Combine(
        Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } c ? c : Path.Combine(Home, ".config"),
        "conversaciones", "carpetas.json");

    public static IReadOnlyList<string> Listar() => new[] { Home }.Concat(Agregadas()).ToList();

    public static void Agregar(string carpeta)
    {
        var limpia = Path.TrimEndingDirectorySeparator(Path.GetFullPath(carpeta));
        if (!Directory.Exists(limpia)) throw new DirectoryNotFoundException($"La carpeta no existe: {limpia}");
        if (!Listar().Contains(limpia)) Escribir(Agregadas().Append(limpia));
    }

    public static void Quitar(string carpeta) => Escribir(Agregadas().Where(c => c != carpeta));

    private static IReadOnlyList<string> Agregadas()
    {
        if (!File.Exists(Ruta)) return Array.Empty<string>();
        try
        {
            var leidas = JsonSerializer.Deserialize<string?[]>(File.ReadAllText(Ruta)) ?? Array.Empty<string?>();
            return leidas.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!).ToList();
        }
        catch (JsonException ex) { throw new InvalidDataException($"No pude leer {Ruta}: {ex.Message}", ex); }
    }

    private static void Escribir(IEnumerable<string> carpetas)
    {
        var texto = JsonSerializer.Serialize(carpetas.ToArray(), Integracion.Formato);
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        File.WriteAllText(Ruta + ".tmp", texto + "\n");
        File.Move(Ruta + ".tmp", Ruta, true);
    }
}
