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
        ["abajo"] = "M6 9l6 6 6-6",
        ["minimizar"] = "M6 12h12",
        ["cerrar"] = "M6 6l12 12M18 6L6 18"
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
