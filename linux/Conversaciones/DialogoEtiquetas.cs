using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Conversaciones.Nucleo;
using Microsoft.Data.Sqlite;

namespace Conversaciones;

/// <summary>Poner, crear, editar y borrar etiquetas. Cada cambio se guarda en el momento.</summary>
internal sealed class DialogoEtiquetas : Dialogo
{
    private readonly string _conversacion;
    private readonly HashSet<long> _puestas;
    private readonly StackPanel _lista = new();
    private readonly WrapPanel _paleta = new() { Margin = new Thickness(0, 9, 0, 0) };
    private readonly TextBlock _tituloForm = Estilo.Texto("Nueva etiqueta", 11, "#9AA4B5", peso: FontWeight.SemiBold);
    private readonly TextBlock _error = Estilo.Texto("", 11, Estilo.Rojo, true);
    private readonly TextBox _nombre = new() { Classes = { "caja" }, MaxLength = Datos.LargoDeEtiqueta };
    private readonly Button _guardar;
    private readonly Button _cancelar;
    private long? _editando;
    private string _color = "verde";

    public DialogoEtiquetas(Ficha ficha) : base("Etiquetas", 344)
    {
        _conversacion = ficha.Conv.Id;
        _puestas = ficha.Conv.Etiquetas.Select(e => e.Id).ToHashSet();
        _guardar = Principal(Boton("Crear", Guardar));
        _cancelar = Boton("Cancelar", () => Intentar(Limpiar));
        _nombre.KeyDown += (_, e) => { if (e.Key == Key.Enter) Guardar(); };
        _nombre.TextChanged += (_, _) => _error.IsVisible = false;
        Opened += (_, _) => _nombre.Focus();

        var nombre = Estilo.Texto(ficha.Titulo, 11, "#8A94A6");
        nombre.Margin = new Thickness(0, 3, 0, 12);
        _tituloForm.Margin = new Thickness(0, 14, 0, 6);
        _error.Margin = new Thickness(0, 8, 0, 0);
        Armar(
            Encabezado("etiqueta", "#A78BFA", "Etiquetas"), nombre,
            new Border
            {
                CornerRadius = new CornerRadius(8), Background = Estilo.Pincel("#12FFFFFF"),
                Padding = new Thickness(4), Child = _lista
            },
            _tituloForm, _nombre, _paleta, _error, Botones());
        Limpiar();
        Listar();
    }

