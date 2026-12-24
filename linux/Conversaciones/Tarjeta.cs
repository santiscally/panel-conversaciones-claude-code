using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Una conversacion del panel. Se actualiza en el lugar: rehacerla cortaria la animacion y los clicks.</summary>
internal sealed class Tarjeta : Border
{
    private const double AireDeSombra = 12;

    private readonly bool _bloqueado;
    private readonly Halo _halo = new();
    private readonly Barra _barra = new();
    private readonly TextBlock _titulo = Estilo.Texto("", 12.5, Estilo.Claro, peso: FontWeight.SemiBold);
    private readonly TextBlock _subtitulo = Estilo.Texto("", 10.5, "#8CB39C");
    private readonly TextBlock _resumen = Estilo.Texto("", 10, "#78828F", true);
    private readonly TextBlock _dato = Estilo.Texto("", 10, Estilo.Tenue);
    private readonly WrapPanel _chips = new() { HorizontalAlignment = HorizontalAlignment.Right };
    private readonly Ellipse _punto = new()
    {
        Width = 7, Height = 7, Margin = new Thickness(6, 0, 1, 0), VerticalAlignment = VerticalAlignment.Center
    };

    public Tarjeta(Ficha ficha, bool bloqueado, Action<Ficha> alTocar)
    {
        Ficha = ficha;
        _bloqueado = bloqueado;
        CornerRadius = new CornerRadius(9);
        Cursor = new Cursor(StandardCursorType.Hand);
        Background = Estilo.Pincel(Estilo.DeTarjeta(bloqueado, false));
        Margin = bloqueado ? new Thickness(AireDeSombra, 0, AireDeSombra, 7) : new Thickness(0, 0, 0, 7);
        if (bloqueado) Enmarcar(this);
        Child = new Panel { Children = { Cuerpo(), _halo } };
        PointerEntered += (_, _) => Background = Estilo.Pincel(Estilo.DeTarjeta(_bloqueado, true));
        PointerExited += (_, _) => Background = Estilo.Pincel(Estilo.DeTarjeta(_bloqueado, false));
        Tapped += (_, _) => alTocar(Ficha);
        Mostrar(ficha);
    }

    public Ficha Ficha { get; private set; }

    public bool Trabajando => _halo.IsVisible;

    public void Mostrar(Ficha ficha)
    {
        Ficha = ficha;
        _titulo.Text = ficha.Titulo;
        _subtitulo.Text = ficha.Subtitulo;
        _barra.Fijar(ficha.Contexto.Porcentaje);
        _dato.Text = ficha.Contexto.Hay ? ficha.Contexto.Texto : "sin datos de contexto";
        Resumir(ficha.Recap ?? ficha.UltimoPedido, ficha.Recap is not null);
        Etiquetar(ficha.Conv.Etiquetas);
        ToolTip.SetTip(this, $"{ficha.Conv.Cwd}\nclaude --resume {ficha.Conv.Sesion}");
        Estado(ficha.Viva);
    }

    public void Estado(SesionViva? viva)
    {
        _halo.IsVisible = viva is { Trabajando: true };
        _punto.Fill = Estilo.Pincel(viva is null ? "#39404D" : "#60A5FA");
        ToolTip.SetTip(_punto, viva is null
            ? "No está abierta en ninguna terminal"
            : viva.Remota ? "Abierta en una terminal, con Remote Control" : "Abierta en una terminal");
    }

    internal static void Enmarcar(Border b)
    {
        b.BorderBrush = Estilo.Pincel("#33FFFFFF");
        b.BorderThickness = new Thickness(1);
        b.BoxShadow = BoxShadows.Parse("0 3 14 0 #B3000000");
    }

    private Control Cuerpo()
    {
        _titulo.VerticalAlignment = VerticalAlignment.Center;
        _subtitulo.Margin = new Thickness(0, 1, 0, 0);
        _resumen.Margin = new Thickness(0, 3, 0, 0);
        _resumen.LineHeight = 13;
        _resumen.TextTrimming = TextTrimming.CharacterEllipsis;
        _dato.HorizontalAlignment = HorizontalAlignment.Right;
        _dato.Margin = new Thickness(0, 5, 0, 0);
        _chips.Margin = new Thickness(0, 3, 0, 0);
        Grid.SetColumn(_punto, 1);
        Grid.SetColumn(_barra, 1);

        var barra = new Grid
        {
            Margin = new Thickness(0, 7, 0, 0), ColumnDefinitions = new ColumnDefinitions("2*,*"), Children = { _barra }
        };
        var detalle = new StackPanel { Children = { _subtitulo, _resumen, barra, _dato, _chips } };
        Grid.SetRow(detalle, 1);
        Grid.SetColumnSpan(detalle, 2);
        return new Grid
        {
            Margin = new Thickness(10, 8, 10, 9),
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            RowDefinitions = new RowDefinitions("20,Auto"),
            Children = { _titulo, _punto, detalle }
        };
    }

    private void Resumir(string? texto, bool esRecap)
    {
        _resumen.IsVisible = texto is not null;
        if (texto is null || Equals(_resumen.Tag, (texto, esRecap))) return;
        _resumen.Tag = (texto, esRecap);
        _resumen.MaxLines = esRecap ? 3 : 1;
        _resumen.Inlines!.Clear();
        if (esRecap)
            _resumen.Inlines.Add(new Run("recap: ") { FontWeight = FontWeight.SemiBold, Foreground = Estilo.Pincel("#9AA4B5") });
        _resumen.Inlines.Add(new Run(texto) { FontStyle = FontStyle.Italic });
    }

    private void Etiquetar(IReadOnlyList<Etiqueta> etiquetas)
    {
        _chips.IsVisible = etiquetas.Count > 0;
        if (_chips.Tag is IReadOnlyList<Etiqueta> puestas && puestas.SequenceEqual(etiquetas)) return;
        _chips.Tag = etiquetas;
        _chips.Children.Clear();
        _chips.Children.AddRange(etiquetas.Select(Chip));
    }

    private static Control Chip(Etiqueta e) => new Border
    {
        Background = Estilo.Pincel(Estilo.DeEtiqueta(e.Color)),
        CornerRadius = new CornerRadius(3),
        Padding = new Thickness(4, 0, 4, 1),
        Margin = new Thickness(3, 2, 0, 0),
        Child = Estilo.Texto(e.Nombre, 8.5, "#10141A", peso: FontWeight.SemiBold)
    };
}
