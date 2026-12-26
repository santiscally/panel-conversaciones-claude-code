using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Cambiarle el nombre a una carpeta del panel. En disco no cambia nada.</summary>
internal sealed class DialogoNombre : Dialogo
{
    private readonly TextBox _nombre = new() { Classes = { "caja" }, MaxLength = Carpetas.LargoDeNombre, Margin = new Thickness(0, 12, 0, 0) };
    private string? _elegido;

    private DialogoNombre(Carpeta carpeta) : base("Nombre de la carpeta", 344)
    {
        _nombre.Text = carpeta.Nombre;
        _nombre.KeyDown += (_, e) => { if (e.Key == Key.Enter) Aceptar(); };
        Opened += (_, _) =>
        {
            _nombre.Focus();
            _nombre.SelectAll();
        };
        var ruta = Estilo.Texto(carpeta.Ruta, 11, "#8A94A6");
        ruta.Margin = new Thickness(0, 3, 0, 0);
        var aviso = Estilo.Texto("Cambia solo en el panel. Vacío, vuelve al nombre de la carpeta.", 11, Estilo.Tenue, true);
        aviso.Margin = new Thickness(0, 8, 0, 14);
        Armar(Encabezado("lapiz", "#C7CEDA", "Nombre de la carpeta"), ruta, _nombre, aviso, new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 9,
            Children = { Boton("Cancelar", Close), Principal(Boton("Guardar", Aceptar)) }
        });
    }

    public static async Task<string?> Pedir(Window duena, Carpeta carpeta)
    {
        var d = new DialogoNombre(carpeta);
        await d.Abrir(duena);
        return d._elegido;
    }

    private void Aceptar()
    {
        _elegido = _nombre.Text ?? "";
        Close();
    }
}
