using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Un boton de una fila del cajon.</summary>
internal sealed record Accion(string Icono, string Encima, string Ayuda, Action Hacer);

/// <summary>Una charla en el cajon: una archivada o una del historial. Tambien una sin guardar en su carpeta.</summary>
internal sealed class Fila : Border
{
    private readonly Action _abrir;
    private readonly Border _marca = new()
    {
        Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 6, 0),
        VerticalAlignment = VerticalAlignment.Center, IsVisible = false
    };
    private readonly BotonIcono _tilde = new()
    {
        Icono = "tilde", Reposo = "#0B0F14", Width = 11, Height = 11, IsHitTestVisible = false, Focusable = false
    };
    private readonly Border _casilla;
    private readonly Halo _halo = new();
    private Action<bool>? _alTildar;

    public Fila(string titulo, IEnumerable<Control> detalle, bool bloqueado, Action abrir, IEnumerable<Accion> acciones)
    {
        Titulo = titulo;
        _abrir = abrir;
        _casilla = new Border
        {
            Width = 13, Height = 13, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand), IsVisible = false, Child = _tilde
        };
        _casilla.Tapped += (_, e) =>
        {
            e.Handled = true;
            Tildar(!_tilde.IsVisible);
        };
        CornerRadius = new CornerRadius(9);
        Margin = new Thickness(0, 0, 0, 6);
        Cursor = new Cursor(StandardCursorType.Hand);
        Background = Estilo.Pincel(Estilo.DeTarjeta(bloqueado, false));
        PointerEntered += (_, _) => Background = Estilo.Pincel(Estilo.DeTarjeta(bloqueado, true));
        PointerExited += (_, _) => Background = Estilo.Pincel(Estilo.DeTarjeta(bloqueado, false));
        Tapped += (_, e) => { if (!Tarjeta.EsBoton(e.Source, this)) Tocar(); };
        ToolTip.SetTip(this, "Abrir la charla");
        Child = new Panel { Children = { Cuerpo(detalle, acciones), _halo } };
    }

    public string Titulo { get; }

    public void Tocar() => _abrir();

    /// <summary>Muestra la casilla para elegir varias y el punto que dice si esta en el panel.</summary>
    public void Elegible(bool enElPanel, bool tildada, Action<bool> alTildar)
    {
        _casilla.IsVisible = _marca.IsVisible = true;
        _marca.Background = Estilo.Pincel(enElPanel ? Estilo.Verde : "#5A6473");
        _alTildar = alTildar;
        Marcar(tildada);
    }

    public void Estado(SesionViva? viva)
    {
        _marca.IsVisible = viva is not null;
        _marca.Background = Estilo.Pincel("#60A5FA");
        _halo.IsVisible = viva is { Trabajando: true };
    }

    public void Tildar(bool tildada)
    {
        Marcar(tildada);
        _alTildar?.Invoke(tildada);
    }

    private void Marcar(bool tildada)
    {
        _tilde.IsVisible = tildada;
        _casilla.Background = Estilo.Pincel(tildada ? Estilo.Verde : "#12FFFFFF");
        _casilla.BorderBrush = Estilo.Pincel(tildada ? Estilo.Verde : "#5A6473");
    }

    private Control Cuerpo(IEnumerable<Control> detalle, IEnumerable<Accion> acciones)
    {
        var titulo = Estilo.Texto(Titulo, 12, "#C7CEDA", peso: FontWeight.SemiBold);
        titulo.VerticalAlignment = VerticalAlignment.Center;
        var botones = new StackPanel { Orientation = Orientation.Horizontal };
        botones.Children.AddRange(acciones.Select(Boton));
        var abajo = new StackPanel { Spacing = 1 };
        abajo.Children.AddRange(detalle);

        Grid.SetColumn(_marca, 1);
        Grid.SetColumn(titulo, 2);
        Grid.SetColumn(botones, 3);
        Grid.SetRow(abajo, 1);
        Grid.SetColumn(abajo, 2);
        Grid.SetColumnSpan(abajo, 2);
        return new Grid
        {
            Margin = new Thickness(9, 6, 7, 7),
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto"),
            RowDefinitions = new RowDefinitions("20,Auto"),
            Children = { _casilla, _marca, titulo, botones, abajo }
        };
    }

    private static BotonIcono Boton(Accion a)
    {
        var b = new BotonIcono { Icono = a.Icono, Reposo = "#5A6473", Encima = a.Encima, Width = 20, Height = 20 };
        ToolTip.SetTip(b, a.Ayuda);
        b.Click += (_, _) => a.Hacer();
        return b;
    }
}
