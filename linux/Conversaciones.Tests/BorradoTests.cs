using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class BorradoTests : Entorno
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    private (Conversacion Conv, string Transcript, string Adjuntos) Charla()
    {
        var cwd = Carpeta("p");
        var transcript = Transcript(cwd, Sesion);
        var adjuntos = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(transcript)!, Sesion, "tool-results")).FullName;
        File.WriteAllText(Path.Combine(adjuntos, "a.txt"), new string('x', 2048));
        Estados.Registrar(Barra(Sesion, "10", 1000));
        Datos.Guardar("Charla", cwd, Sesion, "p", null, null, 0);
        return (Datos.Conversaciones().Single(), transcript, Path.GetDirectoryName(adjuntos)!);
    }

    private static IReadOnlyList<(Charla Charla, string Motivo)> Borrar(Conversacion c) =>
        Borrado.Borrar([new Charla(c.Sesion, c.Cwd, c.Titulo, 0, default, c)]);

    [Fact]
    public void Antes_de_borrar_dice_que_se_va_y_cuanto_pesa()
    {
        var (_, transcript, _) = Charla();

        var rastros = Borrado.Rastros(new Charla(Sesion, "", null, 0, default, null));

        Assert.Equal([Sesion + ".jsonl", Sesion], rastros.Select(r => r.Nombre));
        Assert.Equal([new FileInfo(transcript).Length, 2048], rastros.Select(r => r.Bytes));
    }

    [Fact]
    public void Borra_la_charla_sus_adjuntos_y_la_entrada_y_nada_mas()
    {
        var (conv, transcript, adjuntos) = Charla();
        var vecina = Transcript(conv.Cwd, Otra);
        Datos.Guardar("Vecina", conv.Cwd, Otra, "p", null, null, 0);

        Assert.Empty(Borrar(conv));

        Assert.False(File.Exists(transcript));
        Assert.False(Directory.Exists(adjuntos));
        Assert.Null(Estados.Leer(Sesion));
        Assert.True(File.Exists(vecina));
        Assert.Equal("Vecina", Datos.Conversaciones().Single().Titulo);
    }

    [Fact]
    public void Una_charla_abierta_no_se_borra()
    {
        var (conv, transcript, _) = Charla();
        SesionAbierta(Sesion);

        Assert.Contains("abierta", Borrar(conv).Single().Motivo);

        Assert.True(File.Exists(transcript));
        Assert.Single(Datos.Conversaciones());
    }

    [Fact]
    public void Si_no_se_sabe_si_esta_abierta_no_se_borra()
    {
        var (conv, transcript, _) = Charla();
        var dir = Directory.CreateDirectory(Path.Combine(DirClaude, "sessions")).FullName;
        File.WriteAllText(Path.Combine(dir, Environment.ProcessId + ".json"), "{\"pid\":");

        Assert.Single(Borrar(conv));

        Assert.True(File.Exists(transcript));
    }

    [Fact]
    public void Sin_respaldo_no_se_borra_nada()
    {
        var (conv, transcript, adjuntos) = Charla();
        Directory.CreateDirectory(Datos.Ruta + ".bak");

        Assert.Contains("respaldo", Assert.Throws<DatoInvalido>(() => Borrar(conv)).Message);

        Assert.True(File.Exists(transcript) && Directory.Exists(adjuntos));
        Assert.Single(Datos.Conversaciones());
    }

    [Fact]
    public void Si_fallan_los_adjuntos_la_charla_se_puede_retomar()
    {
        var (conv, transcript, adjuntos) = Charla();
        var trabado = Path.Combine(adjuntos, "tool-results");
        File.SetUnixFileMode(trabado, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Assert.Contains("adjuntos", Borrar(conv).Single().Motivo);
            Assert.True(File.Exists(transcript));
            Assert.Single(Datos.Conversaciones());
        }
        finally { File.SetUnixFileMode(trabado, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
    }

    [Fact]
    public void Si_el_disco_no_deja_la_charla_sigue_en_el_panel()
    {
        var (conv, transcript, _) = Charla();
        var dir = Path.GetDirectoryName(transcript)!;
        var modo = File.GetUnixFileMode(dir);
        File.SetUnixFileMode(dir, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Assert.Contains("No pude borrar", Borrar(conv).Single().Motivo);
            Assert.Single(Datos.Conversaciones());
        }
        finally { File.SetUnixFileMode(dir, modo); }
    }

    [Fact]
    public void Un_enlace_adentro_no_arrastra_lo_que_apunta()
    {
        var (conv, _, adjuntos) = Charla();
        var ajena = Carpeta("ajena");
        File.WriteAllText(Path.Combine(ajena, "importante.txt"), "x");
        Directory.CreateSymbolicLink(Path.Combine(adjuntos, "enlace"), ajena);

        Assert.Empty(Borrar(conv));

        Assert.True(File.Exists(Path.Combine(ajena, "importante.txt")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("*")]
    public void Un_id_que_no_es_uuid_no_borra_nada(string sesion)
    {
        Charla();

        Assert.Throws<DatoInvalido>(() => Borrado.Rastros(new Charla(sesion, "", null, 0, default, null)));
    }

    [Theory]
    [InlineData(512, "512 B")]
    [InlineData(2048, "2 KB")]
    [InlineData(3670016, "3.5 MB")]
    public void Los_tamanos_se_leen_facil(long bytes, string texto) => Assert.Equal(texto, Borrado.Tamano(bytes));
}
