using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Lo que se puede hacer con el panel desde una terminal.</summary>
internal static class Comandos
{
    private const string Simular = "--simular";

    public static void Cerrar() =>
        Console.WriteLine(Instancia.Cerrar() switch
        {
            true => "Listo, cerré el panel.",
            null => "No hay ningún panel abierto.",
            false => throw new DatoInvalido("Se lo pedí, pero el panel no se cerró.")
        });

    /// <summary>conversaciones borrar [id] [--simular] [-y]</summary>
    public static void Borrar(string[] opciones)
    {
        Exigir(opciones, "-y", Simular);
        var fichas = Todas();
        if (Texto(opciones) is not { } id)
        {
            Listar("En el panel:", fichas, f => $"  {f.Conv.Id,-46} {f.Titulo}");
            Console.WriteLine("\nPara borrar una:  conversaciones borrar <id>");
            return;
        }
        if (fichas.FirstOrDefault(f => f.Conv.Id == id) is not { } ficha)
            throw new DatoInvalido($"No hay ninguna conversación con id \"{id}\". Con \"conversaciones borrar\" se ven todas.");
        Console.WriteLine($"Se borra para siempre \"{ficha.Titulo}\":\n  - la entrada del panel");
        foreach (var r in Borrado.Rastros(ficha.Charla)) Console.WriteLine($"  - {r.Nombre}  ({Borrado.Tamano(r.Bytes)})");
        if (opciones.Contains(Simular)) Console.WriteLine("Es una simulación: no se tocó nada.");
        else if (opciones.Contains("-y") || Confirma()) Borrar(ficha);
    }

    private static void Borrar(Ficha ficha)
    {
        if (Borrado.Borrar([ficha.Charla]) is [var fallo]) throw new DatoInvalido(fallo.Motivo);
        Console.WriteLine("Borrada.");
    }

    private static bool Confirma()
    {
        Console.Write("No se va a poder retomar. Escribí BORRAR para confirmar: ");
        if (Console.In.ReadLine() is not { } respuesta)
            throw new DatoInvalido("\nAcá no se puede confirmar. Si es lo que querés, repetilo con -y.");
        if (respuesta.Trim() == "BORRAR") return true;
        Console.WriteLine("Cancelado, no se tocó nada.");
        return false;
    }

    /// <summary>conversaciones remoto [parte del titulo] [--simular]</summary>
    public static void Remoto(string[] opciones)
    {
        Exigir(opciones, Simular);
        PonerAlDia();
        var fichas = Fichas.Leer(Sesiones.Vivas(), anotar: false);
        if (Texto(opciones) is not { } texto)
        {
            Listar("En el panel:", fichas, Estado);
            Console.WriteLine("\nPara abrir una en remoto:  conversaciones remoto <parte del título>");
            return;
        }
        var coinciden = fichas.Where(f => new[] { f.Titulo, f.Conv.Id, f.Conv.Proyecto ?? "" }
            .Any(t => t.Contains(texto, StringComparison.CurrentCultureIgnoreCase))).ToList();
        if (coinciden is [var una]) AbrirRemoto(una, opciones.Contains(Simular));
        else if (coinciden.Count == 0) Listar($"No encontré ninguna que coincida con \"{texto}\". Las que hay:", fichas, Estado);
        else Listar($"Hay {coinciden.Count} que coinciden con \"{texto}\". ¿Cuál de estas?", coinciden, Estado);
    }

    private static void AbrirRemoto(Ficha f, bool simular)
    {
        if (f.Viva is { Remota: true })
            Console.WriteLine($"\"{f.Titulo}\" ya está en remoto. Buscala en claude.ai/code o en la app del celular.");
        else if (f.Viva is not null)
            Console.WriteLine($"\"{f.Titulo}\" está abierta sin remoto. Escribí /remote-control en esa terminal.");
        else if (!Terminal.RemotoPermitido())
            throw new DatoInvalido("Tu organización deshabilitó Remote Control.");
        else if (!Directory.Exists(f.Conv.Cwd))
            throw new DatoInvalido($"La carpeta de esa charla ya no existe: {f.Conv.Cwd}");
        else if (simular)
            Console.WriteLine($"Abriría en {f.Conv.Cwd}:\n  {Terminal.Comando(f.Conv.Sesion, true, f.Titulo)}");
        else if (Terminal.Abrir(f.Conv.Cwd, f.Conv.Sesion, true, f.Titulo))
            Console.WriteLine($"Abriendo \"{f.Titulo}\" con Remote Control. En unos segundos aparece en claude.ai/code y en la app.");
        else throw new DatoInvalido("No pude abrir una terminal.");
    }

    private static string Estado(Ficha f) =>
        $"  {(f.Viva is null ? "[cerrada]" : f.Viva.Remota ? "[REMOTO ]" : "[abierta]")} {f.Titulo}   ({f.Conv.Id})";

    private static void Listar(string titulo, IReadOnlyList<Ficha> fichas, Func<Ficha, string> linea)
    {
        Console.WriteLine(fichas.Count == 0 ? "El panel está vacío." : titulo);
        foreach (var f in fichas) Console.WriteLine(linea(f));
    }

    // Un error de tipeo en --simular no puede terminar borrando de verdad.
    private static void Exigir(string[] opciones, params string[] conocidas)
    {
        if (opciones.FirstOrDefault(o => o.StartsWith('-') && !conocidas.Contains(o)) is { } rara)
            throw new DatoInvalido($"No conozco la opción {rara}, así que no hice nada. Están: {string.Join(", ", conocidas)}");
    }

    private static void PonerAlDia()
    {
        if (File.Exists(Datos.Ruta)) Datos.Inicializar();
    }

    private static List<Ficha> Todas()
    {
        PonerAlDia();
        return Datos.Conversaciones().Concat(Datos.Conversaciones(archivadas: true))
            .Select(c => new Ficha(c, c.Titulo, Contexto.Vacio, null)).ToList();
    }

    private static string? Texto(string[] opciones)
    {
        var texto = string.Join(" ", opciones.Where(o => !o.StartsWith('-'))).Trim();
        return texto.Length == 0 ? null : texto;
    }
}
