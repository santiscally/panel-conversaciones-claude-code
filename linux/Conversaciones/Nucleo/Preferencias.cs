using System;
using System.IO;
using System.Text.Json;

namespace Conversaciones.Nucleo;

/// <summary>Donde quedo la ventana y como estaba puesta.</summary>
public sealed record Preferencias
{
    public const double AnchoMinimo = 278, AnchoMaximo = 740, AltoMinimo = 120, AltoMaximo = 2000;

    public int? X { get; init; }
    public int? Y { get; init; }
    public double Ancho { get; init; } = 372;
    public double AltoLista { get; init; } = 520;
    public bool Arriba { get; init; } = true;
    public bool Bloqueado { get; init; }
    public bool Colapsado { get; init; }

    public static string Ruta => Path.Combine(Path.GetDirectoryName(Carpetas.Archivo)!, "ventana.json");

    public static Preferencias Leer()
    {
        try
        {
            var p = File.Exists(Ruta) ? JsonSerializer.Deserialize<Preferencias>(File.ReadAllText(Ruta)) : null;
            return p is null ? new Preferencias() : p with
            {
                Ancho = Math.Clamp(p.Ancho, AnchoMinimo, AnchoMaximo),
                AltoLista = Math.Clamp(p.AltoLista, AltoMinimo, AltoMaximo)
            };
        }
        catch (Exception ex) when (ex is JsonException or IOException) { return new Preferencias(); }
    }

    public void Guardar() => Estados.Escribir(Ruta, this);
}
