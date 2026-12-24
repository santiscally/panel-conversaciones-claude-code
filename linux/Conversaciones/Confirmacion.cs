using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Conversaciones;

internal sealed record Pregunta(string Encabezado, string Aceptar)
{
    public string? Nombre { get; init; }
    public string? Aviso { get; init; }
    public IReadOnlyList<(string Texto, string? Dato)> Filas { get; init; } = [];
    public string Icono { get; init; } = "cerrar";
    public bool Peligro { get; init; }
}

/// <summary>Una pregunta con Cancelar elegido de entrada, o un aviso con un solo boton.</summary>
internal sealed class Confirmacion : Dialogo
{
    private bool _acepto;

    private Confirmacion(Pregunta p, bool soloAviso) : base(p.Encabezado, 452)
    {
        var piezas = new List<Control> { Encabezado(p.Icono, p.Peligro ? Estilo.Rojo : "#8A94A6", p.Encabezado) };
        if (p.Nombre is not null) piezas.Add(Separado(Estilo.Texto(p.Nombre, 12.5, Estilo.Claro, true), 11));
        if (p.Filas.Count > 0) piezas.Add(Separado(Caja(p.Filas), 14));
        if (p.Aviso is not null)
            piezas.Add(Separado(Estilo.Texto(p.Aviso, 11.5, p.Peligro ? "#EFA9A4" : "#8A94A6", true), 14));

        var aceptar = Boton(p.Aceptar, () => { _acepto = true; Close(); });
        if (p.Peligro) Pintar(aceptar, "#C2352F", "#E86A62", "#FFF2F1");
        else Principal(aceptar);
        var cancelar = Boton("Cancelar", Close);
        cancelar.IsVisible = !soloAviso;
        piezas.Add(Separado(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 9,
            Children = { cancelar, aceptar }
        }, 17));
        Armar(piezas.ToArray());
        Opened += (_, _) => (soloAviso ? aceptar : cancelar).Focus(NavigationMethod.Tab);
    }

    public static async Task<bool> Pedir(Window duena, Pregunta pregunta)
    {
        var d = new Confirmacion(pregunta, false);
        await d.Abrir(duena);
        return d._acepto;
    }

    public static Task Avisar(Window duena, string encabezado, string aviso, string? nombre = null) =>
        new Confirmacion(new Pregunta(encabezado, "Entendido") { Aviso = aviso, Nombre = nombre, Icono = "engranaje" }, true)
            .Abrir(duena);

    private static Control Separado(Control c, double arriba)
    {
        c.Margin = new Thickness(0, arriba, 0, 0);
        return c;
    }

    private static Control Caja(IEnumerable<(string Texto, string? Dato)> filas)
    {
        var lista = new StackPanel { Spacing = 3 };
        lista.Children.AddRange(filas.Select(f =>
        {
            var texto = Mono(f.Texto, "#C7CEDA");
            var dato = Mono(f.Dato ?? "", "#8A94A6");
            dato.Margin = new Thickness(12, 0, 0, 0);
            Grid.SetColumn(dato, 1);
            return new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { texto, dato } };
        }));
        return new Border
        {
            CornerRadius = new CornerRadius(8), Background = Estilo.Pincel("#12FFFFFF"),
            Padding = new Thickness(13, 10), Child = lista
        };
    }

    private static TextBlock Mono(string texto, string color)
    {
        var t = Estilo.Texto(texto, 11, color);
        t.FontFamily = new FontFamily("monospace");
        return t;
    }
}
