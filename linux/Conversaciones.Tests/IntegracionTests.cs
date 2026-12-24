using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class IntegracionTests : Entorno
{
    private const string Bin = "/home/ana/.local/bin/conversaciones";

    private const string Ajena =
        """
        {
          "model": "opus",
          "hooks": {
            "PostToolUse": [
              { "matcher": "Bash", "hooks": [ { "type": "command", "command": "node 'mío.js' && echo <ok>" } ] }
            ]
          },
          "theme": "dark"
        }
        """;

    private string Settings => Path.Combine(DirClaude, "settings.json");
    private bool Registrada() => new[] { "PostToolUse", "Stop", "PreCompact" }.All(e =>
        Leer()["hooks"]?[e]?.AsArray().Any(g => ((string?)g!["hooks"]![0]!["command"])!.EndsWith($"'{Bin}' vigilar")) == true);

    private JsonNode Leer() => JsonNode.Parse(File.ReadAllText(Settings))!;

    [Fact]
    public void Instala_barra_y_hooks_sin_tocar_lo_ajeno()
    {
        File.WriteAllText(Settings, Ajena);

        Integracion.Instalar(Bin);

        var s = Leer();
        Assert.True(Registrada());
        Assert.Equal("opus", (string?)s["model"]);
        Assert.Equal(2, s["hooks"]!["PostToolUse"]!.AsArray().Count);
        Assert.Single(s["hooks"]!["Stop"]!.AsArray());
        Assert.Single(s["hooks"]!["PreCompact"]!.AsArray());
        Assert.EndsWith("conversaciones' estado", (string?)s["statusLine"]!["command"]);
        Assert.Contains("mío.js' && echo <ok>", File.ReadAllText(Settings));
    }

    [Fact]
    public void Instalar_dos_veces_deja_lo_mismo()
    {
        File.WriteAllText(Settings, Ajena);
        Integracion.Instalar(Bin);
        var una = File.ReadAllText(Settings);

        Integracion.Instalar(Bin);

        Assert.Equal(una, File.ReadAllText(Settings));
    }

    [Theory]
    [InlineData(Ajena)]
    [InlineData("""{"statusLine":{"type":"command","command":"bash -c 'echo \"hola\"'","padding":2},"model":"opus"}""")]
    [InlineData("{}")]
    public void Quitar_devuelve_la_configuracion_original(string original)
    {
        File.WriteAllText(Settings, original);
        Integracion.Instalar(Bin);
        Integracion.Quitar();

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(original), Leer()));
        Assert.False(Registrada());
    }

    [Fact]
    public void Una_barra_que_ya_estaba_queda_encadenada()
    {
        File.WriteAllText(Settings, """{"statusLine":{"type":"command","command":"mi-barra --x"}}""");

        Integracion.Instalar(Bin);

        Assert.Equal($"'{Bin}' estado --luego 'mi-barra --x'", (string?)Leer()["statusLine"]!["command"]);
    }

    [Fact]
    public void Sin_archivo_previo_lo_crea()
    {
        Integracion.Instalar(Bin);

        Assert.True(Registrada());
    }

    [Fact]
    public void Un_settings_invalido_no_se_toca()
    {
        File.WriteAllText(Settings, "{ // comentario\n");

        Assert.Throws<InvalidDataException>(() => Integracion.Instalar(Bin));

        Assert.Equal("{ // comentario\n", File.ReadAllText(Settings));
    }

    [Fact]
    public void Conserva_permisos_y_enlace_simbolico()
    {
        var real = Path.Combine(Raiz, "real.json");
        File.WriteAllText(real, "{}");
        File.SetUnixFileMode(real, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.CreateSymbolicLink(Settings, real);

        Integracion.Instalar(Bin);

        Assert.NotNull(new FileInfo(Settings).LinkTarget);
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(real));
        Assert.Contains("vigilar", File.ReadAllText(real));
    }

    [Theory]
    [InlineData("mis-conversaciones' estado")]
    [InlineData("'/x/conversaciones' estado --luego sin-comillas")]
    [InlineData("tee /tmp/a | '/x/conversaciones' estado --luego 'a'; otra")]
    public void Una_barra_que_no_es_exactamente_la_nuestra_no_se_toca(string comando)
    {
        var original = new JsonObject { ["statusLine"] = new JsonObject { ["type"] = "command", ["command"] = comando } };
        File.WriteAllText(Settings, original.ToJsonString());

        Integracion.Quitar();

        Assert.True(JsonNode.DeepEquals(original, Leer()));
    }

    [Fact]
    public void Guarda_una_copia_del_original_y_no_la_pisa()
    {
        File.WriteAllText(Settings, Ajena);
        Integracion.Instalar(Bin);
        Integracion.Instalar(Bin);

        Assert.Equal(Ajena, File.ReadAllText(Settings + ".antes-de-hilos"));
    }
}
