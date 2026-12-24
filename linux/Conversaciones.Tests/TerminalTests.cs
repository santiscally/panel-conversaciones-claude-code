using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class TerminalTests : Entorno
{
    [Fact]
    public void Chat_nuevo_abre_claude_en_esa_carpeta_sin_reanudar()
    {
        var salida = TerminalFalsa();
        var carpeta = Carpeta("con espacio");

        Assert.Null(Terminal.AbrirNueva(carpeta));

        var texto = Esperar(salida);
        Assert.StartsWith(carpeta + "\n", texto);
        Assert.Matches("claude --session-id [0-9a-f-]{36}; exec bash", texto);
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

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Traer_al_frente_activa_la_pestana_de_esa_charla(int codigo, bool esperado)
    {
        var salida = Path.Combine(Raiz, "gdbus.txt");
        Ejecutable("gdbus", $"printf '%s\\n' \"$@\" > '{salida}'; exit {codigo}");
        Fijar("PATH", Raiz + ":/usr/bin:/bin");
        using var p = EnGnomeTerminal("/org/gnome/Terminal/screen/10ab43f0_6672_4898_b20f_46a946f56069");

        var pudo = Terminal.TraerAlFrente(p.Id);
        p.Kill();

        Assert.Equal(esperado, pudo);
        Assert.Contains("10ab43f0-6672-4898-b20f-46a946f56069\n[]\nuint32 ", File.ReadAllText(salida));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("--address=unix:path=/tmp/x")]
    [InlineData("/org/gnome/Terminal/screen/10ab43f0_6672_4898_b20f_46a946f56069")]
    public void Fuera_de_GNOME_Terminal_no_intenta_nada(string? pantalla)
    {
        Ejecutable("gdbus", "exit 0");
        Fijar("PATH", Raiz + ":/usr/bin:/bin");
        using var p = Dormido(pantalla);

        var pudo = Terminal.TraerAlFrente(p.Id);
        p.Kill();

        Assert.False(pudo);
    }

    [Fact]
    public void Un_proceso_que_ya_no_existe_no_rompe() => Assert.False(Terminal.TraerAlFrente(int.MaxValue));
}
