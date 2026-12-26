using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Una carpeta del panel y sus charlas. Plegada, solo se ven las que estan abiertas.</summary>
internal sealed class GrupoCarpeta : StackPanel, IArrastrable
{
    public const int DeEntrada = 5;

    private const double AireDeSombra = 12;

    private readonly IAcciones _acciones;
    private readonly bool _bloqueado;
    private readonly TextBlock _nombre = Estilo.Texto("", 12.5, "#C6CEDA", peso: FontWeight.SemiBold);
    private readonly TextBlock _cuantas = Estilo.Texto("", 10.5, Estilo.Tenue);
    private readonly BotonIcono _flecha = new() { Width = 16, Height = 20, IsHitTestVisible = false, Focusable = false };
    private readonly BotonIcono _nuevo;
    private readonly BotonIcono _quitar;
    private readonly Border _cabecera;
    private readonly StackPanel _charlas = new();
    private readonly TextBlock _vacia = Estilo.Texto("Todavía no hay charlas acá. Empezá una con el +.", 11, Estilo.Tenue, true);
    private readonly Button _verTodas = new() { FontSize = 10, Padding = new Thickness(8, 2, 8, 3), HorizontalAlignment = HorizontalAlignment.Center };
    private bool _todas;
    private (IReadOnlyDictionary<string, SesionViva> Vivas, bool Remoto)? _estado;

    public GrupoCarpeta(Grupo grupo, bool bloqueado, IAcciones acciones)
    {
        Grupo = grupo;
        _bloqueado = bloqueado;
        _acciones = acciones;
        _nuevo = Boton("mas", Estilo.Verde, "", () => acciones.Empezar(Grupo.Carpeta));
        _nuevo.Reposo = Estilo.Verde;
        _quitar = Boton("cerrar", Estilo.Rojo, "Quitar la carpeta del panel, sin borrar sus charlas", () => acciones.Sacar(Grupo));
        _cabecera = Cabecera();
        _vacia.Margin = _verTodas.Margin = new Thickness(8, 0, 8, 8);
        _verTodas.Theme = (ControlTheme)Application.Current!.FindResource("Chato")!;
        _verTodas.Click += (_, _) =>
        {
            _todas = !_todas;
            Mostrar(Grupo);
            if (_estado is { } e) Estado(e.Vivas, e.Remoto);
        };
        Children.AddRange([_cabecera, _charlas, _vacia, _verTodas]);
        Mostrar(grupo);
    }

    public Grupo Grupo { get; private set; }

    public string Clave => Grupo.Carpeta.Ruta;

    public void Mostrar(Grupo grupo)
    {
        Grupo = grupo;
        var (carpeta, hilos) = (grupo.Carpeta, grupo.Hilos);
        var abiertas = hilos.Count(h => h.Viva is not null);
        var deEntrada = Math.Max(DeEntrada, abiertas);
        if (!carpeta.Desplegada) _todas = false;

        _nombre.Text = carpeta.Nombre;
        _cuantas.Text = !carpeta.Existe ? "ya no existe" : hilos.Count == 0 ? "" : hilos.Count.ToString();
        _cuantas.Foreground = Estilo.Pincel(carpeta.Existe ? Estilo.Tenue : Estilo.Ambar);
        _flecha.Icono = carpeta.Desplegada ? "abajo" : "derecha";
        _nuevo.IsVisible = carpeta.Existe;
        _quitar.IsVisible = carpeta.Ruta != Carpetas.Home;
        _nombre.Opacity = carpeta.Existe ? 1 : 0.5;
        ToolTip.SetTip(_nuevo, "Empezar un chat nuevo en " + carpeta.Nombre);
        ToolTip.SetTip(_cabecera, carpeta.Ruta);

        _vacia.IsVisible = !_bloqueado && carpeta is { Desplegada: true, Existe: true } && hilos.Count == 0;
        _verTodas.IsVisible = carpeta.Desplegada && hilos.Count > deEntrada;
        _verTodas.Content = _todas ? "Ver menos" : $"Ver las {hilos.Count}";
        Poner(hilos.Take(!carpeta.Desplegada ? abiertas : _todas ? hilos.Count : deEntrada).ToList());
    }

    public void Estado(IReadOnlyDictionary<string, SesionViva> vivas, bool remotoPermitido)
    {
        _estado = (vivas, remotoPermitido);
        foreach (var t in _charlas.Children.OfType<Tarjeta>()) t.Estado(vivas.GetValueOrDefault(t.Ficha.Conv.Sesion), remotoPermitido);
        foreach (var f in _charlas.Children.OfType<Fila>()) f.Estado(vivas.GetValueOrDefault(((Hilo)f.Tag!).Sesion));
    }

    public void Levantar(bool arriba)
    {
        ZIndex = arriba ? 10 : 0;
        _cabecera.Background = Estilo.Pincel(Estilo.DeTarjeta(arriba || _bloqueado, arriba));
    }

