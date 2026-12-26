using System;
using System.Linq;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Conversaciones.Nucleo;

namespace Conversaciones;

public partial class VentanaPanel
{
    private const double Aire = 12;

    private readonly DispatcherTimer _recordar = new() { Interval = TimeSpan.FromMilliseconds(800) };
    private Preferencias _preferencias = Preferencias.Leer();

    private bool Bloqueado => _preferencias.Bloqueado;
    private bool Colapsado => _preferencias.Colapsado;

    private void ConectarVentana()
    {
        var deslizador = this.FindControl<ScrollViewer>("deslizador")!;
        Width = _preferencias.Ancho;
        deslizador.MaxHeight = _preferencias.AltoLista;
        if (_preferencias is { X: { } x, Y: { } y }) Position = new PixelPoint(x, y);

        this.FindControl<Grid>("barraTitulo")!.PointerPressed += (_, e) =>
        {
            if (!Bloqueado && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
        };
        Boton("btnNuevo").Flyout = new MenuNuevo(this, Avisar, () => Hacer("No pude releer las carpetas", Releer));
        Boton("btnCerrar").Click += (_, _) => Close();
        Boton("btnMinimizar").Click += (_, _) => WindowState = WindowState.Minimized;
        Boton("btnCandado").Click += (_, _) => Cambiar(_preferencias with { Bloqueado = !Bloqueado });
        Boton("btnArriba").Click += (_, _) => Cambiar(_preferencias with { Arriba = !_preferencias.Arriba });
        Boton("btnColapsar").Click += (_, _) => Colapsar();
        Boton("btnAyuda").Click += (_, _) => Hacer("No pude abrir la ayuda", () => new DialogoAyuda(AltoDePantalla()).Abrir(this));
        this.FindControl<PanelCuentas>("cuentas")!.Conectar(
            () => PedirLogin("Claude Code", "claude auth login", "Es una sola para todas las conversaciones: también puede cambiar la de las que ya tenés abiertas."),
            () => PedirLogin("GitHub", "gh auth login", "La cuenta de gh es la de toda la computadora, no solo la del panel."));
        ConectarCajon(deslizador);
        ConectarBordes(deslizador);

        _recordar.Tick += (_, _) => Recordar();
        PositionChanged += (_, _) => { _recordar.Stop(); _recordar.Start(); };
        Opened += (_, _) => { Ubicar(); Entrar(); };
        Closing += (_, _) => Recordar();
        Vestir();
    }

    private void Colapsar()
    {
        if (_cajon.IsVisible) _ = PonerCajon(VistaCajon.Ninguna);
        Cambiar(_preferencias with { Colapsado = !Colapsado });
    }

    private BotonIcono Boton(string nombre) => this.FindControl<BotonIcono>(nombre)!;

    private void ConectarBordes(ScrollViewer deslizador)
    {
        var bordes = new Bordes(this, deslizador, _cajon, () => Corrido, SoltarBorde);
        bordes.Conectar(this.FindControl<Border>("bordeIzquierdo")!, () => Bloqueado, (b, d) => b.Izquierdo(d));
        bordes.Conectar(this.FindControl<Border>("bordeDerecho")!, () => Bloqueado, (b, d) => b.Derecho(d));
        bordes.Conectar(this.FindControl<Border>("bordeInferior")!, () => Bloqueado || Colapsado, (b, d) => b.Inferior(d));
    }

    private void Cambiar(Preferencias nuevas)
    {
        var rehacer = nuevas.Bloqueado != Bloqueado;
        _preferencias = nuevas;
        Vestir();
        Recordar();
        if (!rehacer) return;
        _lista.Children.Clear();
        Pintar(_grupos);
        MostrarEstado();
    }

    private void Recordar()
    {
        _recordar.Stop();
        if (WindowState != WindowState.Normal || !IsVisible) return;
        _preferencias = _preferencias with
        {
            X = Position.X + Corrido, Y = Position.Y, Ancho = Width - _cajon.Ocupa,
            AltoLista = this.FindControl<ScrollViewer>("deslizador")!.MaxHeight
        };
        try { _preferencias.Guardar(); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            Avisar("No pude guardar la posición del panel: " + ex.Message);
        }
    }

    private void Ubicar()
    {
        var medida = PixelSize.FromSize(Bounds.Size, RenderScaling);
        var pantalla = _preferencias.X is null ? Screens.Primary : LaQueMasTapa(new PixelRect(Position, medida));
        if ((pantalla ?? Screens.All.FirstOrDefault())?.WorkingArea is not { } area) return;
        var deseada = _preferencias.X is null
            ? new PixelPoint(area.Right - medida.Width - 20, area.Y + 20)
            : Position;
        Position = new PixelPoint(
            Math.Max(area.X, Math.Min(deseada.X, area.Right - medida.Width)),
            Math.Max(area.Y, Math.Min(deseada.Y, area.Bottom - medida.Height)));
    }

    private Screen? LaQueMasTapa(PixelRect ventana)
    {
        var tapada = Screens.All
            .Select(p => (Pantalla: p, Comun: p.Bounds.Intersect(ventana)))
            .Where(p => p.Comun is { Width: > 0, Height: > 0 })
            .OrderByDescending(p => (long)p.Comun.Width * p.Comun.Height)
            .FirstOrDefault().Pantalla;
        return tapada ?? Screens.Primary;
    }

    private void Entrar()
    {
        var fondo = this.FindControl<Border>("fondo")!;
        fondo.RenderTransformOrigin = RelativePoint.Center;
        _ = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(340),
            Easing = new CubicEaseOut(),
            Children =
            {
                Cuadro(0, new Setter(OpacityProperty, 0d), new Setter(ScaleTransform.ScaleXProperty, 0.94), new Setter(ScaleTransform.ScaleYProperty, 0.94)),
                Cuadro(1, new Setter(OpacityProperty, 1d), new Setter(ScaleTransform.ScaleXProperty, 1d), new Setter(ScaleTransform.ScaleYProperty, 1d))
            }
        }.RunAsync(fondo);
    }

