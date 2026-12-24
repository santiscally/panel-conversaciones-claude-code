using System;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Conversaciones.Nucleo;

/// <summary>Lo que el panel registra en el settings.json de Claude Code.</summary>
public static class Integracion
{
    private static readonly string[] Eventos = { "PostToolUse", "Stop", "PreCompact" };
    private static readonly Regex Barra = new(@"^'[^']*/conversaciones' estado(?: --luego '((?:[^']|'\\'')*)')?$");
    private const string Hook = "conversaciones' vigilar";

    internal static readonly JsonSerializerOptions Formato = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Ruta => Path.Combine(Transcripts.DirClaude, "settings.json");

    public static void Instalar(string binario)
    {
        var raiz = SinLoNuestro(Leer());
        var copia = Ruta + ".antes-de-hilos";
        if (File.Exists(Ruta) && !File.Exists(copia)) File.Copy(Ruta, copia);

        var barra = raiz["statusLine"] as JsonObject ?? new JsonObject { ["type"] = "command" };
        var previa = (string?)barra["command"];
        barra["command"] = Terminal.Comillas(binario) + " estado" + (previa is null ? "" : " --luego " + Terminal.Comillas(previa));
        raiz["statusLine"] = barra;

        var hooks = raiz["hooks"] as JsonObject ?? new JsonObject();
        foreach (var evento in Eventos)
        {
            var grupos = hooks[evento] as JsonArray ?? new JsonArray();
            grupos.Add(new JsonObject
            {
                ["hooks"] = new JsonArray(new JsonObject { ["type"] = "command", ["command"] = ComandoHook(binario) })
            });
            hooks[evento] = grupos;
        }
        raiz["hooks"] = hooks;
        Escribir(raiz);
    }

    public static void Quitar()
    {
        if (File.Exists(Ruta)) Escribir(SinLoNuestro(Leer()));
    }

    // Este settings.json se copia entre compus: donde no esta el binario, el hook no tiene que fallar.
    private static string ComandoHook(string binario)
    {
        var b = Terminal.Comillas(binario);
        return $"[ ! -x {b} ] || {b} vigilar";
    }

    private static string?[] Comandos(JsonNode? grupo) =>
        (grupo?["hooks"] as JsonArray)?.Select(h => (string?)h?["command"]).ToArray() ?? Array.Empty<string?>();

    private static JsonObject SinLoNuestro(JsonObject original)
    {
        var raiz = (JsonObject)original.DeepClone();
        QuitarBarra(raiz);
        if (raiz["hooks"] is not JsonObject hooks) return raiz;

        foreach (var evento in Eventos)
        {
            if (hooks[evento] is not JsonArray grupos) continue;
            foreach (var g in grupos.Where(g => Comandos(g).Any(c => c?.EndsWith(Hook) == true)).ToList()) grupos.Remove(g);
            if (grupos.Count == 0) hooks.Remove(evento);
        }
        if (hooks.Count == 0) raiz.Remove("hooks");
        return raiz;
    }

    private static void QuitarBarra(JsonObject raiz)
    {
        if (raiz["statusLine"] is not JsonObject barra || (string?)barra["command"] is not { } comando) return;
        var m = Barra.Match(comando);
        if (!m.Success) return;
        if (m.Groups[1].Success) barra["command"] = m.Groups[1].Value.Replace("'\\''", "'");
        else raiz.Remove("statusLine");
    }

    private static JsonObject Leer()
    {
        if (!File.Exists(Ruta)) return new JsonObject();
        var texto = File.ReadAllText(Ruta);
        if (string.IsNullOrWhiteSpace(texto)) return new JsonObject();
        try
        {
            return JsonNode.Parse(texto) as JsonObject ?? throw new InvalidDataException($"{Ruta} no es un objeto JSON");
        }
        catch (JsonException ex) { throw new InvalidDataException($"{Ruta} no es JSON valido: {ex.Message}", ex); }
    }

    private static void Escribir(JsonObject raiz)
    {
        Directory.CreateDirectory(Transcripts.DirClaude);
        var destino = File.Exists(Ruta) ? File.ResolveLinkTarget(Ruta, true)?.FullName ?? Ruta : Ruta;
        var temporal = destino + ".tmp-hilos";
        File.WriteAllText(temporal, raiz.ToJsonString(Formato) + "\n");
        if (File.Exists(destino)) File.SetUnixFileMode(temporal, File.GetUnixFileMode(destino));
        File.Move(temporal, destino, true);
    }
}
