using System;
using System.IO;
using System.Text.Json;

namespace Conversaciones.Nucleo;

public sealed record EstadoClaude(double? Porcentaje, int Tokens, int Ventana);

public static class Estados
{
    public static string Dir => Path.Combine(Path.GetDirectoryName(Datos.Ruta)!, "estado");

    internal static string Archivo(string sesion, string extension) =>
        Guid.TryParseExact(sesion, "D", out _)
            ? Path.Combine(Dir, sesion + extension)
            : throw new InvalidDataException("El id de sesion no es un uuid");

    public static void Registrar(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var raiz = doc.RootElement;
        var destino = Archivo(Texto(raiz, "session_id") ?? "", ".json");
        var ventana = raiz.TryGetProperty("context_window", out var v) ? v : default;
        var estado = new EstadoClaude(
            Numero(ventana, "used_percentage"),
            (int)(Numero(ventana, "total_input_tokens") ?? 0),
            (int)(Numero(ventana, "context_window_size") ?? 0));

        Directory.CreateDirectory(Dir);
        var temporal = destino + ".tmp";
        File.WriteAllText(temporal, JsonSerializer.Serialize(estado));
        File.Move(temporal, destino, true);
    }

    public static EstadoClaude? Leer(string sesion)
    {
        try
        {
            var f = Archivo(sesion, ".json");
            return File.Exists(f) ? JsonSerializer.Deserialize<EstadoClaude>(File.ReadAllText(f)) : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or InvalidDataException) { return null; }
    }

    internal static string? Texto(JsonElement e, string campo) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static double? Numero(JsonElement e, string campo) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.Number
            ? v.GetDouble()
            : null;
}
