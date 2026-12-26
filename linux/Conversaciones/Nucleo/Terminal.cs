using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Conversaciones.Nucleo;

/// <summary>
/// Abre una conversacion en la terminal del escritorio. En Windows esto era
/// Windows Terminal y listo; en Linux no hay una sola, asi que se prueba una
/// lista en orden y gana la primera que este instalada.
/// </summary>
public static class Terminal
{
    // El orden no es alfabetico: primero lo que el usuario eligio ($TERMINAL),
    // despues el alias de Debian, y recien ahi las conocidas por popularidad.
    // Cada una recibe los argumentos a su manera, no hay estandar.
    private static readonly (string Exe, Func<string, string, string[]> Args)[] Conocidas =
    {
        ("x-terminal-emulator", (cwd, cmd) => new[] { "-e", "bash", "-c", Cd(cwd, cmd) }),
        ("konsole",             (cwd, cmd) => new[] { "--workdir", cwd, "-e", "bash", "-c", cmd }),
        ("gnome-terminal",      (cwd, cmd) => new[] { "--working-directory=" + cwd, "--", "bash", "-c", cmd }),
        ("xfce4-terminal",      (cwd, cmd) => new[] { "--working-directory=" + cwd, "-e", "bash -c " + Comillas(cmd) }),
        ("kitty",               (cwd, cmd) => new[] { "--directory", cwd, "bash", "-c", cmd }),
        ("alacritty",           (cwd, cmd) => new[] { "--working-directory", cwd, "-e", "bash", "-c", cmd }),
        ("wezterm",             (cwd, cmd) => new[] { "start", "--cwd", cwd, "--", "bash", "-c", cmd }),
        ("foot",                (cwd, cmd) => new[] { "--working-directory=" + cwd, "bash", "-c", cmd }),
        ("xterm",               (cwd, cmd) => new[] { "-e", "bash", "-c", Cd(cwd, cmd) })
    };

    private static string Cd(string cwd, string cmd) => $"cd {Comillas(cwd)} && {cmd}";

    internal static string Comillas(string s) => "'" + s.Replace("'", "'\\''") + "'";

    /// <summary>Que se va a ejecutar adentro de la terminal. El `exec bash` del
    /// final deja la ventana abierta cuando Claude Code termina, igual que el
    /// `cmd /k` de la version de Windows.</summary>
    public static string Comando(string sesion, bool remoto = false, string? nombre = null) =>
        $"claude --resume {Uuid(sesion)}{(remoto ? " --remote-control" + NombreRemoto(nombre) : "")}; exec bash";

    private static string Uuid(string sesion) => Guid.TryParseExact(sesion, "D", out var id)
        ? id.ToString("D")
        : throw new DatoInvalido($"El id de la sesión no tiene forma de uuid: \"{sesion}\".");

    private static string NombreRemoto(string? nombre)
    {
        var limpio = Regex.Replace(Regex.Replace(nombre ?? "", @"[^\p{L}\p{Nd} ._-]", " "), @"\s+", " ").Trim(' ', '-');
        return limpio.Length == 0 ? "" : " " + Comillas(limpio.Length > 40 ? limpio[..40].Trim() : limpio);
    }

    /// <summary>La organizacion puede prohibir Remote Control; Claude Code deja la politica en disco.</summary>
    public static bool RemotoPermitido()
    {
        var f = Path.Combine(Transcripts.DirClaude, "policy-limits.json");
        try
        {
            if (!File.Exists(f)) return true;
            using var doc = JsonDocument.Parse(File.ReadAllText(f));
            return !(doc.RootElement.TryGetProperty("restrictions", out var r) &&
                     r.TryGetProperty("allow_remote_control", out var c) &&
                     c.TryGetProperty("allowed", out var a) && a.ValueKind == JsonValueKind.False);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return true;
        }
    }

    private static string ComandoNueva(string sesion) => $"claude --session-id {sesion}; exec bash";

    /// <summary>La primera terminal instalada, o null si no hay ninguna.</summary>
    public static string? Cual()
    {
        var propia = Environment.GetEnvironmentVariable("TERMINAL");
        if (!string.IsNullOrWhiteSpace(propia) && EnPath(propia) is { } p) return p;
        return Conocidas.Select(t => EnPath(t.Exe)).FirstOrDefault(p => p is not null);
    }

