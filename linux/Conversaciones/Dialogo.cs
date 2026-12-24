using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;

namespace Conversaciones;

/// <summary>La base de las ventanas que se abren sobre el panel.</summary>
internal abstract class Dialogo : Window
{
    protected Dialogo(string titulo, double ancho)
    {
        Title = titulo;
        Width = ancho;
        SizeToContent = SizeToContent.Height;
        WindowDecorations = WindowDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    public Task Abrir(Window duena)
    {
        Topmost = duena.Topmost;
        return ShowDialog(duena);
    }

    protected void Armar(params Control[] piezas)
    {
        var contenido = new StackPanel();
        contenido.Children.AddRange(piezas);
        var marco = new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = Estilo.Pincel("#161A20"),
            BorderBrush = Estilo.Pincel("#2EFFFFFF"),
            BorderThickness = new Thickness(1),
            BoxShadow = BoxShadows.Parse("0 0 26 0 #99000000"),
            Margin = new Thickness(13),
            Padding = new Thickness(18, 16),
            Child = contenido
        };
        marco.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
        };
        Content = marco;
    }

    protected static Control Encabezado(string icono, string color, string texto)
    {
        var titulo = Estilo.Texto(texto, 13.5, Estilo.Claro, peso: FontWeight.SemiBold);
        titulo.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        var dibujo = new BotonIcono { Icono = icono, Reposo = color, IsHitTestVisible = false, Focusable = false };
        return new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8, Children = { dibujo, titulo }
        };
    }

    protected static Button Boton(string texto, Action alTocar)
    {
        var b = new Button { Content = texto, Theme = (ControlTheme)Application.Current!.FindResource("Chato")! };
        b.Click += (_, _) => alTocar();
        return b;
    }

    protected static Button Pintar(Button b, string fondo, string borde, string letra)
    {
        b.Background = Estilo.Pincel(fondo);
        b.BorderBrush = Estilo.Pincel(borde);
        b.Foreground = Estilo.Pincel(letra);
        return b;
    }

    protected static Button Principal(Button b) => Pintar(b, "#3C4553", "#5A6473", Estilo.Claro);
}
