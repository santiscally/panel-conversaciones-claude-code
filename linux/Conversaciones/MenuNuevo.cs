using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>El menu del "+": elegir una carpeta abre un chat nuevo ahi.</summary>
public sealed class MenuNuevo : Flyout
{
    private readonly Window _ventana;
    private readonly Action<string> _avisar;
    private readonly Action _alAgregar;
    private readonly StackPanel _filas = new() { Spacing = 2, Width = 290 };

    public MenuNuevo(Window ventana, Action<string> avisar, Action alAgregar)
    {
        _ventana = ventana;
        _avisar = avisar;
        _alAgregar = alAgregar;
        Placement = PlacementMode.BottomEdgeAlignedRight;
        Content = _filas;
        Opening += (_, _) => Armar();
    }

    private void Armar()
    {
        _filas.Children.Clear();
        try
        {
            foreach (var carpeta in Carpetas.Listar()) _filas.Children.Add(Fila(carpeta));
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            _filas.Children.AddRange(Carpetas.SoloHome.Select(Fila));
            _avisar(ex.Message);
        }
        _filas.Children.Add(new Separator { Margin = new Thickness(0, 4) });
        _filas.Children.Add(Boton("Agregar carpeta…", async () => await Agregar()));
    }

    private Control Fila(Carpeta carpeta)
    {
        var abrir = Boton(carpeta.Nombre, () =>
        {
            Hide();
            if (Terminal.AbrirNueva(carpeta.Ruta) is { } motivo) _avisar(motivo);
        });
        ToolTip.SetTip(abrir, "Empezar un chat nuevo en " + carpeta.Ruta);
        return abrir;
    }

    private static Button Boton(string texto, Action alTocar)
    {
        var etiqueta = Estilo.Texto(texto, 12, Estilo.Claro);
        etiqueta.TextTrimming = TextTrimming.CharacterEllipsis;
        var b = new Button
        {
            Content = etiqueta,
            Background = Brushes.Transparent,
            Padding = new Thickness(8, 5),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left
        };
        b.Click += (_, _) => alTocar();
        return b;
    }

    private async Task Agregar()
    {
        Hide();
        // El panel va siempre encima y taparia el selector.
        var arriba = _ventana.Topmost;
        _ventana.Topmost = false;
        try
        {
            var elegidas = await _ventana.StorageProvider.OpenFolderPickerAsync(
                new FolderPickerOpenOptions { Title = "Agregar una carpeta al panel" });
            if (elegidas.FirstOrDefault()?.TryGetLocalPath() is { } ruta) Sumar(ruta);
        }
        catch (Exception ex) { _avisar("No pude abrir el selector de carpetas: " + ex.Message); }
        finally { _ventana.Topmost = arriba; }
    }

    internal void Sumar(string ruta)
    {
        try
        {
            Carpetas.Agregar(ruta);
            _alAgregar();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _avisar(ex.Message);
        }
    }
}
