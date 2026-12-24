using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;

namespace Conversaciones;

public partial class VentanaPanel
{
    private Cajon _cajon = null!;
    private int _corrido;
    private int _xCorrida;

    // Lo que se corrio la ventana para que el cajon entre, salvo que despues la hayan movido a mano.
    private int Corrido => Position.X == _xCorrida ? _corrido : 0;

    private void ConectarCajon(ScrollViewer deslizador)
    {
        _cajon = this.FindControl<Cajon>("cajon")!;
        _cajon.Conectar(this, () => Alternar(_cajon.Vista));
        _cajon[!MaxHeightProperty] = deslizador[!MaxHeightProperty];
        Boton("btnArchivo").Click += (_, _) => Alternar(VistaCajon.Archivo);
        Boton("btnHistorial").Click += (_, _) => Alternar(VistaCajon.Historial);
    }

    private void Alternar(VistaCajon vista) => Hacer("No pude leer las charlas", () =>
    {
        if (Colapsado) Cambiar(_preferencias with { Colapsado = false });
        return PonerCajon(vista == _cajon.Vista ? VistaCajon.Ninguna : vista);
    });

    private Task PonerCajon(VistaCajon vista)
    {
        var abrir = vista != VistaCajon.Ninguna;
        if (abrir != _cajon.IsVisible) Ensanchar(abrir);
        var lectura = _cajon.Ver(vista);
        VestirBotonesDelCajon();
        return lectura;
    }

    private void Ensanchar(bool abrir)
    {
        // La pantalla se mira antes: ya ensanchada, la ventana puede caer mas en la de al lado.
        var pantalla = Screens.ScreenFromWindow(this);
        Width += abrir ? Cajon.Ancho : -Cajon.Ancho;
        if (!abrir)
        {
            Position = Position.WithX(Position.X + Corrido);
            _corrido = 0;
            return;
        }
        if (pantalla?.WorkingArea is not { } area) return;
        var sobra = Position.X + (int)Math.Ceiling(Width * RenderScaling) - area.Right;
        _corrido = Math.Clamp(sobra, 0, Math.Max(0, Position.X - area.X));
        _xCorrida = Position.X - _corrido;
        Position = Position.WithX(_xCorrida);
    }

    private void SoltarBorde(int corrido)
    {
        (_corrido, _xCorrida) = (corrido, Position.X);
        Recordar();
    }

    private void VestirBotonesDelCajon()
    {
        var archivo = Boton("btnArchivo");
        archivo.Reposo = _cajon.Vista == VistaCajon.Archivo ? "#E0A45A" : "#8A94A6";
        ToolTip.SetTip(archivo, _cajon.Vista == VistaCajon.Archivo ? "Cerrar el archivo" : "Ver las archivadas");
        var historial = Boton("btnHistorial");
        historial.Reposo = _cajon.Vista == VistaCajon.Historial ? "#7DD3FC" : "#8A94A6";
        ToolTip.SetTip(historial, _cajon.Vista == VistaCajon.Historial ? "Cerrar el historial" : "Todas las charlas que hay en disco");
    }
}