    private Control Botones()
    {
        var listo = Boton("Listo", Close);
        Grid.SetColumn(listo, 1);
        return new Grid
        {
            Margin = new Thickness(0, 14, 0, 0),
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children =
            {
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { _guardar, _cancelar } },
                listo
            }
        };
    }

    private void Listar()
    {
        _lista.Children.Clear();
        _lista.Children.AddRange(Datos.Etiquetas().Select(Fila));
        if (_lista.Children.Count > 0) return;
        var vacio = Estilo.Texto("Todavía no hay etiquetas. Creá la primera acá abajo.", 11, Estilo.Tenue, true);
        vacio.Margin = new Thickness(7, 6);
        _lista.Children.Add(vacio);
    }

    private Control Fila(EtiquetaConUsos e)
    {
        var puesta = _puestas.Contains(e.Etiqueta.Id);
        var chip = Tarjeta.Chip(e.Etiqueta, 11);
        chip.Margin = new Thickness(8, 5);
        chip.HorizontalAlignment = HorizontalAlignment.Left;
        var editar = Icono("lapiz", "#C7CEDA", "Editar nombre y color", () => Editar(e.Etiqueta));
        var borrar = Icono("tacho", Estilo.Rojo, "Borrar la etiqueta", () => Borrar(e));
        Grid.SetColumn(chip, 1);
        Grid.SetColumn(editar, 2);
        Grid.SetColumn(borrar, 3);
        var fila = new Grid
        {
            Background = Brushes.Transparent,
            Cursor = new Cursor(StandardCursorType.Hand),
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
            Children = { Casilla(puesta), chip, editar, borrar }
        };
        ToolTip.SetTip(fila, puesta ? "Sacársela a esta conversación" : "Ponérsela a esta conversación");
        fila.PointerEntered += (_, _) => fila.Background = Estilo.Pincel("#14FFFFFF");
        fila.PointerExited += (_, _) => fila.Background = Brushes.Transparent;
        fila.PointerPressed += (_, p) => p.Handled = true;
        fila.Tapped += (_, p) => { if (!Tarjeta.EsBoton(p.Source, fila)) Alternar(e.Etiqueta.Id); };
        return fila;
    }

    private static Control Casilla(bool puesta) => new Border
    {
        Width = 15, Height = 15, Margin = new Thickness(6, 0, 0, 0),
        CornerRadius = new CornerRadius(4),
        BorderThickness = new Thickness(1),
        BorderBrush = Estilo.Pincel(puesta ? "#C7CEDA" : "#5A6473"),
        Background = puesta ? Estilo.Pincel("#C7CEDA") : null,
        VerticalAlignment = VerticalAlignment.Center,
        Child = puesta ? new BotonIcono { Icono = "tilde", Reposo = "#10141A", Width = 13, Height = 13, IsHitTestVisible = false } : null
    };

    private static BotonIcono Icono(string icono, string encima, string ayuda, Action alTocar)
    {
        var b = new BotonIcono { Icono = icono, Reposo = "#5A6473", Encima = encima, Width = 24, Height = 24 };
        ToolTip.SetTip(b, ayuda);
        b.Click += (_, _) => alTocar();
        return b;
    }

    private void Colorear()
    {
        _paleta.Children.Clear();
        foreach (var (clave, hex) in Estilo.Paleta)
        {
            var muestra = new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Margin = new Thickness(0, 0, 7, 0),
                Background = Estilo.Pincel(hex), BorderThickness = new Thickness(2),
                BorderBrush = Estilo.Pincel(clave == _color ? Estilo.Claro : "#161A20"),
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            ToolTip.SetTip(muestra, clave);
            muestra.PointerPressed += (_, e) =>
            {
                e.Handled = true;
                _color = clave;
                Colorear();
            };
            _paleta.Children.Add(muestra);
        }
    }

    private void Alternar(long id) => Intentar(() =>
    {
        var nuevas = _puestas.Contains(id) ? _puestas.Where(e => e != id).ToList() : _puestas.Append(id).ToList();
        Datos.PonerEtiquetas(_conversacion, nuevas);
        _puestas.Clear();
        _puestas.UnionWith(nuevas);
    });

    private void Guardar() => Intentar(() =>
    {
        var nombre = _nombre.Text ?? "";
        if (_editando is { } id) Datos.CambiarEtiqueta(id, nombre, _color);
        else
        {
            var nueva = Datos.CrearEtiqueta(nombre, _color);
            Datos.PonerEtiquetas(_conversacion, _puestas.Append(nueva));
            _puestas.Add(nueva);
        }
        Limpiar();
    });

    private async void Borrar(EtiquetaConUsos e)
    {
        var acepto = await Confirmacion.Pedir(this, new Pregunta("Borrar etiqueta", "Borrar")
        {
            Nombre = e.Etiqueta.Nombre, Icono = "tacho", Peligro = true,
            Aviso = e.Usos switch
            {
                0 => "Ninguna conversación la tiene puesta.",
                1 => "Se saca de la conversación que la tiene.",
                _ => $"Se saca de las {e.Usos} conversaciones que la tienen."
            }
        });
        if (!acepto) return;
        Intentar(() =>
        {
            Datos.BorrarEtiqueta(e.Etiqueta.Id);
            _puestas.Remove(e.Etiqueta.Id);
            if (_editando == e.Etiqueta.Id) Limpiar();
        });
    }

    private void Editar(Etiqueta e)
    {
        _editando = e.Id;
        _color = e.Color;
        _nombre.Text = e.Nombre;
        _tituloForm.Text = "Editar etiqueta";
        _guardar.Content = "Guardar";
        _cancelar.IsVisible = true;
        Colorear();
        _nombre.Focus();
        _nombre.SelectAll();
    }

    private void Limpiar()
    {
        _editando = null;
        var usados = Datos.Etiquetas().Select(e => e.Etiqueta.Color).ToHashSet();
        _color = Estilo.Paleta.Keys.FirstOrDefault(c => !usados.Contains(c)) ?? "verde";
        _nombre.Text = "";
        _tituloForm.Text = "Nueva etiqueta";
        _guardar.Content = "Crear";
        _cancelar.IsVisible = false;
        _error.IsVisible = false;
        Colorear();
    }

    private void Intentar(Action accion)
    {
        try
        {
            accion();
            Listar();
        }
        catch (Exception ex) when (ex is DatoInvalido or SqliteException or IOException or UnauthorizedAccessException)
        {
            _error.Text = ex.Message;
            _error.IsVisible = true;
        }
    }
}
