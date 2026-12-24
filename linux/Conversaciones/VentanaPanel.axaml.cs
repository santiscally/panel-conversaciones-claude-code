using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Conversaciones.Nucleo;

namespace Conversaciones;

public partial class VentanaPanel : Window
{
    private static readonly TimeSpan EntreRelecturas = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DuraUnAviso = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan EntreAperturas = TimeSpan.FromSeconds(5);

    private readonly StackPanel _lista;
    private readonly TextBlock _pie;
    private readonly PanelCuota _cuota;
    private readonly DispatcherTimer _latido = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly Dictionary<string, DateTime> _abiertasRecien = new();

    private IReadOnlyList<Ficha> _fichas = [];
    private string _novedad = "";
    private bool _latiendo;
    private DateTime _leido = DateTime.MinValue;
    private DateTime _avisoHasta = DateTime.MinValue;

    public VentanaPanel()
    {
        AvaloniaXamlLoader.Load(this);
        _lista = this.FindControl<StackPanel>("lista")!;
        _pie = this.FindControl<TextBlock>("pie")!;
        _cuota = this.FindControl<PanelCuota>("cuota")!;
        ConectarVentana();

        // La primera lectura es directa para que la ventana nazca con su alto definitivo.
        try { Mostrar(Lectura.Hacer("", true)); }
        catch (Exception ex) { MostrarError(ex); }

        _latido.Tick += async (_, _) => await Latir();
        _latido.Start();
        Closed += (_, _) => _latido.Stop();
    }

    internal async Task Latir()
    {
        if (_latiendo) return;
        _latiendo = true;
        try
        {
            var (antes, forzar) = (_novedad, DateTime.Now - _leido > EntreRelecturas);
            Mostrar(await Task.Run(() => Lectura.Hacer(antes, forzar)));
        }
        catch (Exception ex) { MostrarError(ex); }
        finally { _latiendo = false; }
    }

    private void Mostrar(Lectura l)
    {
        if (l.Fichas is not null)
        {
            Pintar(l.Fichas);
            _cuota.Mostrar(l.Cuota, l.CuotaDe, DateTimeOffset.Now);
            _leido = DateTime.Now;
        }
        foreach (var t in _lista.Children.OfType<Tarjeta>()) t.Estado(l.Vivas.GetValueOrDefault(t.Ficha.Conv.Sesion));
        _novedad = l.Sello;
        if (l.Problema is not null) Avisar(l.Problema);
        else Resumir();
    }

    private void MostrarError(Exception ex)
    {
        _novedad = "";
        var texto = "No pude leer las conversaciones: " + ex.Message;
        if (_fichas.Count > 0)
        {
            Avisar(texto);
            return;
        }
        _lista.Children.Clear();
        _lista.Children.Add(Estilo.Texto(texto, 11, Estilo.Rojo, true));
    }

    private void Pintar(IReadOnlyList<Ficha> fichas)
    {
        var tarjetas = _lista.Children.OfType<Tarjeta>().ToDictionary(t => t.Ficha.Conv.Id);
        _fichas = fichas;
        var nuevas = fichas.Select(f =>
        {
            if (!tarjetas.TryGetValue(f.Conv.Id, out var t)) return new Tarjeta(f, Bloqueado, Abrir);
            t.Mostrar(f);
            return t;
        }).ToList<Control>();
        if (nuevas.Count == 0)
            nuevas.Add(Estilo.Texto(
                "Todavía no hay conversaciones guardadas. Escribí /save en Claude Code o empezá una con el +.",
                11, Estilo.Tenue, true));
        if (nuevas.SequenceEqual(_lista.Children)) return;
        _lista.Children.Clear();
        _lista.Children.AddRange(nuevas);
    }

    private void Resumir()
    {
        if (DateTime.Now < _avisoHasta) return;
        var n = _lista.Children.OfType<Tarjeta>().Count();
        _pie.Foreground = Estilo.Pincel(Estilo.Tenue);
        _pie.Text = $"{n} {(n == 1 ? "conversación" : "conversaciones")}  ·  {_leido:HH:mm}";
        _pie.IsVisible = !Bloqueado && !Colapsado;
    }

    private void Avisar(string texto)
    {
        _avisoHasta = DateTime.Now + DuraUnAviso;
        _pie.Foreground = Estilo.Pincel(Estilo.Ambar);
        _pie.Text = texto;
        _pie.IsVisible = true;
    }

    private async void Abrir(Ficha ficha)
    {
        var c = ficha.Conv;
        if (Sesiones.Vivas().GetValueOrDefault(c.Sesion) is { } viva)
        {
            if (!await Task.Run(() => Terminal.TraerAlFrente(viva.Pid)))
                Avisar("Ya está abierta, pero no pude traer su terminal al frente.");
            return;
        }
        // Claude tarda en anunciarse: sin esto, un doble click abre la charla dos veces.
        if (DateTime.Now - _abiertasRecien.GetValueOrDefault(c.Sesion) < EntreAperturas) return;
        _abiertasRecien[c.Sesion] = DateTime.Now;
        if (!Terminal.Abrir(c.Cwd, c.Sesion))
            Avisar("No pude abrir una terminal. Tiene que haber instalada alguna de: " +
                   string.Join(", ", Terminal.Soportadas().Take(4)) + "…");
    }
}