    private static string? EnPath(string exe)
    {
        if (exe.Contains('/')) return File.Exists(exe) ? exe : null;
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = Path.Combine(dir, exe);
            if (File.Exists(f)) return f;
        }
        return null;
    }

    /// <summary>Arma el lanzamiento sin ejecutarlo. Separado a proposito: asi se
    /// puede ver que se iba a correr sin abrir ninguna ventana.</summary>
    public static (string Exe, string[] Args)? Preparar(string cwd, string sesion, bool remoto = false, string? nombre = null) =>
        PrepararComando(cwd, Comando(sesion, remoto, nombre));

    private static (string Exe, string[] Args)? PrepararComando(string cwd, string comando)
    {
        var exe = Cual();
        if (exe is null) return null;
        var nombre = Path.GetFileName(exe);
        var receta = Conocidas.FirstOrDefault(t => t.Exe == nombre).Args
                     ?? ((c, cmd) => new[] { "-e", "bash", "-c", Cd(c, cmd) });
        return (exe, receta(cwd, comando));
    }

    public static bool Abrir(string cwd, string sesion, bool remoto = false, string? nombre = null) =>
        Lanzar(cwd, Preparar(cwd, sesion, remoto, nombre));

    /// <summary>Abre una terminal con un login. El panel no ve lo que se escribe ahi.</summary>
    public static bool AbrirLogin(string comando) =>
        Lanzar(Carpetas.Home, PrepararComando(Carpetas.Home, comando + "; exec bash"));

    /// <summary>Empieza un chat nuevo en esa carpeta. Devuelve el motivo si no pudo.</summary>
    public static string? AbrirNueva(string carpeta)
    {
        if (!Existe(carpeta)) return $"La carpeta ya no existe: {carpeta}";
        var sesion = Guid.NewGuid().ToString("D");
        Nuevas.Anotar(sesion, carpeta);
        if (Lanzar(carpeta, PrepararComando(carpeta, ComandoNueva(sesion)))) return null;
        Nuevas.Olvidar(sesion);
        return "No pude abrir una terminal.";
    }

    /// <summary>Trae al frente la pestaña donde corre esa charla. Solo GNOME Terminal lo permite.</summary>
    public static bool TraerAlFrente(int pid)
    {
        if (Pantalla(pid) is not { } pantalla || EnPath("gdbus") is not { } gdbus) return false;
        // Sin la hora del reloj monotonico, GNOME avisa que la ventana esta lista en vez de enfocarla.
        var ahora = (uint)(Stopwatch.GetTimestamp() / (Stopwatch.Frequency / 1000));
        var psi = new ProcessStartInfo(gdbus) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[]
                 {
                     "call", "--session", "--timeout", "2", "--dest", "org.gnome.Terminal",
                     "--object-path", "/org/gnome/Terminal/SearchProvider",
                     "--method", "org.gnome.Shell.SearchProvider2.ActivateResult", pantalla, "[]", $"uint32 {ahora}"
                 }) psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi)!;
            return p.WaitForExit(3000) && p.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }

    // La variable se hereda: solo vale si la charla corre directo en esa terminal, sin otra (tmux, kitty) en el medio.
    private static string? Pantalla(int pid)
    {
        const string variable = "GNOME_TERMINAL_SCREEN=/org/gnome/Terminal/screen/";
        try
        {
            if (!CorreEnGnomeTerminal(pid)) return null;
            var valor = File.ReadAllText($"/proc/{pid}/environ").Split('\0').FirstOrDefault(v => v.StartsWith(variable));
            return Guid.TryParseExact(valor?[variable.Length..].Replace('_', '-'), "D", out var g) ? g.ToString("D") : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private static bool CorreEnGnomeTerminal(int pid)
    {
        var (_, padre, tty) = Proceso(pid);
        for (var ttyHijo = tty; padre > 1;)
        {
            var arriba = Proceso(padre);
            if (arriba.Nombre.StartsWith("gnome-terminal-")) return ttyHijo == tty;
            (padre, ttyHijo) = (arriba.Padre, arriba.Tty);
        }
        return false;
    }

    private static (string Nombre, int Padre, string Tty) Proceso(int pid)
    {
        var stat = File.ReadAllText($"/proc/{pid}/stat");
        var fin = stat.LastIndexOf(')');
        var campos = stat[(fin + 2)..].Split(' ');
        return (stat[(stat.IndexOf('(') + 1)..fin], int.Parse(campos[1]), campos[4]);
    }

    private static bool Lanzar(string cwd, (string Exe, string[] Args)? plan)
    {
        if (plan is null) return false;
        var psi = new ProcessStartInfo(plan.Value.Exe) { UseShellExecute = false, WorkingDirectory = Existe(cwd) ? cwd : "/" };
        foreach (var a in plan.Value.Args) psi.ArgumentList.Add(a);
        try { Process.Start(psi); return true; }
        catch { return false; }
    }

    private static bool Existe(string dir)
    {
        try { return Directory.Exists(dir); } catch { return false; }
    }

    /// <summary>Todas las que se conocen, para poder decirle a alguien que no
    /// tiene ninguna cual instalar.</summary>
    public static IEnumerable<string> Soportadas() => Conocidas.Select(t => t.Exe);
}
