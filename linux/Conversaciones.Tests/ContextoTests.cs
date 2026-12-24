using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class ContextoTests : Entorno
{
    private const string Uso =
        """{"type":"assistant","message":{"usage":{"input_tokens":2,"cache_read_input_tokens":140000,"output_tokens":198}}}""";

    [Fact]
    public void El_porcentaje_es_el_de_Claude_y_no_una_cuenta_del_panel()
    {
        var cwd = Carpeta("p");
        Transcript(cwd, Sesion, Uso);
        Estados.Registrar(Barra(Sesion, "35", 140200));

        var c = Transcripts.DeSesion(cwd, Sesion);

        Assert.Equal(35, c.Porcentaje);
        Assert.Equal(140200, c.Tokens);
    }

    [Fact]
    public void Sin_dato_de_Claude_muestra_tokens_y_no_inventa_porcentaje()
    {
        var cwd = Carpeta("p");
        Transcript(cwd, Sesion, Uso);

        var c = Transcripts.DeSesion(cwd, Sesion);

        Assert.Null(c.Porcentaje);
        Assert.Equal(140200, c.Tokens);
        Assert.Equal("140.2k tokens", c.Texto);
    }

    [Fact]
    public void Un_dato_nuevo_de_Claude_se_ve_aunque_el_transcript_no_haya_cambiado()
    {
        var cwd = Carpeta("p");
        Transcript(cwd, Sesion, Uso);
        Assert.Null(Transcripts.DeSesion(cwd, Sesion).Porcentaje);

        Estados.Registrar(Barra(Sesion, "36", 144000));

        Assert.Equal("36%  ·  144k tokens", Transcripts.DeSesion(cwd, Sesion).Texto);
    }
}
