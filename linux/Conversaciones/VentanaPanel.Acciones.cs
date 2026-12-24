using System;
using System.Collections.Generic;
using System.IO;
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
    private readonly HashSet<string> _borrando = new();

    void IAcciones.Abrir(Charla charla) => Hacer("No pude abrir la charla", async () =>
    {
        if (Sesiones.Vivas().GetValueOrDefault(charla.Sesion) is not { } viva) AbrirTerminal(charla, false);
        else if (!await Task.Run(() => Terminal.TraerAlFrente(viva.Pid)))
            Avisar("Ya está abierta, pero no pude traer su terminal al frente.");
    });

    void IAcciones.AbrirRemoto(Ficha ficha) => Hacer("No pude abrir la charla", async () =>
    {
        var viva = Sesiones.Vivas().GetValueOrDefault(ficha.Conv.Sesion);
        if (viva is null && Terminal.RemotoPermitido()) AbrirTerminal(ficha.Charla, true);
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
        Escribir(() => Datos.Archivar(ficha.Conv.Id, !ficha.Conv.Archivada)));

    void IAcciones.Sumar(Charla charla) => Hacer("No pude sumarla al panel", () => Escribir(() =>
    {
        if (charla.Conv is { } c) Datos.Archivar(c.Id, false);
        else if (Transcripts.Ubicar(charla.Sesion) is null)
            throw new DatoInvalido("No sé en qué carpeta se usó esa charla, así que no la puedo sumar.");
        else Guardado.Guardar(charla.Cwd, charla.Nombre, null, null, charla.Sesion);
    }));

    void IAcciones.Quitar(Ficha ficha) => Hacer("No pude quitarla", async () =>
    {
        var acepto = await Confirmacion.Pedir(this, new Pregunta("Quitar del panel", "Quitar")
        {
            Nombre = ficha.Titulo,
            Aviso = "La charla no se borra: sigue en disco y se puede volver a guardar."
        });
        if (acepto) await Escribir(() => Datos.Quitar(ficha.Conv.Id));
    });

    void IAcciones.Borrar(IReadOnlyList<Charla> elegidas) => Hacer("No pude borrar", async () =>
    {
        var charlas = await Task.Run(() => Historial.AlDia(elegidas));
        if (charlas is [var unica] && await EstaAbierta(unica)) return;
        if (!await Confirmacion.Pedir(this, PreguntaDeBorrado(charlas))) return;
        var recientes = charlas.Where(c => Lanzada(c.Sesion, TardaEnAnunciarse)).ToList();
        var quedaron = recientes.Select(c => (c, "La acabás de abrir.")).ToList();
        _borrando.UnionWith(charlas.Select(c => c.Sesion));
        try { await Escribir(() => quedaron.AddRange(Borrado.Borrar(charlas.Except(recientes).ToList()))); }
        finally { _borrando.ExceptWith(charlas.Select(c => c.Sesion)); }
        if (quedaron.Count > 0)
            throw new DatoInvalido(string.Join("\n\n", quedaron.Select(q => charlas.Count == 1 ? q.Item2 : $"{q.c.Titulo}: {q.Item2}")));
    });

    private static Pregunta PreguntaDeBorrado(IReadOnlyList<Charla> charlas)
    {
        const string aviso = "No va a la papelera y no se va a poder retomar.";
        var pregunta = new Pregunta("Borrar para siempre", "Borrar") { Icono = "tacho", Peligro = true };
        if (charlas is [var c])
        {
            var rastros = Borrado.Rastros(c);
            var varias = rastros.Select(r => Path.GetDirectoryName(r.Ruta)).Distinct().Count() > 1;
            var filas = rastros.Select(r => (varias ? Path.GetRelativePath(Transcripts.RaizProyectos, r.Ruta) : r.Nombre,
                (string?)Borrado.Tamano(r.Bytes))).ToList();
            if (filas.Count == 0) filas.Add(("(la charla ya no está en disco)", null));
            if (c.Conv is not null) filas.Insert(0, ("la entrada del panel", null));
            return pregunta with { Nombre = c.Titulo, Filas = filas, Aviso = aviso };
        }
        var enPanel = charlas.Count(x => x.Conv is not null);
        var primeras = charlas.Take(8).Select(x => (x.Titulo, (string?)Borrado.Tamano(x.Bytes))).ToList();
        if (charlas.Count > 8) primeras.Add(($"… y {charlas.Count - 8} más", null));
        return pregunta with
        {
            Aceptar = $"Borrar las {charlas.Count}",
            Nombre = $"{charlas.Count} conversaciones  ·  {Borrado.Tamano(charlas.Sum(x => x.Bytes))}",
            Filas = primeras,
            Aviso = "No van a la papelera y no se van a poder retomar." +
                    (enPanel > 0 ? $" También {(enPanel == 1 ? "se va 1 tarjeta" : $"se van {enPanel} tarjetas")} del panel." : "")
        };
    }

    private async Task<bool> EstaAbierta(Charla c)
    {
        if (!Sesiones.PuedeEstarAbierta(c.Sesion) && !Lanzada(c.Sesion, TardaEnAnunciarse)) return false;
        await Confirmacion.Avisar(this, "La charla está abierta", "Cerrala en su terminal y probá de nuevo.", c.Titulo);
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
    private void AbrirTerminal(Charla c, bool remoto)
    {
        if (_borrando.Contains(c.Sesion)) Avisar("Esa charla se está borrando.");
        else if (Lanzada(c.Sesion, EntreAperturas)) Avisar("Ya la estoy abriendo.");
        else if (!Directory.Exists(c.Cwd)) Avisar($"La carpeta de esa charla ya no existe: {c.Cwd}");
        else if (Terminal.Abrir(c.Cwd, c.Sesion, remoto, c.Titulo)) _abiertasRecien[c.Sesion] = DateTime.Now;
        else
            Avisar("No pude abrir una terminal. Tiene que haber instalada alguna de: " +
                   string.Join(", ", Terminal.Soportadas().Take(4)) + "…");
    }

    private void PedirLogin(string donde, string comando, string aviso) => Hacer("No pude abrir el login", async () =>
    {
        var pregunta = new Pregunta($"Entrar a {donde} con otra cuenta", "Abrir el login")
        {
            Icono = "persona", Filas = [(comando, null)],
            Aviso = "Se abre una terminal con ese comando. " + aviso
        };
        if (await Confirmacion.Pedir(this, pregunta) && !Terminal.AbrirLogin(comando)) Avisar("No pude abrir una terminal.");
    });

    private double AltoDePantalla() =>
        Screens.ScreenFromWindow(this) is { } p ? p.WorkingArea.Height / p.Scaling : Preferencias.AltoMaximo;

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
        await ReleerCajon();
    }

    private async Task ReleerCajon()
    {
        try { await _cajon.Releer(); }
        catch (Exception ex) { Avisar("No pude releer el historial: " + ex.Message); }
    }

    private async void Hacer(string siFalla, Func<Task> accion)
    {
        try { await accion(); }
        catch (Exception ex) { await Confirmacion.Avisar(this, siFalla, ex.Message); }
    }
}
