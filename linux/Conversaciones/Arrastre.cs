using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;

namespace Conversaciones;

/// <summary>Cambiar el orden arrastrando. La captura la tiene la lista, que no se mueve de lugar.</summary>
internal sealed class Arrastre
{
    private readonly StackPanel _lista;
    private readonly Action<IReadOnlyList<string>> _alCambiar;
    private readonly TranslateTransform _corrida = new();
    private Tarjeta? _tarjeta;
    private IReadOnlyList<string> _antes = [];
    private double _inicio;
    private double _salto;

    public Arrastre(StackPanel lista, Action<IReadOnlyList<string>> alCambiar)
    {
        _lista = lista;
        _alCambiar = alCambiar;
        lista.PointerMoved += (_, e) => Mover(e.GetPosition(lista).Y);
        lista.PointerReleased += (_, _) => Soltar();
        lista.PointerCaptureLost += (_, _) => Soltar();
    }

    public bool Activo => _tarjeta is not null;

    public void Empezar(Tarjeta tarjeta, PointerPressedEventArgs e)
    {
        _tarjeta = tarjeta;
        _antes = Ids();
        _inicio = e.GetPosition(_lista).Y;
        _salto = _corrida.Y = 0;
        tarjeta.RenderTransform = _corrida;
        tarjeta.Levantar(true);
        e.Pointer.Capture(_lista);
    }

    private void Mover(double y)
    {
        if (_tarjeta is null) return;
        for (var paso = Paso(y); paso != 0; paso = Paso(y))
        {
            var desde = _lista.Children.IndexOf(_tarjeta);
            var vecina = _lista.Children[desde + paso];
            _lista.Children.Move(desde, desde + paso);
            _salto += paso * Alto(vecina);
            Deslizar(vecina, paso * Alto(_tarjeta));
        }
        _corrida.Y = y - _inicio - _salto;
    }

    private int Paso(double y)
    {
        var actual = _lista.Children.IndexOf(_tarjeta!);
        var arriba = _lista.Children.Take(actual).Sum(Alto);
        if (actual > 0 && y < arriba - Alto(_lista.Children[actual - 1]) / 2) return -1;
        if (actual == _lista.Children.Count - 1) return 0;
        return y > arriba + Alto(_tarjeta!) + Alto(_lista.Children[actual + 1]) / 2 ? 1 : 0;
    }

    private void Soltar()
    {
        if (_tarjeta is not { } t) return;
        _tarjeta = null;
        t.Levantar(false);
        t.RenderTransform = null;
        Deslizar(t, _corrida.Y);
        var ahora = Ids();
        if (!ahora.SequenceEqual(_antes)) _alCambiar(ahora);
    }

    private List<string> Ids() => _lista.Children.OfType<Tarjeta>().Select(t => t.Ficha.Conv.Id).ToList();

    private static double Alto(Control c) => c.Bounds.Height + c.Margin.Top + c.Margin.Bottom;

    private static void Deslizar(Control c, double desde) => _ = new Animation
    {
        Duration = TimeSpan.FromMilliseconds(150),
        Easing = new CubicEaseOut(),
        Children =
        {
            new KeyFrame { Cue = new Cue(0), Setters = { new Setter(TranslateTransform.YProperty, desde) } },
            new KeyFrame { Cue = new Cue(1), Setters = { new Setter(TranslateTransform.YProperty, 0d) } }
        }
    }.RunAsync(c);
}
