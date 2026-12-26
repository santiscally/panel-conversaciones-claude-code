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

/// <summary>Algo que se puede cambiar de lugar arrastrando. Levantado va por encima de los demas.</summary>
internal interface IArrastrable
{
    string Clave { get; }
    void Levantar(bool arriba);
}

/// <summary>Cambiar el orden arrastrando. La captura la tiene la lista, que no se mueve de lugar.</summary>
internal sealed class Arrastre
{
    private readonly StackPanel _lista;
    private readonly Action<IReadOnlyList<string>> _alCambiar;
    private readonly TranslateTransform _corrida = new();
    private Control? _agarrado;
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

    public bool Activo => _agarrado is not null;

    public void Empezar<T>(T cosa, PointerPressedEventArgs e) where T : Control, IArrastrable
    {
        _agarrado = cosa;
        _antes = Claves();
        _inicio = e.GetPosition(_lista).Y;
        _salto = _corrida.Y = 0;
        cosa.RenderTransform = _corrida;
        cosa.Levantar(true);
        e.Pointer.Capture(_lista);
    }

    private void Mover(double y)
    {
        if (_agarrado is null) return;
        for (var paso = Paso(y); paso != 0; paso = Paso(y))
        {
            var desde = _lista.Children.IndexOf(_agarrado);
            var vecina = _lista.Children[desde + paso];
            _lista.Children.Move(desde, desde + paso);
            _salto += paso * Alto(vecina);
            Deslizar(vecina, paso * Alto(_agarrado));
        }
        _corrida.Y = y - _inicio - _salto;
    }

    // Cuenta lo que se movio y no donde esta: una carpeta desplegada es alta y se la agarra de arriba.
    private int Paso(double y)
    {
        var actual = _lista.Children.IndexOf(_agarrado!);
        var movido = y - _inicio - _salto;
        if (actual > 0 && movido < -Alto(_lista.Children[actual - 1]) / 2) return -1;
        return actual < _lista.Children.Count - 1 && movido > Alto(_lista.Children[actual + 1]) / 2 ? 1 : 0;
    }

    private void Soltar()
    {
        if (_agarrado is not { } t) return;
        _agarrado = null;
        ((IArrastrable)t).Levantar(false);
        t.RenderTransform = null;
        Deslizar(t, _corrida.Y);
        var ahora = Claves();
        if (!ahora.SequenceEqual(_antes)) _alCambiar(ahora);
    }

    private List<string> Claves() => _lista.Children.OfType<IArrastrable>().Select(t => t.Clave).ToList();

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
