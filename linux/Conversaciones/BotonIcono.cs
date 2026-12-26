using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Conversaciones;

/// <summary>Un boton que es solo un dibujo, sin recuadro. Los trazos viven en una grilla de 24x24.</summary>
public sealed class BotonIcono : Button
{
    private const string Cuerpo = "M6 11h12a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1v-8a1 1 0 0 1 1-1z";

    private static readonly Dictionary<string, string> Trazos = new()
    {
        ["mas"] = "M12 5v14M5 12h14",
        ["candado-abierto"] = Cuerpo + "M8 11V7a4 4 0 0 1 7.8-1.2",
        ["candado-cerrado"] = Cuerpo + "M8 11V7a4 4 0 0 1 8 0v4",
        ["pin"] = "M9 3h6l-1 7 4 4v1H6v-1l4-4zM12 15v6",
        ["arriba"] = "M6 15l6-6 6 6",
        ["derecha"] = "M9 6l6 6-6 6",
        ["guardar"] = "M7 4h10v16l-5-4-5 4z",
        ["abajo"] = "M6 9l6 6 6-6",
        ["minimizar"] = "M6 12h12",
        ["cerrar"] = "M6 6l12 12M18 6L6 18",
        ["antena"] = "M3 9.5a13 13 0 0 1 18 0M6 13a8.5 8.5 0 0 1 12 0M9 16.3a4.3 4.3 0 0 1 6 0M12 19.5v.1",
        ["etiqueta"] = "M4 4h8l8.5 8.5-8 8L4 12zM8.2 8.2v.1",
        ["archivar"] = "M3 4h18v5H3zM5 9v11h14V9M10 13h4",
        ["tacho"] = "M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5",
        ["lapiz"] = "M4 20l1-4L16 5l3 3L8 19zM14 7l3 3",
        ["devolver"] = "M9 6L4 11l5 5M4 11h10a5.5 5.5 0 0 1 5.5 5.5V18",
        ["historial"] = "M4 12a8 8 0 1 0 2.6-5.9L4 8.5M4 4v4.5h4.5M12 8v4.5l3 2",
        ["calendario"] = "M4 6h16v14H4zM4 10.5h16M8 3v4M16 3v4",
        ["tamano"] = "M5 20v-6M12 20V4M19 20V9",
        ["info"] = "M12 3.5a8.5 8.5 0 1 0 0 17a8.5 8.5 0 0 0 0-17zM12 11v5.5M12 7.5v.1",
        ["persona"] = "M12 4a4 4 0 1 0 0 8a4 4 0 0 0 0-8zM4.5 20.5a7.5 7.5 0 0 1 15 0",
        ["tilde"] = "M5 12l5 5 9-10",
        ["engranaje"] = "M12 9a3 3 0 1 0 0 6a3 3 0 0 0 0-6zM12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M18.4 5.6l-2.1 2.1M7.7 16.3l-2.1 2.1"
    };

    private readonly Path _dibujo = new()
    {
        StrokeThickness = 1.8,
        StrokeLineCap = PenLineCap.Round,
        StrokeJoin = PenLineJoin.Round
    };

    private string _icono = "";
    private string _reposo = "#8A94A6";
    private bool _relleno;

    public BotonIcono()
    {
        Template = new FuncControlTemplate<BotonIcono>((_, _) => new Border
        {
            Background = Brushes.Transparent,
            Child = new ContentPresenter
            {
                [!ContentPresenter.ContentProperty] = this[!ContentProperty],
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        Width = Height = 22;
        Cursor = new Cursor(StandardCursorType.Hand);
        Content = new Viewbox { Width = 13, Height = 13, Child = new Canvas { Width = 24, Height = 24, Children = { _dibujo } } };
        PointerEntered += (_, _) => Pintar(Encima);
        PointerExited += (_, _) => Pintar(_reposo);
        Pintar(_reposo);
    }

    protected override Type StyleKeyOverride => typeof(Button);

    public string Encima { get; set; } = "#F2F5F9";

    public string Icono
    {
        get => _icono;
        set
        {
            _icono = value;
            _dibujo.Data = Geometry.Parse(Trazos[value]);
        }
    }

    public string Reposo
    {
        get => _reposo;
        set
        {
            _reposo = value;
            Pintar(value);
        }
    }

    public bool Relleno
    {
        get => _relleno;
        set
        {
            _relleno = value;
            Pintar(_reposo);
        }
    }

    private void Pintar(string color)
    {
        _dibujo.Stroke = Estilo.Pincel(color);
        _dibujo.Fill = _relleno ? Estilo.Pincel(color) : null;
    }
}
