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
    private readonly StackPanel _filas = new() { Spacing = 2, Width = 290 };

    public MenuNuevo(Window ventana, Action<string> avisar)
    {
        _ventana = ventana;
        _avisar = avisar;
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
        catch (InvalidDataException ex)
        {
            _filas.Children.Add(Fila(Carpetas.Home));
            _avisar(ex.Message);
        }
        _filas.Children.Add(new Separator { Margin = new Thickness(0, 4) });
        _filas.Children.Add(Boton("Agregar carpeta…", async () => await Agregar()));
    }

    private Control Fila(string carpeta)
    {
        var abrir = Boton(carpeta, () =>
        {
            Hide();
            if (Terminal.AbrirNueva(carpeta) is { } motivo) _avisar(motivo);
        });
        ToolTip.SetTip(abrir, "Empezar un chat nuevo en " + carpeta);
        if (carpeta == Carpetas.Home) return abrir;

        var quitar = Boton("✕", () => Intentar(() => Carpetas.Quitar(carpeta)));
        quitar.HorizontalAlignment = HorizontalAlignment.Right;
        ToolTip.SetTip(quitar, "Quitar de la lista");
        Grid.SetColumn(quitar, 1);
        return new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { abrir, quitar } };
    }

    private static Button Boton(string texto, Action alTocar)
    {
        var etiqueta = Estilo.Texto(texto, 12, Estilo.Claro);
        etiqueta.TextTrimming = TextTrimming.PrefixCharacterEllipsis;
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
                new FolderPickerOpenOptions { Title = "Agregar carpeta para chats nuevos" });
            if (elegidas.FirstOrDefault()?.TryGetLocalPath() is { } ruta) Intentar(() => Carpetas.Agregar(ruta));
        }
        catch (Exception ex) { _avisar("No pude abrir el selector de carpetas: " + ex.Message); }
        finally { _ventana.Topmost = arriba; }
    }

    private void Intentar(Action accion)
    {
        try { accion(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _avisar(ex.Message);
        }
        Armar();
    }
}
