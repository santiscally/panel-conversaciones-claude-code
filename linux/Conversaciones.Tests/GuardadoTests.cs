using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class GuardadoTests : Entorno
{
    [Fact]
    public void Guarda_la_sesion_en_curso_aunque_se_haya_movido_de_carpeta()
    {
        var origen = Carpeta("proyecto");
        var otra = Carpeta("otra");
        Transcript(origen, Sesion);
        Fijar("CLAUDE_CODE_SESSION_ID", Sesion);

        Guardado.Guardar(otra, "Charla", "recap");

        var c = Datos.Conversaciones().Single();
        Assert.Equal(Sesion, c.Sesion);
        Assert.Equal(origen, c.Cwd);
        Assert.Equal("proyecto", c.Proyecto);
    }

    [Fact]
    public void Sin_id_en_el_entorno_toma_la_mas_reciente_de_la_carpeta()
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion);

        Guardado.Guardar(cwd, "Charla", null);

        Assert.Equal(Sesion, Datos.Conversaciones().Single().Sesion);
    }

    [Fact]
    public void La_carpeta_sale_del_primer_registro_que_coincide_con_el_transcript()
    {
        var origen = Carpeta("mi proyecto");
        Transcript(origen, Sesion,
            """{"type":"ai-title","aiTitle":"T"}""",
            "{\"type\":\"user\",\"cwd\":\"/tmp\"}",
            $"{{\"type\":\"user\",\"cwd\":\"{origen}\"}}");

        Assert.Equal(origen, Transcripts.Ubicar(Sesion)?.Cwd);
    }

    [Fact]
    public void Sin_ninguna_sesion_lo_dice_y_no_guarda()
    {
        Assert.Contains("No encuentro", Guardado.Guardar(Carpeta("vacia"), null, null));
        Assert.Empty(Datos.Conversaciones());
    }

    [Fact]
    public void El_texto_usa_el_porcentaje_de_Claude()
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion);
        Estados.Registrar(Barra(Sesion, "35", 140200));

        Assert.Contains("35%", Guardado.Guardar(cwd, "Charla", null));
    }

    [Fact]
    public void Si_la_sesion_pedida_no_esta_no_guarda_otra()
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion);

        var r = Guardado.Guardar(cwd, null, null, sesion: "99999999-2222-3333-4444-555555555555");

        Assert.Contains("No encuentro", r);
        Assert.Empty(Datos.Conversaciones());
    }

    [Fact]
    public void Si_ninguna_carpeta_coincide_usa_la_primera_del_transcript()
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion, "{\"type\":\"user\",\"cwd\":\"/tmp\"}");

        Assert.Equal("/tmp", Transcripts.Ubicar(Sesion)?.Cwd);
    }
}
