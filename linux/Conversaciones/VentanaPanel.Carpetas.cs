using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Input;
using Conversaciones.Nucleo;

namespace Conversaciones;

public partial class VentanaPanel
{
    private static readonly TimeSpan DobleClick = TimeSpan.FromSeconds(1);

    private (string Ruta, DateTime Cuando) _empezada = ("", DateTime.MinValue);

    void IAcciones.Empezar(Carpeta carpeta) => Hacer("No pude empezar el chat", () =>
    {
        if (_empezada.Ruta == carpeta.Ruta && DateTime.Now - _empezada.Cuando < DobleClick) return Task.CompletedTask;
        _empezada = (carpeta.Ruta, DateTime.Now);
        if (Terminal.AbrirNueva(carpeta.Ruta) is { } motivo) Avisar(motivo);
        return Task.CompletedTask;
    });

    void IAcciones.Desplegar(Carpeta carpeta) => Hacer("No pude guardar las carpetas", () =>
        Escribir(() => Carpetas.Alternar(carpeta.Ruta)));

    void IAcciones.Renombrar(Carpeta carpeta) => Hacer("No pude cambiarle el nombre", async () =>
    {
        if (await DialogoNombre.Pedir(this, carpeta) is { } nombre) await Escribir(() => Carpetas.Renombrar(carpeta.Ruta, nombre));
    });

    void IAcciones.Sacar(Grupo grupo) => Hacer("No pude quitar la carpeta", async () =>
    {
        var acepto = await Confirmacion.Pedir(this, new Pregunta("Quitar la carpeta del panel", "Quitar")
        {
            Nombre = grupo.Carpeta.Nombre, Filas = [(grupo.Carpeta.Ruta, null)],
            Aviso = "No se borra nada. Sus charlas dejan de verse acá, pero siguen en el historial."
        });
        if (acepto) await Escribir(() => Carpetas.Quitar(grupo.Carpeta.Ruta));
    });

    void IAcciones.Arrastrar(GrupoCarpeta grupo, PointerPressedEventArgs e)
    {
        if (!Bloqueado) _arrastre.Empezar(grupo, e);
    }

    private void Ordenar(IReadOnlyList<string> rutas) => Hacer("No pude guardar el orden", () =>
    {
        _grupos = rutas.Select(r => _grupos.First(g => g.Carpeta.Ruta == r)).ToList();
        return Escribir(() => Carpetas.Ordenar(rutas));
    });
}