    // Se reusa lo que ya estaba: rehacer una tarjeta cortaria su animacion y los clicks.
    private void Poner(IReadOnlyList<Hilo> hilos)
    {
        var tarjetas = _charlas.Children.OfType<Tarjeta>().ToDictionary(t => t.Ficha.Conv.Id);
        var filas = _charlas.Children.OfType<Fila>().ToDictionary(f => ((Hilo)f.Tag!).Sesion);
        var nuevas = hilos.Select(h => h.Ficha is { } ficha
            ? DeGuardada(ficha, tarjetas.GetValueOrDefault(ficha.Conv.Id))
            : DeSuelta(h, filas.GetValueOrDefault(h.Sesion))).ToList();
        Acomodar(_charlas, nuevas);
    }

    /// <summary>Mueve solo lo que cambio: volver a poner una fila corta el click que se estaba haciendo.</summary>
    public static void Acomodar(Panel panel, IReadOnlyList<Control> como)
    {
        var hijos = panel.Children;
        foreach (var sobra in hijos.Except(como).ToList()) hijos.Remove(sobra);
        for (var i = 0; i < como.Count; i++)
        {
            var donde = hijos.IndexOf(como[i]);
            if (donde < 0) hijos.Insert(i, como[i]);
            else if (donde != i) hijos.Move(donde, i);
        }
    }

    private Control DeGuardada(Ficha ficha, Tarjeta? hecha)
    {
        if (hecha is null) return new Tarjeta(ficha, _bloqueado, _acciones);
        hecha.Mostrar(ficha);
        return hecha;
    }

    private Control DeSuelta(Hilo h, Fila? hecha)
    {
        var fila = hecha?.Tag is Hilo antes && (antes.Titulo, Fecha(antes)) == (h.Titulo, Fecha(h)) ? hecha : Suelta(h);
        fila.Tag = h;
        fila.Estado(h.Viva);
        return fila;
    }

    // Las acciones leen el Tag al tocarlas: la fila se reusa y su charla puede haber cambiado.
    private Fila Suelta(Hilo h)
    {
        Fila? fila = null;
        Charla Ahora() => ((Hilo)fila!.Tag!).Charla;
        fila = new Fila(h.Titulo, [Estilo.Texto(Fecha(h), 10, "#5A6473")], _bloqueado, () => _acciones.Abrir(Ahora()),
        [
            new Accion("guardar", Estilo.Verde, "Guardarla: suma etiquetas y el resumen que escriba /save", () => _acciones.Sumar(Ahora())),
            new Accion("tacho", "#EF4444", "Borrar la charla para siempre", () => _acciones.Borrar([Ahora() with { Nombre = h.Titulo }]))
        ]) { Margin = _bloqueado ? new Thickness(AireDeSombra, 0, AireDeSombra, 7) : new Thickness(0, 0, 0, 7) };
        return fila;
    }

    private static string Fecha(Hilo h) => h.Charla.Fecha.ToString("dd/MM/yy");

    private Border Cabecera()
    {
        var asa = new Asa();
        asa.PointerPressed += (_, e) =>
        {
            e.Handled = true;
            if (e.GetCurrentPoint(asa).Properties.IsLeftButtonPressed) _acciones.Arrastrar(this, e);
        };
        _nombre.VerticalAlignment = _cuantas.VerticalAlignment = VerticalAlignment.Center;
        _nombre.Margin = new Thickness(4, 0, 8, 0);
        var titulo = new DockPanel { Children = { _nombre, _cuantas } };
        var botones = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { Boton("lapiz", "#C7CEDA", "Cambiarle el nombre", () => _acciones.Renombrar(Grupo.Carpeta)), _quitar, _nuevo }
        };
        Grid.SetColumn(_flecha, 1);
        Grid.SetColumn(titulo, 2);
        Grid.SetColumn(botones, 3);
        var cabecera = new Border
        {
            CornerRadius = new CornerRadius(9), Padding = new Thickness(9, 4, 6, 4), Cursor = new Cursor(StandardCursorType.Hand),
            Margin = _bloqueado ? new Thickness(AireDeSombra, 0, AireDeSombra, 7) : new Thickness(0, 0, 0, 5),
            Background = _bloqueado ? Estilo.Pincel(Estilo.DeTarjeta(true, false)) : Brushes.Transparent,
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto"), Children = { asa, _flecha, titulo, botones } }
        };
        if (_bloqueado) Tarjeta.Enmarcar(cabecera);
        cabecera.PointerEntered += (_, _) => cabecera.Background = Estilo.Pincel(Estilo.DeTarjeta(_bloqueado, true));
        cabecera.PointerExited += (_, _) => cabecera.Background = _bloqueado ? Estilo.Pincel(Estilo.DeTarjeta(true, false)) : Brushes.Transparent;
        cabecera.Tapped += (_, e) => { if (!Tarjeta.EsBoton(e.Source, cabecera)) _acciones.Desplegar(Grupo.Carpeta); };
        return cabecera;
    }

    private static BotonIcono Boton(string icono, string encima, string ayuda, Action alTocar)
    {
        var b = new BotonIcono { Icono = icono, Reposo = "#5A6473", Encima = encima, Width = 20, Height = 20 };
        ToolTip.SetTip(b, ayuda);
        b.Click += (_, _) => alTocar();
        return b;
    }
}
