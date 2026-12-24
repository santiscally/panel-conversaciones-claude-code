using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Conversaciones.Nucleo;

namespace Conversaciones;

internal enum VistaCajon { Ninguna, Archivo, Historial }

/// <summary>El costado del panel: las archivadas o todas las charlas que hay en disco.</summary>
internal sealed class Cajon : Border
{
    public const double Ancho = 314;
    private static readonly TimeSpan EntreRelecturas = TimeSpan.FromSeconds(10);
    private const string Encendido = "#7DD3FC", Apagado = "#5A6473";

    private readonly TextBlock _titulo = Estilo.Texto("", 11, "#C6CEDA", peso: FontWeight.SemiBold);
    private readonly BotonIcono _cerrar = Icono("cerrar", "Cerrar el cajón");
    private readonly TextBox _buscar = new() { Classes = { "caja" }, PlaceholderText = "Buscar por nombre o carpeta…", FontSize = 11, MinHeight = 26, Padding = new Thickness(7, 4) };
    private readonly BotonIcono _porFecha = Icono("calendario", "Ordenar por fecha");
    private readonly BotonIcono _porTamano = Icono("tamano", "Ordenar por tamaño");
    private readonly Grid _barra;
    private readonly TextBlock _cuantas = Estilo.Texto("", 11, "#C7CEDA");
    private readonly Border _seleccion;
    private readonly ItemsControl _lista = new() { ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel()) };
    private readonly TextBlock _vacio = Estilo.Texto("", 11, Estilo.Tenue, true);
    private readonly HashSet<string> _tildadas = new();
    private readonly Border _marco = new() { CornerRadius = new CornerRadius(9) };

    private IAcciones? _acciones;
    private IReadOnlyList<Conversacion> _archivadas = [];
    private IReadOnlyList<Charla>? _charlas;
    private IReadOnlyList<Charla> _aLaVista = [];
    private OrdenHistorial _orden = OrdenHistorial.Fecha;
    private bool _bloqueado;
    private string _sello = "";
    private int _lecturas;
    private DateTime _leido;

    public Cajon()
    {
        IsVisible = false;
        Width = Ancho;
        Padding = new Thickness(14, 0, 0, 0);
        _barra = ArmarBarra();
        _seleccion = ArmarSeleccion();
        _lista.ItemTemplate = new FuncDataTemplate<object>((o, _) => o is Conversacion c ? Archivada(c) : o is Charla d ? EnDisco(d) : null);
        _vacio.Margin = new Thickness(2, 6, 2, 8);
        _titulo.VerticalAlignment = VerticalAlignment.Center;
        _buscar.TextChanged += (_, _) => Pintar();
        _porFecha.Click += (_, _) => Ordenar(OrdenHistorial.Fecha);
        _porTamano.Click += (_, _) => Ordenar(OrdenHistorial.Tamano);
        _marco.Child = Armar();
        Child = _marco;
        Ordenar(OrdenHistorial.Fecha);
    }

    public VistaCajon Vista { get; private set; }

    public double Ocupa => IsVisible ? Ancho : 0;

    public void Conectar(IAcciones acciones, Action alCerrar)
    {
        _acciones = acciones;
        _cerrar.Click += (_, _) => alCerrar();
    }

    public async Task Ver(VistaCajon vista)
    {
        Vista = vista;
        IsVisible = vista != VistaCajon.Ninguna;
        _tildadas.Clear();
        _charlas = null;
        _sello = "";
        _buscar.Text = "";
        Pintar();
        if (!IsVisible) return;
        Entrar();
        await Releer();
    }

    public void Archivadas(IReadOnlyList<Conversacion> archivadas)
    {
        _archivadas = archivadas;
        if (Vista == VistaCajon.Archivo) Pintar();
    }

    public bool Vencido => Vista == VistaCajon.Historial && DateTime.Now - _leido > EntreRelecturas;

    /// <summary>Vuelve a mirar el disco, si es que se esta viendo el historial.</summary>
    public async Task Releer()
    {
        if (Vista != VistaCajon.Historial) return;
        var esta = ++_lecturas;
        var charlas = await Task.Run(Historial.Leer);
        // Si en el medio arranco otra lectura, esta ya es vieja.
        if (esta != _lecturas || Vista != VistaCajon.Historial) return;
        _leido = DateTime.Now;
        _charlas = charlas;
        Pintar();
    }

    public void Vestir(bool bloqueado)
    {
        _bloqueado = bloqueado;
        _sello = "";
        _marco.Background = bloqueado ? Estilo.Pincel("#161A20") : null;
        _marco.Padding = new Thickness(bloqueado ? 10 : 0);
        _marco.BorderThickness = default;
        _marco.BoxShadow = default;
        if (bloqueado) Tarjeta.Enmarcar(_marco);
        Pintar();
    }

    private void Ordenar(OrdenHistorial orden)
    {
        _orden = orden;
        _porFecha.Reposo = orden == OrdenHistorial.Fecha ? Encendido : Apagado;
        _porTamano.Reposo = orden == OrdenHistorial.Tamano ? Encendido : Apagado;
        Pintar();
    }

    private void Pintar()
    {
        var historial = Vista == VistaCajon.Historial;
        _barra.IsVisible = historial;
        if (historial) PintarHistorial();
        else Poner(_archivadas, _archivadas.Count == 1 ? "1 archivada" : $"{_archivadas.Count} archivadas",
            "Nada archivado todavía. La bandeja de cada tarjeta las manda acá.");
        Contar();
    }

    private void PintarHistorial()
    {
        if (_charlas is not { } todas)
        {
            Poner([], "Historial", "Leyendo las charlas…");
            return;
        }
        var filtro = _buscar.Text ?? "";
        _aLaVista = Historial.Ver(todas, filtro, _orden);
        var sueltas = todas.Count(c => c.Conv is null);
        var cuantas = _aLaVista.Count == todas.Count ? $"{todas.Count} en disco" : $"{_aLaVista.Count} de {todas.Count}";
        Poner(_aLaVista, $"{cuantas}  ·  {sueltas} sin guardar",
            todas.Count == 0 ? "No hay ninguna charla de Claude Code en disco." : $"Nada que coincida con \"{filtro.Trim()}\".");
    }

    private void Poner(IReadOnlyList<object> items, string titulo, string siNoHay)
    {
        _titulo.Text = titulo;
        _vacio.Text = siNoHay;
        _vacio.IsVisible = items.Count == 0;
        var sello = string.Join("\n", items.Select(Sello));
        if (sello == _sello) return;
        _sello = sello;
        _lista.ItemsSource = items;
    }

    // Lo que se ve de cada fila: mientras no cambie, no hace falta rehacerlas.
    private static string Sello(object o) => o switch
    {
        Conversacion c => $"{c.Id}|{c.Titulo}|{c.Proyecto}|{c.Rama}|{string.Join(",", c.Etiquetas)}",
        Charla c => $"{c.Ruta}|{c.Titulo}|{c.Fecha:d}|{Borrado.Tamano(c.Bytes)}|{c.Conv?.Id}|{c.Conv?.Archivada}",
        _ => ""
    };

    private IReadOnlyList<Charla> Elegidas() =>
        Vista == VistaCajon.Historial && _charlas is not null ? _aLaVista.Where(c => _tildadas.Contains(c.Ruta!)).ToList() : [];

    private void Contar()
    {
        var elegidas = Elegidas();
        _seleccion.IsVisible = elegidas.Count > 0;
        _cuantas.Text = $"{elegidas.Count} {(elegidas.Count == 1 ? "tildada" : "tildadas")}  ·  {Borrado.Tamano(elegidas.Sum(c => c.Bytes))}";
    }

    private Fila Archivada(Conversacion c)
    {
        var ficha = new Ficha(c, c.Titulo, Contexto.Vacio, null);
        var detalle = new List<Control> { Estilo.Texto(ficha.Subtitulo, 10, Estilo.Tenue) };
        if (c.Etiquetas.Count > 0)
        {
            var chips = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            chips.Children.AddRange(c.Etiquetas.Select(e => Tarjeta.Chip(e)));
            detalle.Add(chips);
        }
        return new Fila(c.Titulo, detalle, _bloqueado, () => _acciones!.Abrir(ficha.Charla),
        [
            new Accion("devolver", Estilo.Verde, "Devolver al panel", () => _acciones!.Archivar(ficha)),
            new Accion("cerrar", Estilo.Rojo, "Quitar del archivo, sin borrar la charla", () => _acciones!.Quitar(ficha)),
            new Accion("tacho", "#EF4444", "Borrar la charla para siempre", () => _acciones!.Borrar([ficha.Charla]))
        ]);
    }

    private Fila EnDisco(Charla c)
    {
        var acciones = new List<Accion>();
        if (c.Conv is not { Archivada: false })
            acciones.Add(new Accion("mas", Estilo.Verde, c.Conv is null ? "Sumar al panel" : "Devolver al panel", () => _acciones!.Sumar(c)));
        acciones.Add(new Accion("tacho", "#EF4444",
            c.Conv is null ? "Borrar la charla para siempre" : "Borrar la charla y su tarjeta para siempre", () => _acciones!.Borrar([c])));
        var fila = new Fila(c.Titulo,
        [
            Estilo.Texto(c.Cwd, 10, Estilo.Tenue),
            Estilo.Texto($"{c.Fecha:dd/MM/yy}  ·  {Borrado.Tamano(c.Bytes)}", 10, "#5A6473")
        ], _bloqueado, () => _acciones!.Abrir(c), acciones);
        fila.Elegible(c.Conv is not null, _tildadas.Contains(c.Ruta!), tildada =>
        {
            if (tildada) _tildadas.Add(c.Ruta!);
            else _tildadas.Remove(c.Ruta!);
            Contar();
        });
        return fila;
    }

    private Control Armar()
    {
        var arriba = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 5),
            Children = { _titulo, _cerrar }
        };
        var lista = new ScrollViewer
        {
            Classes = { "fino" }, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new StackPanel { Children = { _vacio, _lista } }
        };
        Grid.SetColumn(_cerrar, 1);
        Grid.SetRow(_barra, 1);
        Grid.SetRow(_seleccion, 2);
        Grid.SetRow(lista, 3);
        return new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*"), Children = { arriba, _barra, _seleccion, lista } };
    }

    private Grid ArmarBarra()
    {
        _porFecha.Margin = new Thickness(5, 0, 0, 0);
        Grid.SetColumn(_porFecha, 1);
        Grid.SetColumn(_porTamano, 2);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Margin = new Thickness(0, 0, 0, 8),
            Children = { _buscar, _porFecha, _porTamano }
        };
    }

    private Border ArmarSeleccion()
    {
        var ninguna = new Button { Content = "Ninguna", Theme = (ControlTheme)Application.Current!.FindResource("Chato")!, FontSize = 10, Padding = new Thickness(8, 2, 8, 3), Margin = new Thickness(0, 0, 6, 0) };
        ninguna.Click += (_, _) => { _tildadas.Clear(); _sello = ""; Pintar(); };
        BorrarTildadas = Icono("tacho", "Borrar todas las tildadas");
        BorrarTildadas.Reposo = Estilo.Rojo;
        BorrarTildadas.Click += (_, _) => _acciones!.Borrar(Elegidas());
        _cuantas.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(ninguna, 1);
        Grid.SetColumn(BorrarTildadas, 2);
        return new Border
        {
            Background = Estilo.Pincel("#1AEF4444"), CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 4, 5, 4),
            Margin = new Thickness(0, 0, 0, 8), IsVisible = false,
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Children = { _cuantas, ninguna, BorrarTildadas } }
        };
    }

    internal BotonIcono BorrarTildadas { get; private set; } = null!;

    private static BotonIcono Icono(string icono, string ayuda)
    {
        var b = new BotonIcono { Icono = icono, Reposo = Apagado };
        ToolTip.SetTip(b, ayuda);
        return b;
    }

    private void Entrar() => _ = new Animation
    {
        Duration = TimeSpan.FromMilliseconds(220),
        Easing = new CubicEaseOut(),
        Children =
        {
            new KeyFrame { Cue = new Cue(0), Setters = { new Setter(OpacityProperty, 0d), new Setter(TranslateTransform.XProperty, -24d) } },
            new KeyFrame { Cue = new Cue(1), Setters = { new Setter(OpacityProperty, 1d), new Setter(TranslateTransform.XProperty, 0d) } }
        }
    }.RunAsync(this);
}
