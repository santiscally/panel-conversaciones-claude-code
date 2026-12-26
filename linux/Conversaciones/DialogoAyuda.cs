using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Conversaciones;

/// <summary>Como funciona el panel.</summary>
internal sealed class DialogoAyuda : Dialogo
{
    public DialogoAyuda(double altoDePantalla) : base("Cómo funciona", 490)
    {
        var contenido = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
        foreach (var (titulo, renglones) in Ayuda.Secciones)
        {
            var encabezado = Estilo.Texto(titulo, 11.5, Estilo.Verde, peso: FontWeight.SemiBold);
            encabezado.Margin = new Thickness(0, contenido.Children.Count == 0 ? 8 : 14, 0, 6);
            contenido.Children.Add(encabezado);
            contenido.Children.AddRange(renglones.Select(Fila));
        }
        var entendido = Principal(Boton("Entendido", Close));
        entendido.HorizontalAlignment = HorizontalAlignment.Right;
        entendido.Margin = new Thickness(0, 12, 0, 0);
        Armar(
            Encabezado("info", Estilo.Verde, "Cómo funciona"),
            new ScrollViewer
            {
                Classes = { "fino" }, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxHeight = Math.Clamp(altoDePantalla - 190, 200, 560), Content = contenido
            },
            entendido);
        Opened += (_, _) => entendido.Focus(NavigationMethod.Tab);
    }

    private static Control Fila(Renglon r)
    {
        var dibujo = Dibujo(r);
        dibujo.VerticalAlignment = VerticalAlignment.Top;
        dibujo.HorizontalAlignment = HorizontalAlignment.Center;
        var textos = new StackPanel
        {
            Spacing = 1, Children = { Estilo.Texto(r.Titulo, 12, "#E6EAF0", true, FontWeight.SemiBold), ConComandos(r.Texto) }
        };
        Grid.SetColumn(textos, 1);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("28,*"), Margin = new Thickness(0, 0, 0, 9), Children = { dibujo, textos }
        };
    }

    // Lo que va entre acentos graves es un comando.
    private static TextBlock ConComandos(string texto)
    {
        var bloque = Estilo.Texto("", 11, "#8A94A6", true);
        bloque.Inlines!.AddRange(texto.Split('`').Select((parte, i) => i % 2 == 0
            ? new Run(parte)
            : new Run(parte) { FontFamily = new FontFamily("monospace"), Foreground = Estilo.Pincel("#86EFAC") }));
        return bloque;
    }

    private static Control Dibujo(Renglon r) => r.Dibujo switch
    {
        "punto" => new Ellipse { Width = 7, Height = 7, Fill = Estilo.Pincel("#60A5FA"), Margin = new Thickness(0, 5, 0, 0) },
        "borde" => new Border
        {
            Width = 15, Height = 11, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 3, 0, 0),
            BorderThickness = new Thickness(1.6), BorderBrush = Estilo.Pincel(Estilo.Verde)
        },
        "barra" => new Border
        {
            Width = 16, Height = 4, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 7, 0, 0),
            Background = Estilo.Pincel("#33FFFFFF"),
            Child = new Border
            {
                Width = 9, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2),
                Background = Estilo.Pincel(Estilo.Verde)
            }
        },
        "asa" => new Asa { Margin = new Thickness(0, 2, 0, 0), IsHitTestVisible = false, Opacity = 1 },
        { Length: 1 } => Estilo.Texto(r.Dibujo, 12, char.IsDigit(r.Dibujo[0]) ? Estilo.Verde : "#8A94A6", peso: FontWeight.Bold),
        _ => new BotonIcono { Icono = r.Dibujo, Reposo = r.Color ?? "#8A94A6", Width = 18, Height = 18, IsHitTestVisible = false, Focusable = false }
    };
}
