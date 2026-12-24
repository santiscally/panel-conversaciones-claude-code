using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Input;
using Conversaciones.Nucleo;

namespace Conversaciones;

public partial class VentanaPanel : IAcciones
{
    private static readonly TimeSpan EntreAperturas = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan TardaEnAnunciarse = TimeSpan.FromSeconds(30);

    private readonly Dictionary<string, DateTime> _abiertasRecien = new();

    void IAcciones.Abrir(Ficha ficha) => Hacer("No pude abrir la charla", async () =>
    {
        if (Sesiones.Vivas().GetValueOrDefault(ficha.Conv.Sesion) is not { } viva) AbrirTerminal(ficha, false);
        else if (!await Task.Run(() => Terminal.TraerAlFrente(viva.Pid)))
            Avisar("Ya está abierta, pero no pude traer su terminal al frente.");
    });

    void IAcciones.AbrirRemoto(Ficha ficha) => Hacer("No pude abrir la charla", async () =>
    {
        var viva = Sesiones.Vivas().GetValueOrDefault(ficha.Conv.Sesion);
        if (viva is null && Terminal.RemotoPermitido()) AbrirTerminal(ficha, true);
        else if (viva is null)
            await Confirmacion.Avisar(this, "Remote Control bloqueado",
                "Tu organización lo tiene deshabilitado. Con una cuenta personal vuelve a estar disponible.");
        else
            await Confirmacion.Avisar(this, "Ya está abierta", viva.Remota
                ? "Buscala en claude.ai/code o en la app del celular."
                : "Está abierta sin Remote Control. Para prenderlo, escribí /remote-control en esa terminal.", ficha.Titulo);
    });

    void IAcciones.Etiquetar(Ficha ficha) => Hacer("No pude abrir las etiquetas", async () =>
    {
        await new DialogoEtiquetas(ficha).Abrir(this);
        await Releer();
    });

    void IAcciones.Archivar(Ficha ficha) => Hacer("No pude archivarla", () =>
        Escribir(() => Datos.Archivar(ficha.Conv.Id, true)));

    void IAcciones.Quitar(Ficha ficha) => Hacer("No pude quitarla", async () =>
    {
        var acepto = await Confirmacion.Pedir(this, new Pregunta("Quitar del panel", "Quitar")
        {
            Nombre = ficha.Titulo,
            Aviso = "La charla no se borra: sigue en disco y se puede volver a guardar."
        });
        if (acepto) await Escribir(() => Datos.Quitar(ficha.Conv.Id));
    });

    void IAcciones.Borrar(Ficha ficha) => Hacer("No pude borrarla", async () =>
    {
        if (await EstaAbierta(ficha)) return;
        var rastros = Borrado.Rastros(ficha.Conv.Sesion);
        var filas = rastros.Select(r => (r.Nombre, (string?)Borrado.Tamano(r.Bytes))).Prepend(("la entrada del panel", null)).ToList();
        if (rastros.Count == 0) filas.Add(("(la charla ya no está en disco)", null));
        var acepto = await Confirmacion.Pedir(this, new Pregunta("Borrar para siempre", "Borrar")
        {
            Nombre = ficha.Titulo, Filas = filas, Icono = "tacho", Peligro = true,
            Aviso = "No va a la papelera y no se va a poder retomar."
        });
        if (acepto && !await EstaAbierta(ficha)) await Escribir(() => Borrado.Borrar(ficha.Conv));
    });

    private async Task<bool> EstaAbierta(Ficha ficha)
    {
        if (!Sesiones.PuedeEstarAbierta(ficha.Conv.Sesion) && !Lanzada(ficha.Conv.Sesion, TardaEnAnunciarse)) return false;
        await Confirmacion.Avisar(this, "La charla está abierta", "Cerrala en su terminal y probá de nuevo.", ficha.Titulo);
        return true;
    }

    private bool Lanzada(string sesion, TimeSpan hace) =>
        DateTime.Now - _abiertasRecien.GetValueOrDefault(sesion) < hace;

    void IAcciones.Arrastrar(Tarjeta tarjeta, PointerPressedEventArgs e)
    {
        if (!Bloqueado) _arrastre.Empezar(tarjeta, e);
    }

    private void Ordenar(IReadOnlyList<string> ids) => Hacer("No pude guardar el orden", () =>
    {
        _fichas = ids.Select(id => _fichas.First(f => f.Conv.Id == id)).ToList();
        return Escribir(() => Datos.Ordenar(ids));
    });

    // Claude tarda en anunciarse: sin la espera, un doble click abre la charla dos veces.
    private void AbrirTerminal(Ficha ficha, bool remoto)
    {
        var c = ficha.Conv;
        if (Lanzada(c.Sesion, EntreAperturas)) Avisar("Ya la estoy abriendo.");
        else if (Terminal.Abrir(c.Cwd, c.Sesion, remoto, ficha.Titulo)) _abiertasRecien[c.Sesion] = DateTime.Now;
        else
            Avisar("No pude abrir una terminal. Tiene que haber instalada alguna de: " +
                   string.Join(", ", Terminal.Soportadas().Take(4)) + "…");
    }

    private async Task Escribir(Action cambio)
    {
        _cambios++;
        try { await Task.Run(cambio); }
        finally { await Releer(); }
    }

    private async Task Releer()
    {
        _cambios++;
        while (_latiendo) await Task.Delay(20);
        _novedad = "";
        await Latir();
    }

    private async void Hacer(string siFalla, Func<Task> accion)
    {
        try { await accion(); }
        catch (Exception ex) { await Confirmacion.Avisar(this, siFalla, ex.Message); }
    }
}
