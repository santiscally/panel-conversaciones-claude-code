using System.Linq;
using System.Text.Json;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class VigilanteTests : Entorno
{
    private static string Hook(string evento, string extra = "", string cwd = "/tmp") =>
        $$"""{"session_id":"{{Sesion}}","hook_event_name":"{{evento}}","cwd":"{{cwd}}"{{extra}} }""";

    [Theory]
    [InlineData("86", 344000, false)]
    [InlineData("87", 348000, false)]
    [InlineData("88", 352000, true)]
    public void Avisa_al_95_por_ciento_del_punto_de_compactacion_con_ventana_de_400k(string pct, int tokens, bool avisa)
    {
        Estados.Registrar(Barra(Sesion, pct, tokens));

        Assert.Equal(avisa, Vigilante.Atender(Hook("PostToolUse")) is not null);
    }

    [Fact]
    public void Con_la_ventana_en_1M_el_mismo_uso_no_avisa()
    {
        Estados.Registrar(Barra(Sesion, "35", 352000));

        Assert.Null(Vigilante.Atender(Hook("PostToolUse")));
    }

    [Theory]
    [InlineData("PostToolUse")]
    [InlineData("Stop")]
    public void El_aviso_le_pide_a_Claude_el_save(string evento)
    {
        Estados.Registrar(Barra(Sesion, "90", 360000));

        var salida = JsonDocument.Parse(Vigilante.Atender(Hook(evento))!).RootElement.GetProperty("hookSpecificOutput");

        Assert.Equal(evento, salida.GetProperty("hookEventName").GetString());
        Assert.Contains("/save", salida.GetProperty("additionalContext").GetString());
    }

    [Fact]
    public void Avisa_una_vez_por_llenado_y_de_nuevo_tras_compactar()
    {
        Estados.Registrar(Barra(Sesion, "90", 360000));
        Assert.NotNull(Vigilante.Atender(Hook("PostToolUse")));
        Assert.Null(Vigilante.Atender(Hook("PostToolUse")));
        Assert.Null(Vigilante.Atender(Hook("Stop")));

        Estados.Registrar(Barra(Sesion, "0", 0));
        Assert.Null(Vigilante.Atender(Hook("PostToolUse")));

        Estados.Registrar(Barra(Sesion, "90", 360000));
        Assert.NotNull(Vigilante.Atender(Hook("PostToolUse")));
    }

    [Fact]
    public void Un_subagente_no_dispara_el_guardado()
    {
        Estados.Registrar(Barra(Sesion, "90", 360000));

        Assert.Null(Vigilante.Atender(Hook("PostToolUse", ",\"agent_id\":\"a1\"")));
    }

    [Fact]
    public void Sin_dato_de_Claude_no_hace_nada()
    {
        Assert.Null(Vigilante.Atender(Hook("PostToolUse")));
        Assert.Null(Vigilante.Atender(Hook("PreCompact")));
        Assert.Empty(Datos.Conversaciones());
    }

    [Fact]
    public void Al_compactar_guarda_la_que_no_estaba_sin_escribir_nada_en_la_salida()
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion);
        Estados.Registrar(Barra(Sesion, "60", 240000));

        Assert.Null(Vigilante.Atender(Hook("PreCompact", cwd: cwd)));

        Assert.Equal(Sesion, Datos.Conversaciones().Single().Sesion);
    }

    [Fact]
    public void Al_compactar_no_pisa_la_que_ya_estaba()
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion);
        Estados.Registrar(Barra(Sesion, "60", 240000));
        Datos.Guardar("Mi titulo", cwd, Sesion, "proyecto", null, "mi recap", 0);

        Vigilante.Atender(Hook("PreCompact", cwd: cwd));

        var c = Datos.Conversaciones().Single();
        Assert.Equal("Mi titulo", c.Titulo);
        Assert.Equal("mi recap", c.Recap);
    }
}
