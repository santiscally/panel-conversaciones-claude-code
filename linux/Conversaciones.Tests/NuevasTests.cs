using System;
using System.IO;
using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class NuevasTests : Entorno
{
    private string Abrir(string carpeta)
    {
        var salida = TerminalFalsa();
        Assert.Null(Terminal.AbrirNueva(carpeta));
        Esperar(salida);
        return Path.GetFileNameWithoutExtension(Directory.GetFiles(Estados.Dir, "*.nueva").Single());
    }

    private static string Linea(string cwd, string tipo, string contenido) =>
        $$"""{"type":"{{tipo}}","cwd":"{{cwd}}","message":{"content":"{{contenido}}"} }""";

    [Fact]
    public void Aparece_recien_con_el_primer_mensaje()
    {
        var cwd = Carpeta("proyecto");
        var sesion = Abrir(cwd);
        Nuevas.Recoger(Sesiones.Vivas());
        Assert.False(Datos.TieneSesion(sesion));

        Transcript(cwd, sesion, $$"""{"type":"user","cwd":"{{cwd}}","message":{"content":"hola"} }""");
        Nuevas.Recoger(Sesiones.Vivas());

        Assert.Equal("proyecto", Datos.Conversaciones().Single(c => c.Sesion == sesion).Proyecto);
        Assert.Empty(Directory.GetFiles(Estados.Dir, "*.nueva"));
    }

    [Theory]
    [InlineData("user", "<command-name>/exit</command-name>")]
    [InlineData("user", "<local-command-stdout>Bye</local-command-stdout>")]
    [InlineData("system", "hola")]
    public void Un_comando_local_no_cuenta_como_mensaje(string tipo, string contenido)
    {
        var cwd = Carpeta("proyecto");
        var sesion = Abrir(cwd);
        Transcript(cwd, sesion, Linea(cwd, tipo, contenido));

        Nuevas.Recoger(Sesiones.Vivas());

        Assert.False(Datos.TieneSesion(sesion));
    }

    [Fact]
    public void Una_carpeta_que_es_un_enlace_tambien_aparece()
    {
        var real = Carpeta("real");
        var enlace = Path.Combine(Raiz, "enlace");
        Directory.CreateSymbolicLink(enlace, real);
        var sesion = Abrir(enlace);
        Transcript(real, sesion, Linea(real, "user", "hola"));

        Nuevas.Recoger(Sesiones.Vivas());

        Assert.True(Datos.TieneSesion(sesion));
    }

    [Fact]
    public void Se_olvida_de_la_que_se_cerro_sin_escribir()
    {
        var sesion = Abrir(Carpeta("proyecto"));
        var marca = Path.Combine(Estados.Dir, sesion + ".nueva");
        File.SetLastWriteTimeUtc(marca, DateTime.UtcNow.AddDays(-2));

        SesionAbierta(sesion);
        Nuevas.Recoger(Sesiones.Vivas());
        Assert.True(File.Exists(marca));

        Directory.Delete(Path.Combine(DirClaude, "sessions"), true);
        Nuevas.Recoger(Sesiones.Vivas());
        Assert.False(File.Exists(marca));
    }

    [Fact]
    public void Si_no_hay_terminal_no_queda_nada_anotado()
    {
        Fijar("PATH", Raiz);

        Assert.NotNull(Terminal.AbrirNueva(Carpeta("proyecto")));

        Assert.False(Directory.Exists(Estados.Dir) && Directory.EnumerateFiles(Estados.Dir, "*.nueva").Any());
    }
}
