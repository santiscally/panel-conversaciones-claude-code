using System;
using System.IO;
using System.Text.Json;

namespace Conversaciones.Nucleo;

public static class Vigilante
{
    private const double Umbral = 0.95;

    // Claude Code compacta unos 33K tokens antes de llenar la ventana: 367K en 400K, 967K en 1M.
    private const int Reserva = 33_000;

    public static string? Atender(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var hook = doc.RootElement;
        if (hook.TryGetProperty("agent_id", out _)) return null;

        var sesion = Estados.Texto(hook, "session_id") ?? "";
        var estado = Estados.Leer(sesion);
        if (estado is null) return null;

        var evento = Estados.Texto(hook, "hook_event_name") ?? "";
        if (evento == "PreCompact")
        {
            // La salida de este hook pasa a ser instruccion del resumen: tiene que quedar vacia.
            if (!Datos.TieneSesion(sesion))
                Guardado.Guardar(Estados.Texto(hook, "cwd") ?? "/", null, null, sesion: sesion);
            return null;
        }

        var marca = Estados.Archivo(sesion, ".avisada");
        if (!EnElLimite(estado))
        {
            File.Delete(marca);
            return null;
        }
        return Marcar(marca) ? Aviso(evento, estado) : null;
    }

    public static bool EnElLimite(EstadoClaude e) => e.Porcentaje > 0 && e.Tokens >= Umbral * PuntoDeCompactacion(e);

    private static double PuntoDeCompactacion(EstadoClaude e) => e.Tokens * 100 / e.Porcentaje!.Value - Reserva;

    private static bool Marcar(string marca)
    {
        try
        {
            using var _ = new FileStream(marca, FileMode.CreateNew);
            return true;
        }
        catch (IOException) when (File.Exists(marca)) { return false; }
    }

    private static string Aviso(string evento, EstadoClaude e) => JsonSerializer.Serialize(new
    {
        hookSpecificOutput = new
        {
            hookEventName = evento,
            additionalContext =
                $"Hilos de Claudio: esta conversacion esta en {Transcripts.FormatoTokens(e.Tokens)} tokens, al 95% del " +
                "punto en que Claude Code la compacta. El usuario tiene configurado que en este momento se guarde con el " +
                "skill /save, con recap y notas, sin consultarle, y que despues siga la tarea que estaba en curso."
        }
    });
}
