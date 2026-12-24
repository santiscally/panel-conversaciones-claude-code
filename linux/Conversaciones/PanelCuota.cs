using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>El renglon con la cuota diaria y la semanal, una al lado de la otra.</summary>
public sealed class PanelCuota : Panel
{
    private readonly Mitad _diaria = new("diario", "HH:mm");
    private readonly Mitad _semanal = new("semanal", "dd/MM");
    private readonly TextBlock _vacio = Estilo.Texto("sin datos de cuota", 11, "#8A94A6", peso: FontWeight.SemiBold);
    private readonly Grid _mitades = new() { ColumnDefinitions = new ColumnDefinitions("*,14,*") };

    public PanelCuota()
    {
        Background = Brushes.Transparent;
        Grid.SetColumn(_semanal, 2);
        _mitades.Children.AddRange([_diaria, _semanal]);
        Children.AddRange([_mitades, _vacio]);
        Mostrar(null, DateTime.Now, DateTimeOffset.Now);
    }

    public void Mostrar(Cuota? cuota, DateTime informada, DateTimeOffset ahora)
    {
        _mitades.IsVisible = cuota is not null;
        _vacio.IsVisible = cuota is null;
        _diaria.Mostrar(cuota?.Diaria, ahora);
        _semanal.Mostrar(cuota?.Semanal, ahora);
        ToolTip.SetTip(this, cuota is null
            ? "La cuota la informa Claude Code.\nAparece cuando una charla recibe su próxima respuesta."
            : Detalle(cuota, informada, ahora));
    }

    private static string Detalle(Cuota cuota, DateTime informada, DateTimeOffset ahora)
    {
        var lineas = new List<string> { "Cuota de la cuenta, según Claude Code" };
        if (cuota.Diaria is { } d) lineas.Add($"Diaria (5 horas): se renueva el {Fecha(d)}");
        if (cuota.Semanal is { } s) lineas.Add($"Semanal (7 días): se renueva el {Fecha(s)}");
        var minutos = (int)Math.Max(0, (ahora.LocalDateTime - informada).TotalMinutes);
        lineas.Add(minutos == 0 ? "Dato de recién" : $"Dato de hace {minutos} min");
        return string.Join("\n", lineas);
    }

    private static string Fecha(VentanaCuota v) =>
        v.RenuevaEl.ToString("dd/MM 'a las' HH:mm", CultureInfo.InvariantCulture);

    private sealed class Mitad : Grid
    {
        private readonly string _nombre;
        private readonly string _formato;
        private readonly TextBlock _titulo = Estilo.Texto("", 11, Estilo.Claro, peso: FontWeight.SemiBold);
        private readonly Barra _barra = new() { Margin = new Thickness(6, 1, 6, 0) };
        private readonly TextBlock _renueva = Estilo.Texto("", 9.5, Estilo.Tenue);

        public Mitad(string nombre, string formato)
        {
            _nombre = nombre;
            _formato = formato;
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto");
            foreach (var c in new Control[] { _titulo, _barra, _renueva }) c.VerticalAlignment = VerticalAlignment.Center;
            SetColumn(_barra, 1);
            SetColumn(_renueva, 2);
            Children.AddRange([_titulo, _barra, _renueva]);
        }

        public void Mostrar(VentanaCuota? v, DateTimeOffset ahora)
        {
            var vigente = v is not null && v.Vigente(ahora);
            _titulo.Text = vigente
                ? $"{_nombre} {v!.Porcentaje.ToString("0.#", CultureInfo.InvariantCulture)}%"
                : v is null ? "" : _nombre + " –";
            _barra.IsVisible = v is not null;
            _barra.Fijar(vigente ? v!.Porcentaje : null);
            _renueva.Text = vigente ? "↻ " + v!.RenuevaEl.ToString(_formato, CultureInfo.InvariantCulture) : "";
        }
    }
}
