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

    private readonly StackPanel _lista;
    private readonly TextBlock _pie;
    private readonly PanelCuota _cuota;
    private readonly DispatcherTimer _latido = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly Arrastre _arrastre;

    private IReadOnlyList<Grupo> _grupos = [];
    private string _novedad = "";
    private bool _latiendo;
    private int _cambios;
    private DateTime _leido = DateTime.MinValue;
    private string? _problema;
    private Lectura? _ultima;
    private DateTime _avisoHasta = DateTime.MinValue;

    public VentanaPanel()
    {
        AvaloniaXamlLoader.Load(this);
        _lista = this.FindControl<StackPanel>("lista")!;
        _pie = this.FindControl<TextBlock>("pie")!;
        _cuota = this.FindControl<PanelCuota>("cuota")!;
        _arrastre = new Arrastre(_lista, Ordenar);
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
            var (antes, forzar, cambios) = (_novedad, DateTime.Now - _leido > EntreRelecturas, _cambios);
            var lectura = await Task.Run(() => Lectura.Hacer(antes, forzar));
            // Si mientras leia se toco algo en el panel, lo leido ya es viejo.
            if (cambios != _cambios || _arrastre.Activo) _novedad = "";
            else
            {
                Mostrar(lectura);
                if (lectura.Grupos is not null && _cajon.Vencido) await ReleerCajon();
            }
        }
        catch (Exception ex) { MostrarError(ex); }
        finally { _latiendo = false; }
    }

    private void Mostrar(Lectura l)
    {
        if (l.Grupos is not null)
        {
            Pintar(l.Grupos);
            _cuota.Mostrar(l.Cuota, l.CuotaDe, DateTimeOffset.Now);
            _cajon.Archivadas(l.Archivadas);
            _leido = DateTime.Now;
        }
        _ultima = l;
        MostrarEstado();
        this.FindControl<PanelCuentas>("cuentas")!.Mostrar(l.Claude, l.GitHub);
        _novedad = l.Sello;
        if (l.Grupos is not null || l.Problema is not null) _problema = l.Problema;
        Resumir();
    }

    private void MostrarEstado()
    {
        if (_ultima is not { } l) return;
        foreach (var g in _lista.Children.OfType<GrupoCarpeta>()) g.Estado(l.Vivas, l.RemotoPermitido);
    }

    private void MostrarError(Exception ex)
    {
        _novedad = "";
        var texto = "No pude leer las conversaciones: " + ex.Message;
        if (_grupos.Count > 0)
        {
            Avisar(texto);
            return;
        }
        _lista.Children.Clear();
        _lista.Children.Add(Estilo.Texto(texto, 11, Estilo.Rojo, true));
    }

    private void Pintar(IReadOnlyList<Grupo> grupos)
    {
        var hechos = _lista.Children.OfType<GrupoCarpeta>().ToDictionary(g => g.Clave);
        _grupos = grupos;
        var nuevos = grupos.Select(g =>
        {
            if (!hechos.TryGetValue(g.Carpeta.Ruta, out var hecho)) return new GrupoCarpeta(g, Bloqueado, this);
            hecho.Mostrar(g);
            return hecho;
        }).ToList<Control>();
        GrupoCarpeta.Acomodar(_lista, nuevos);
    }

    private void Resumir()
    {
        if (DateTime.Now < _avisoHasta) return;
        var n = _grupos.Sum(g => g.Hilos.Count);
        _pie.Foreground = Estilo.Pincel(_problema is null ? Estilo.Tenue : Estilo.Ambar);
        _pie.Text = _problema ?? $"{n} {(n == 1 ? "conversación" : "conversaciones")}  ·  {_leido:HH:mm}";
        _pie.IsVisible = _problema is not null || (!Bloqueado && !Colapsado);
    }

    private void Avisar(string texto)
    {
        _avisoHasta = DateTime.Now + DuraUnAviso;
        _pie.Foreground = Estilo.Pincel(Estilo.Ambar);
        _pie.Text = texto;
        _pie.IsVisible = true;
    }
}
