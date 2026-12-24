using System;
using Avalonia;
using Avalonia.Controls;

namespace Conversaciones;

/// <summary>La barrita de porcentaje: verde, ambar desde 60 y roja desde 85.</summary>
internal sealed class Barra : Grid
{
    private double _fijado = -1;
    private readonly Border _lleno = new() { CornerRadius = new CornerRadius(2) };

    public Barra(double? porcentaje = null)
    {
        Height = 4;
        MinWidth = 10;
        var resto = new Border
        {
            CornerRadius = new CornerRadius(2),
            Background = Estilo.Pincel("#22FFFFFF"),
            Margin = new Thickness(1, 0, 0, 0)
        };
        SetColumn(resto, 1);
        Children.AddRange([_lleno, resto]);
        Fijar(porcentaje);
    }

    public void Fijar(double? porcentaje)
    {
        var lleno = Math.Clamp(porcentaje ?? 0, 0, 100);
        if (Math.Abs(lleno - _fijado) < 0.01) return;
        _fijado = lleno;
        _lleno.Background = Estilo.Pincel(Estilo.DeContexto(lleno));
        _lleno.IsVisible = lleno > 0;
        ColumnDefinitions =
        [
            new ColumnDefinition(lleno, GridUnitType.Star),
            new ColumnDefinition(Math.Max(0.001, 100 - lleno), GridUnitType.Star)
        ];
    }
}
