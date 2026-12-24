using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Estirar el panel: los costados cambian el ancho y el borde de abajo, cuanta lista se ve.</summary>
internal sealed class Bordes
{
    private sealed record Arrastre(PixelPoint Desde, double Ancho, double Alto, PixelPoint Posicion, int Corrido);

    private readonly Window _ventana;
    private readonly ScrollViewer _lista;
    private readonly Cajon _cajon;
    private readonly Func<int> _corrido;
    private readonly Action<int> _alSoltar;
    private Arrastre? _arrastre;

    public Bordes(Window ventana, ScrollViewer lista, Cajon cajon, Func<int> corrido, Action<int> alSoltar)
    {
        _ventana = ventana;
        _lista = lista;
        _cajon = cajon;
        _corrido = corrido;
        _alSoltar = alSoltar;
    }

    public void Conectar(Control borde, Func<bool> fijo, Action<Bordes, Vector> mover)
    {
        borde.PointerPressed += (_, e) =>
        {
            if (fijo() || !e.GetCurrentPoint(borde).Properties.IsLeftButtonPressed) return;
            _arrastre = new Arrastre(EnPantalla(e), _ventana.Width, _lista.MaxHeight, _ventana.Position, _corrido());
            e.Pointer.Capture(borde);
        };
        borde.PointerMoved += (_, e) =>
        {
            if (_arrastre is not { } a) return;
            var hasta = EnPantalla(e);
            mover(this, new Vector(hasta.X - a.Desde.X, hasta.Y - a.Desde.Y) / _ventana.RenderScaling);
        };
        borde.PointerCaptureLost += (_, _) => Soltar();
        borde.PointerReleased += (_, _) => Soltar();
    }

    public void Derecho(Vector delta) => _ventana.Width = Acotar(_arrastre!.Ancho + delta.X);

    public void Izquierdo(Vector delta)
    {
        var a = _arrastre!;
        var ancho = Acotar(a.Ancho - delta.X);
        _ventana.Width = ancho;
        _ventana.Position = a.Posicion.WithX(a.Posicion.X + (int)Math.Round((a.Ancho - ancho) * _ventana.RenderScaling));
    }

    public void Inferior(Vector delta)
    {
        var techo = Preferencias.AltoMaximo;
        if (_ventana.Screens.ScreenFromWindow(_ventana) is { } pantalla)
        {
            var resto = _ventana.Bounds.Height - Math.Max(_lista.Bounds.Height, _cajon.IsVisible ? _cajon.Bounds.Height : 0);
            var debajo = pantalla.WorkingArea.Bottom - _ventana.Position.Y;
            techo = Math.Max(Preferencias.AltoMinimo, debajo / _ventana.RenderScaling - resto);
        }
        _lista.MaxHeight = Math.Clamp(_arrastre!.Alto + delta.Y, Preferencias.AltoMinimo, techo);
    }

    private double Acotar(double ancho) =>
        Math.Clamp(ancho - _cajon.Ocupa, Preferencias.AnchoMinimo, Preferencias.AnchoMaximo) + _cajon.Ocupa;

    private PixelPoint EnPantalla(PointerEventArgs e) => _ventana.PointToScreen(e.GetPosition(_ventana));

    private void Soltar()
    {
        if (_arrastre is not { } a) return;
        _arrastre = null;
        _alSoltar(a.Corrido);
    }
}
