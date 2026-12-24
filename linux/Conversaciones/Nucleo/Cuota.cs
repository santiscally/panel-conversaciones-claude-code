using System;
using System.IO;
using System.Text.Json;

namespace Conversaciones.Nucleo;

public sealed record VentanaCuota(double Porcentaje, long Renueva)
{
    public DateTimeOffset RenuevaEl => DateTimeOffset.FromUnixTimeSeconds(Renueva).ToLocalTime();

    public bool Vigente(DateTimeOffset ahora) => ahora.ToUnixTimeSeconds() < Renueva;
}

/// <summary>La cuota de la cuenta, tal como la informa Claude Code en cada respuesta.</summary>
public sealed record Cuota(VentanaCuota? Diaria, VentanaCuota? Semanal)
{
    private static string Ruta => Path.Combine(Estados.Dir, "cuota.json");

    public static Cuota? Leer()
    {
        try { return File.Exists(Ruta) ? JsonSerializer.Deserialize<Cuota>(File.ReadAllText(Ruta)) : null; }
        catch (Exception ex) when (ex is JsonException or IOException) { return null; }
    }

    public static DateTime Cuando() => File.GetLastWriteTime(Ruta);

    internal static Cuota? De(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("rate_limits", out var limites)) return null;
        var cuota = new Cuota(Ventana(limites, "five_hour"), Ventana(limites, "seven_day"));
        return cuota is { Diaria: null, Semanal: null } ? null : cuota;
    }

    internal Cuota Completar(Cuota? antes) => new(Diaria ?? antes?.Diaria, Semanal ?? antes?.Semanal);

    internal void Publicar() => Estados.Escribir(Ruta, this);

    private static VentanaCuota? Ventana(JsonElement limites, string campo) =>
        limites.ValueKind == JsonValueKind.Object && limites.TryGetProperty(campo, out var v)
        && Estados.Numero(v, "used_percentage") is { } p && Estados.Numero(v, "resets_at") is { } r
            ? new VentanaCuota(p, (long)r)
            : null;
}
