using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Conversaciones;

/// <summary>Los seis puntitos de donde se agarra una tarjeta para moverla.</summary>
internal sealed class Asa : Canvas
{
    public Asa()
    {
        Width = 10;
        Height = 15;
        Margin = new Thickness(0, 0, 8, 0);
        VerticalAlignment = VerticalAlignment.Center;
        Background = Brushes.Transparent;
        Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
        Opacity = 0.45;
        ToolTip.SetTip(this, "Arrastrar para cambiar el orden");
        PointerEntered += (_, _) => Opacity = 1;
        PointerExited += (_, _) => Opacity = 0.45;
        Children.AddRange(Enumerable.Range(0, 6).Select(i =>
        {
            var punto = new Ellipse { Width = 3, Height = 3, Fill = Estilo.Pincel("#8A94A6") };
            SetLeft(punto, 1 + i % 2 * 5);
            SetTop(punto, 1 + i / 2 * 5);
            return punto;
        }));
    }
}
