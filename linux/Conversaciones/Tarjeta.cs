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
using Avalonia.VisualTree;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Lo que se puede hacer desde una tarjeta.</summary>
internal interface IAcciones
{
    void Abrir(Charla charla);
    void AbrirRemoto(Ficha ficha);
    void Etiquetar(Ficha ficha);
    void Archivar(Ficha ficha);
    void Quitar(Ficha ficha);
    void Sumar(Charla charla);
    void Borrar(IReadOnlyList<Charla> charlas);
    void Arrastrar(Tarjeta tarjeta, PointerPressedEventArgs e);
}

/// <summary>Una conversacion del panel. Se actualiza en el lugar: rehacerla cortaria la animacion y los clicks.</summary>
internal sealed class Tarjeta : Border
{
    private const double AireDeSombra = 12;

    private const string Apagado = "#5A6473";

    private readonly bool _bloqueado;
    private readonly IAcciones _acciones;
    private readonly BotonIcono _remoto;
    private readonly Halo _halo = new();
    private readonly Barra _barra = new();
    private readonly TextBlock _titulo = Estilo.Texto("", 12.5, Estilo.Claro, peso: FontWeight.SemiBold);
    private readonly TextBlock _subtitulo = Estilo.Texto("", 10.5, "#8CB39C");
    private readonly TextBlock _resumen = Estilo.Texto("", 10, "#78828F", true);
    private readonly TextBlock _dato = Estilo.Texto("", 10, Estilo.Tenue);
    private readonly WrapPanel _chips = new() { HorizontalAlignment = HorizontalAlignment.Right };
    private readonly Ellipse _punto = new()
    {
        Width = 7, Height = 7, Margin = new Thickness(6, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center
    };

    public Tarjeta(Ficha ficha, bool bloqueado, IAcciones acciones)
    {
        Ficha = ficha;
        _bloqueado = bloqueado;
        _acciones = acciones;
        _remoto = Boton("antena", Estilo.Claro, "", acciones.AbrirRemoto);
        CornerRadius = new CornerRadius(9);
        Cursor = new Cursor(StandardCursorType.Hand);
        Background = Estilo.Pincel(Estilo.DeTarjeta(bloqueado, false));
        Margin = bloqueado ? new Thickness(AireDeSombra, 0, AireDeSombra, 7) : new Thickness(0, 0, 0, 7);
        if (bloqueado) Enmarcar(this);
        Child = new Panel { Children = { Cuerpo(), _halo } };
        PointerEntered += (_, _) => Background = Estilo.Pincel(Estilo.DeTarjeta(_bloqueado, true));
        PointerExited += (_, _) => Background = Estilo.Pincel(Estilo.DeTarjeta(_bloqueado, false));
        Tapped += (_, e) => { if (!EsBoton(e.Source, this)) acciones.Abrir(Ficha.Charla); };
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

    /// <summary>Mientras se la arrastra va por encima de las demas.</summary>
    public void Levantar(bool arriba)
    {
        ZIndex = arriba ? 10 : 0;
        Background = Estilo.Pincel(arriba ? Estilo.DeTarjeta(true, true) : Estilo.DeTarjeta(_bloqueado, false));
        BoxShadow = arriba ? BoxShadows.Parse("0 5 18 0 #8C000000") : default;
    }

    public void Estado(SesionViva? viva, bool remotoPermitido = true)
    {
        var remota = viva is { Remota: true };
        _remoto.Reposo = remota ? Estilo.Verde : remotoPermitido ? Apagado : "#3A4150";
        ToolTip.SetTip(_remoto, remota ? "Está disponible en el celular"
            : !remotoPermitido ? "Tu organización deshabilitó Remote Control"
            : viva is null ? "Abrir con Remote Control: queda disponible en el celular"
            : "Abierta sin Remote Control: escribí /remote-control en esa terminal");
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

    /// <summary>Si lo que se toco es un boton, el asa o las etiquetas, y no la tarjeta en si.</summary>
    internal static bool EsBoton(object? origen, Visual limite) =>
        (origen as Visual)?.GetSelfAndVisualAncestors().TakeWhile(v => v != limite).Any(v => v is Button or Asa or WrapPanel) ?? false;

    private BotonIcono Boton(string icono, string encima, string ayuda, Action<Ficha> alTocar)
    {
        var b = new BotonIcono { Icono = icono, Reposo = Apagado, Encima = encima, Width = 20, Height = 20 };
        ToolTip.SetTip(b, ayuda);
        b.Click += (_, _) => alTocar(Ficha);
        return b;
    }

    private Control Botonera() => new StackPanel
    {
        Orientation = Orientation.Horizontal,
        VerticalAlignment = VerticalAlignment.Center,
        Children =
        {
            _punto, _remoto,
            Boton("etiqueta", "#A78BFA", "Etiquetas", _acciones.Etiquetar),
            Boton("archivar", Estilo.Verde, "Archivar: la esconde del panel, sin borrar nada", _acciones.Archivar),
            Boton("cerrar", Estilo.Rojo, "Quitar del panel", _acciones.Quitar),
            Boton("tacho", "#EF4444", "Borrar la charla para siempre", f => _acciones.Borrar([f.Charla]))
        }
    };

    private Control Cuerpo()
    {
        var asa = new Asa();
        asa.PointerPressed += (_, e) =>
        {
            e.Handled = true;
            if (e.GetCurrentPoint(asa).Properties.IsLeftButtonPressed) _acciones.Arrastrar(this, e);
        };
        var botones = Botonera();
        _chips.Background = Brushes.Transparent;
        _chips.Tapped += (_, _) => _acciones.Etiquetar(Ficha);
        _titulo.VerticalAlignment = VerticalAlignment.Center;
        _subtitulo.Margin = new Thickness(0, 1, 0, 0);
        _resumen.Margin = new Thickness(0, 3, 0, 0);
        _resumen.LineHeight = 13;
        _resumen.TextTrimming = TextTrimming.CharacterEllipsis;
        _dato.HorizontalAlignment = HorizontalAlignment.Right;
        _dato.Margin = new Thickness(0, 5, 0, 0);
        _chips.Margin = new Thickness(0, 3, 0, 0);
        Grid.SetRowSpan(asa, 2);
        Grid.SetColumn(_titulo, 1);
        Grid.SetColumn(botones, 2);
        Grid.SetColumn(_barra, 1);

        var barra = new Grid
        {
            Margin = new Thickness(0, 7, 0, 0), ColumnDefinitions = new ColumnDefinitions("2*,*"), Children = { _barra }
        };
        var detalle = new StackPanel { Children = { _subtitulo, _resumen, barra, _dato, _chips } };
        Grid.SetRow(detalle, 1);
        Grid.SetColumn(detalle, 1);
        Grid.SetColumnSpan(detalle, 2);
        return new Grid
        {
            Margin = new Thickness(10, 8, 10, 9),
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            RowDefinitions = new RowDefinitions("20,Auto"),
            Children = { asa, _titulo, botones, detalle }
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
        _chips.Children.AddRange(etiquetas.Select(e => Chip(e)));
    }

    internal static Border Chip(Etiqueta e, double letra = 8.5) => new()
    {
        Background = Estilo.Pincel(Estilo.DeEtiqueta(e.Color)),
        CornerRadius = new CornerRadius(3),
        Padding = new Thickness(letra / 2, 0, letra / 2, 1),
        Margin = new Thickness(3, 2, 0, 0),
        Child = Estilo.Texto(e.Nombre, letra, "#10141A", peso: FontWeight.SemiBold)
    };
}
