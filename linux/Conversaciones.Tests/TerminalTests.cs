using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class TerminalTests : Entorno
{
    private string TerminalFalsa()
    {
        var salida = Path.Combine(Raiz, "args.txt");
        var exe = Path.Combine(Raiz, "terminal-falsa");
        File.WriteAllText(exe, $"#!/bin/bash\nprintf '%s\\n' \"$PWD\" \"$@\" > '{salida}.tmp'; mv '{salida}.tmp' '{salida}'\n");
        File.SetUnixFileMode(exe, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Fijar("TERMINAL", exe);
        return salida;
    }

    private static string Esperar(string archivo)
    {
        var reloj = Stopwatch.StartNew();
        while (!File.Exists(archivo) && reloj.Elapsed < TimeSpan.FromSeconds(5)) Thread.Sleep(20);
        return File.ReadAllText(archivo);
    }

    [Fact]
    public void Chat_nuevo_abre_claude_en_esa_carpeta_sin_reanudar()
    {
        var salida = TerminalFalsa();
        var carpeta = Carpeta("con espacio");

        Assert.Null(Terminal.AbrirNueva(carpeta));

        var texto = Esperar(salida);
        Assert.StartsWith(carpeta + "\n", texto);
        Assert.Contains("claude; exec bash", texto);
        Assert.DoesNotContain("--resume", texto);
    }

    [Fact]
    public void Reanudar_sigue_igual()
    {
        var salida = TerminalFalsa();

        Assert.True(Terminal.Abrir(Carpeta("p"), Sesion));

        Assert.Contains($"claude --resume {Sesion}; exec bash", Esperar(salida));
    }

    [Fact]
    public void Una_carpeta_que_ya_no_esta_avisa_y_no_abre()
    {
        var salida = TerminalFalsa();

        Assert.Contains("ya no existe", Terminal.AbrirNueva(Path.Combine(Raiz, "borrada")));

        Thread.Sleep(200);
        Assert.False(File.Exists(salida));
    }
}
