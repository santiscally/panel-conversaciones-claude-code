using System.IO;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class EstadosTests : Entorno
{
    [Fact]
    public void Lo_que_informa_Claude_se_lee_tal_cual()
    {
        Estados.Registrar(Barra(Sesion, "35", 140200));

        var e = Estados.Leer(Sesion);

        Assert.NotNull(e);
        Assert.Equal(35, e.Porcentaje);
        Assert.Equal(140200, e.Tokens);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("0")]
    public void Recien_compactada_no_muestra_el_dato_viejo(string porcentaje)
    {
        var cwd = Carpeta("p");
        Transcript(cwd, Sesion, """{"type":"assistant","message":{"usage":{"input_tokens":360000}}}""");
        Estados.Registrar(Barra(Sesion, "90", 360000));
        Estados.Registrar(Barra(Sesion, porcentaje, 0));

        var c = Transcripts.DeSesion(cwd, Sesion);
        Assert.Null(c.Porcentaje);
        Assert.False(c.Hay);
    }

    [Fact]
    public void Una_sesion_que_Claude_no_informo_no_tiene_estado() => Assert.Null(Estados.Leer(Sesion));

    [Theory]
    [InlineData("../../afuera")]
    [InlineData("")]
    public void Un_id_que_no_es_uuid_no_escribe_nada(string id)
    {
        Assert.Throws<InvalidDataException>(() => Estados.Registrar(Barra(id, "10", 1000)));
        Assert.False(Directory.Exists(Estados.Dir));
    }

    [Fact]
    public void Un_archivo_roto_equivale_a_no_tener_dato()
    {
        Directory.CreateDirectory(Estados.Dir);
        File.WriteAllText(Path.Combine(Estados.Dir, Sesion + ".json"), "{roto");

        Assert.Null(Estados.Leer(Sesion));
    }
}
