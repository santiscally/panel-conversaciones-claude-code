using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Conversaciones.Nucleo;

public sealed record CuentaClaude(string Nombre, string? Organizacion);

/// <summary>Con que cuentas se esta trabajando. De esos archivos sale solo el nombre: lo demas no se convierte en texto.</summary>
public static class Cuentas
{
    private delegate object? Lector(byte[] datos);

    private static readonly ConcurrentDictionary<string, (string Sello, object? Cuenta)> Vistas = new();

    // Con CLAUDE_CONFIG_DIR, Claude Code guarda este archivo adentro de esa carpeta y no en el home.
    private static string RutaClaude => Path.Combine(
        Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } d ? d : Carpetas.Home, ".claude.json");

    private static string RutaGitHub => Path.Combine(
        Environment.GetEnvironmentVariable("GH_CONFIG_DIR") is { Length: > 0 } d ? d
        : Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } x ? x
            : Path.Combine(Carpetas.Home, ".config"), "gh"), "hosts.yml");

    public static CuentaClaude? Claude() => Mirar(RutaClaude, DeClaude) as CuentaClaude;

    /// <summary>El usuario activo de gh en github.com.</summary>
    public static string? GitHub() => Mirar(RutaGitHub, DeGitHub) as string;

    private static object? Mirar(string ruta, Lector leer)
    {
        var archivo = new FileInfo(ruta);
        if (!archivo.Exists) return null;
        var sello = $"{archivo.LastWriteTimeUtc.Ticks}|{archivo.Length}";
        var vista = Vistas.GetValueOrDefault(ruta);
        if (vista.Sello == sello) return vista.Cuenta;
        try
        {
            var datos = File.ReadAllBytes(ruta);
            try { return (Vistas[ruta] = (sello, leer(datos))).Cuenta; }
            finally { CryptographicOperations.ZeroMemory(datos); }
        }
        // Claude Code reescribe el suyo seguido: si justo esta a medias, vale lo ultimo que se leyo.
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { return vista.Cuenta; }
    }

    private static object? DeClaude(byte[] datos)
    {
        using var doc = JsonDocument.Parse(datos.AsMemory());
        if (doc.RootElement.ValueKind != JsonValueKind.Object ||
            !doc.RootElement.TryGetProperty("oauthAccount", out var c) || c.ValueKind != JsonValueKind.Object) return null;
        var nombre = Estados.Texto(c, "emailAddress") ?? Estados.Texto(c, "displayName") ?? Estados.Texto(c, "fullName");
        return new CuentaClaude(nombre ?? "cuenta", Estados.Texto(c, "organizationName"));
    }

    private static object? DeGitHub(byte[] datos)
    {
        var enGitHub = false;
        foreach (var rango in datos.AsSpan().Split((byte)'\n'))
        {
            var linea = datos.AsSpan(rango).TrimEnd(" \r"u8);
            if (linea.Length > 0 && linea[0] != ' ') enGitHub = linea.SequenceEqual("github.com:"u8);
            else if (enGitHub && linea.TrimStart((byte)' ').StartsWith("user:"u8))
                return Usuario(Encoding.UTF8.GetString(linea.TrimStart((byte)' ')["user:".Length..]).Trim());
        }
        return null;
    }

    private static string? Usuario(string texto) => Regex.IsMatch(texto, "^[A-Za-z0-9_-]{1,39}$") ? texto : null;
}
