using System.IO;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class RemotoTests : Entorno
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("{\"restrictions\":{\"allow_remote_control\":{\"allowed\":false}}}", false)]
    [InlineData("{\"restrictions\":{\"allow_remote_control\":{\"allowed\":true}}}", true)]
    [InlineData("{\"restrictions\":{}}", true)]
    [InlineData("{", true)]
    public void La_politica_de_la_organizacion_manda(string? politica, bool permitido)
    {
        if (politica is not null) File.WriteAllText(Path.Combine(DirClaude, "policy-limits.json"), politica);

        Assert.Equal(permitido, Terminal.RemotoPermitido());
    }

    [Fact]
    public void Una_politica_ilegible_no_traba_el_panel()
    {
        var f = Path.Combine(DirClaude, "policy-limits.json");
        File.WriteAllText(f, "{}");
        File.SetUnixFileMode(f, UnixFileMode.None);

        Assert.True(Terminal.RemotoPermitido());
    }

    [Theory]
    [InlineData("$(touch x)")]
    [InlineData("")]
    public void Un_id_que_no_es_uuid_no_llega_a_la_terminal(string sesion) =>
        Assert.Throws<DatoInvalido>(() => Terminal.Comando(sesion));

    [Theory]
    [InlineData("Login: la 'API' $(rm -rf ~)", "--remote-control 'Login la API rm -rf'")]
    [InlineData("", "--remote-control;")]
    public void El_nombre_viaja_limpio(string titulo, string esperado) =>
        Assert.Contains(esperado, Terminal.Comando(Sesion, true, titulo));
}
