using System;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;

namespace Conversaciones;

/// <summary>El borde iluminado de una charla en la que Claude esta trabajando.</summary>
internal sealed class Halo : Control
{
    private const double Radio = 9, Grosor = 1.6, Vuelta = 2600, CadaReflejo = 4000, DuraReflejo = 700;

    private static readonly ImmutablePen Base = new(Color.Parse("#2FA968").ToUInt32(), Grosor);

    private static readonly ImmutableGradientStop[] Luz =
        Paradas((0, "#FFD9FFE8"), (0.07, "#FF6EF2A0"), (0.22, "#004ADE80"), (1, "#004ADE80"));

    private static readonly ImmutableGradientStop[] Vidrio = Paradas(
        (0.36, "#00FFFFFF"), (0.46, "#10FFFFFF"), (0.5, "#2AFFFFFF"), (0.54, "#10FFFFFF"), (0.64, "#00FFFFFF"));

    private readonly Stopwatch _reloj = Stopwatch.StartNew();
    private readonly DispatcherTimer _cuadros = new() { Interval = TimeSpan.FromMilliseconds(70) };

    public Halo()
    {
        IsHitTestVisible = false;
        IsVisible = false;
        _cuadros.Tick += (_, _) => { if (IsEffectivelyVisible) InvalidateVisual(); };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _cuadros.IsEnabled = IsVisible;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _cuadros.Stop();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs cambio)
    {
        base.OnPropertyChanged(cambio);
        if (cambio.Property == IsVisibleProperty) _cuadros.IsEnabled = IsVisible;
    }

    public override void Render(DrawingContext dibujo)
    {
        var ms = _reloj.Elapsed.TotalMilliseconds;
        var marco = new Rect(Bounds.Size).Deflate(Grosor / 2);
        dibujo.DrawRectangle(null, Base, marco, Radio, Radio);

        var reflejo = ms % CadaReflejo / DuraReflejo;
        if (reflejo < 1)
        {
            var corrida = -1.4 + 2.8 * reflejo;
            dibujo.DrawRectangle(Degradado(Vidrio, new Point(corrida, 0), new Point(1 + corrida, 1)), null, marco, Radio, Radio);
        }

        var angulo = ms % Vuelta / Vuelta * 2 * Math.PI;
        var medio = new Vector(Math.Cos(angulo), Math.Sin(angulo)) * 0.5;
        var centro = new Point(0.5, 0.5);
        dibujo.DrawRectangle(null, new ImmutablePen(Degradado(Luz, centro - medio, centro + medio), Grosor), marco, Radio, Radio);
    }

    private static ImmutableLinearGradientBrush Degradado(ImmutableGradientStop[] paradas, Point desde, Point hasta) =>
        new(paradas, startPoint: new RelativePoint(desde, RelativeUnit.Relative),
            endPoint: new RelativePoint(hasta, RelativeUnit.Relative));

    private static ImmutableGradientStop[] Paradas(params (double Donde, string Color)[] paradas) =>
        paradas.Select(p => new ImmutableGradientStop(p.Donde, Color.Parse(p.Color))).ToArray();
}
