using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Conversaciones;

/// <summary>Los colores del panel. Son los mismos de la version de Windows.</summary>
internal static class Estilo
{
    public const string Claro = "#F2F5F9", Tenue = "#6B7484", Verde = "#4ADE80", Ambar = "#FBBF24", Rojo = "#F87171";

    public static readonly IReadOnlyDictionary<string, string> Paleta = new Dictionary<string, string>
    {
        ["verde"] = "#4ADE80", ["celeste"] = "#22D3EE", ["azul"] = "#60A5FA", ["violeta"] = "#A78BFA",
        ["rosa"] = "#F472B6", ["rojo"] = "#F87171", ["naranja"] = "#FB923C", ["amarillo"] = "#FACC15",
        ["gris"] = "#94A3B8"
    };

    private static readonly Dictionary<string, IBrush> Pinceles = new();

    public static IBrush Pincel(string hex)
    {
        if (Pinceles.TryGetValue(hex, out var hecho)) return hecho;
        return Pinceles[hex] = new ImmutableSolidColorBrush(Color.Parse(hex));
    }

    public static string DeContexto(double porcentaje) => porcentaje >= 85 ? Rojo : porcentaje >= 60 ? Ambar : Verde;

    public static string DeEtiqueta(string clave) => Paleta.GetValueOrDefault(clave.ToLowerInvariant(), Paleta["gris"]);

    public static string DeTarjeta(bool bloqueado, bool encima) => (bloqueado, encima) switch
    {
        (true, true) => "#2B313C",
        (true, false) => "#1E222A",
        (false, true) => "#26FFFFFF",
        _ => "#14FFFFFF"
    };

    public static TextBlock Texto(string texto, double tamano, string color, bool envolver = false,
                                  FontWeight peso = FontWeight.Normal) => new()
    {
        Text = texto,
        FontSize = tamano,
        FontWeight = peso,
        Foreground = Pincel(color),
        TextWrapping = envolver ? TextWrapping.Wrap : TextWrapping.NoWrap,
        TextTrimming = envolver ? TextTrimming.None : TextTrimming.CharacterEllipsis
    };
}
