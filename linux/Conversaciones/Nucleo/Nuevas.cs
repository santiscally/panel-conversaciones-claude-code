using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Conversaciones.Nucleo;

/// <summary>Los chats abiertos con el "+": entran al panel cuando se les escribe.</summary>
public static class Nuevas
{
    private const string Extension = ".nueva";
    private static readonly TimeSpan Espera = TimeSpan.FromDays(1);

    public static void Anotar(string sesion, string cwd)
    {
        Directory.CreateDirectory(Estados.Dir);
        File.WriteAllText(Estados.Archivo(sesion, Extension), cwd);
    }

    public static void Olvidar(string sesion) => File.Delete(Estados.Archivo(sesion, Extension));

    /// <summary>Suma al panel las que ya tienen un mensaje. Devuelve el problema si alguna no pudo.</summary>
    public static string? Recoger(IReadOnlyDictionary<string, SesionViva> vivas)
    {
        if (!Directory.Exists(Estados.Dir)) return null;
        string? problema = null;
        foreach (var marca in Directory.GetFiles(Estados.Dir, "*" + Extension))
        {
            try { Recoger(marca, vivas); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException)
            {
                problema = "No pude sumar un chat nuevo al panel: " + ex.Message;
            }
        }
        return problema;
    }

    private static void Recoger(string marca, IReadOnlyDictionary<string, SesionViva> vivas)
    {
        var sesion = Path.GetFileNameWithoutExtension(marca);
        if (TieneMensaje(sesion))
        {
            Guardado.Guardar(File.ReadAllText(marca), null, null, sesion: sesion);
            File.Delete(marca);
        }
        else if (!vivas.ContainsKey(sesion) && DateTime.UtcNow - File.GetLastWriteTimeUtc(marca) > Espera)
            File.Delete(marca);
    }

    private static bool TieneMensaje(string sesion) =>
        Transcripts.Ubicar(sesion) is { } u && File.ReadLines(u.Archivo).Any(EsMensaje);

    // Un /exit tambien queda escrito como mensaje del usuario, pero no es una charla.
    internal static bool EsMensaje(string linea) =>
        linea.Contains("\"type\":\"assistant\"") ||
        (linea.Contains("\"type\":\"user\"") && !linea.Contains("\"isMeta\":true") &&
         !linea.Contains("<command-name>") && !linea.Contains("<local-command-"));
}