    private static KeyFrame Cuadro(double momento, params Setter[] valores)
    {
        var cuadro = new KeyFrame { Cue = new Cue(momento) };
        cuadro.Setters.AddRange(valores);
        return cuadro;
    }

    // Bloqueado, el panel pierde el fondo y cada pieza pasa a tener el suyo.
    private void Vestir()
    {
        var fondo = this.FindControl<Border>("fondo")!;
        fondo.Background = Bloqueado ? null : Estilo.Pincel("#161A20");
        fondo.BorderBrush = Bloqueado ? null : Estilo.Pincel("#2EFFFFFF");
        fondo.BorderThickness = new Thickness(1);
        fondo.BoxShadow = Bloqueado ? default : BoxShadows.Parse("0 3 16 0 #8C000000");
        fondo.Padding = Bloqueado ? new Thickness(14 - Aire, 12) : new Thickness(14, 12);
        this.FindControl<StackPanel>("cabecera")!.Margin = Bloqueado ? new Thickness(Aire, 0, Aire, 10) : new Thickness(0, 0, 0, 10);
        _lista.Margin = Bloqueado ? new Thickness(0, 4, 0, 10) : default;
        this.FindControl<Grid>("chipTitulo")!.IsVisible = !Bloqueado;
        this.FindControl<PanelCuentas>("cuentas")!.IsVisible = !Bloqueado;
        VestirChip(this.FindControl<Border>("chipBotones")!, new Thickness(5, 3));
        VestirChip(this.FindControl<Border>("chipCuota")!, new Thickness(10, 6, 10, 7));

        // El canal de la barra de scroll sale del margen del panel: asi no le roba ancho a las tarjetas.
        var deslizador = this.FindControl<ScrollViewer>("deslizador")!;
        deslizador.Margin = new Thickness(0, 0, -fondo.Padding.Right, 0);
        deslizador.Padding = new Thickness(0, 0, fondo.Padding.Right, 0);
        deslizador.IsVisible = !Colapsado;
        Topmost = _preferencias.Arriba;
        _cajon.Vestir(Bloqueado);
        VestirBotonesDelCajon();
        VestirBotones();
        VestirCursores();
        Resumir();
    }

    private void VestirChip(Border chip, Thickness relleno)
    {
        chip.Background = Bloqueado ? Estilo.Pincel(Estilo.DeTarjeta(true, false)) : null;
        chip.Padding = Bloqueado ? relleno : default;
        chip.BorderThickness = default;
        chip.BoxShadow = default;
        if (Bloqueado) Tarjeta.Enmarcar(chip);
    }

    private void VestirBotones()
    {
        var candado = Boton("btnCandado");
        candado.Icono = Bloqueado ? "candado-cerrado" : "candado-abierto";
        candado.Reposo = Bloqueado ? "#E0A45A" : "#8A94A6";
        ToolTip.SetTip(candado, Bloqueado ? "Soltar el panel" : "Fijar la posición y quitar el fondo");

        var arriba = Boton("btnArriba");
        arriba.Relleno = _preferencias.Arriba;
        arriba.Reposo = _preferencias.Arriba ? Estilo.Verde : "#8A94A6";
        ToolTip.SetTip(arriba, _preferencias.Arriba ? "Siempre arriba: sí" : "Siempre arriba: no");

        var colapsar = Boton("btnColapsar");
        colapsar.Icono = Colapsado ? "abajo" : "arriba";
        ToolTip.SetTip(colapsar, Colapsado ? "Desplegar el panel" : "Colapsar a la cabecera");
    }

    private void VestirCursores()
    {
        var costado = new Cursor(Bloqueado ? StandardCursorType.Arrow : StandardCursorType.SizeWestEast);
        this.FindControl<Border>("bordeIzquierdo")!.Cursor = costado;
        this.FindControl<Border>("bordeDerecho")!.Cursor = costado;
        this.FindControl<Border>("bordeInferior")!.Cursor =
            new Cursor(Bloqueado || Colapsado ? StandardCursorType.Arrow : StandardCursorType.SizeNorthSouth);
        this.FindControl<Grid>("barraTitulo")!.Cursor =
            new Cursor(Bloqueado ? StandardCursorType.Arrow : StandardCursorType.SizeAll);
    }
}
