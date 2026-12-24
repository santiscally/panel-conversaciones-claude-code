using System;
using System.IO;
using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class ProgramaTests : Entorno
{
    private static (int Codigo, string Salida, string Error) Correr(string entrada, params string[] args)
    {
        var (antesIn, antesOut, antesErr) = (Console.In, Console.Out, Console.Error);
        using var salida = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Environment.ExitCode = 0;
            Console.SetIn(new StringReader(entrada));
            Console.SetOut(salida);
            Console.SetError(error);
            Programa.Main(args);
            return (Environment.ExitCode, salida.ToString(), error.ToString());
        }
        finally
        {
            Environment.ExitCode = 0;
            Console.SetIn(antesIn);
            Console.SetOut(antesOut);
            Console.SetError(antesErr);
        }
    }

    [Fact]
    public void Estado_y_vigilar_se_encadenan_como_los_llama_Claude()
    {
        Assert.Equal((0, "", ""), Correr(Barra(Sesion, "90", 360000), "estado"));

        var hook = $$"""{"session_id":"{{Sesion}}","hook_event_name":"PostToolUse"}""";
        Assert.Contains("/save", Correr(hook, "vigilar").Salida);
        Assert.Equal((0, "", ""), Correr(hook, "vigilar"));
    }

    [Theory]
    [InlineData("estado")]
    [InlineData("vigilar")]
    public void Una_entrada_rota_nunca_frena_a_Claude(string comando)
    {
        var r = Correr("{roto", comando);

        Assert.Equal(1, r.Codigo);
        Assert.Equal("", r.Salida);
        Assert.StartsWith("Hilos de Claudio:", r.Error);
    }

    [Fact]
    public void La_barra_encadenada_recibe_la_misma_entrada()
    {
        var copia = Path.Combine(Raiz, "copia.json");
        var entrada = Barra(Sesion, "35", 140200);

        var r = Correr(entrada, "estado", "--luego", $"cat > '{copia}'; exit 3");

        Assert.Equal(3, r.Codigo);
        Assert.Equal(entrada, File.ReadAllText(copia));
        Assert.Equal(35, Estados.Leer(Sesion)!.Porcentaje);
    }

    [Fact]
    public void Integrar_y_desintegrar_dejan_todo_como_estaba()
    {
        Assert.Equal(0, Correr("", "--integrar", "/x/conversaciones").Codigo);
        Assert.Contains("vigilar", File.ReadAllText(Path.Combine(DirClaude, "settings.json")));
        Assert.Equal(0, Correr("", "--desintegrar").Codigo);
        Assert.Equal("{}", File.ReadAllText(Path.Combine(DirClaude, "settings.json")).Trim());
    }

    [Fact]
    public void Una_opcion_desconocida_no_abre_el_panel() => Assert.Equal(2, Correr("", "--no-existe").Codigo);

    [Fact]
    public void Integrar_sobre_un_settings_invalido_falla_y_lo_dice()
    {
        File.WriteAllText(Path.Combine(DirClaude, "settings.json"), "[]");

        var r = Correr("", "--integrar", "/x/conversaciones");

        Assert.Equal(1, r.Codigo);
        Assert.Contains("no es un objeto JSON", r.Error);
    }

    [Fact]
    public void Guardar_listar_y_ver_muestran_el_porcentaje_de_Claude()
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion);
        Fijar("CLAUDE_CODE_SESSION_ID", Sesion);
        Estados.Registrar(Barra(Sesion, "35", 140200));

        Assert.Contains("Conversacion agregada", Correr("", "guardar", "Mi charla", "--recap", "R", "--notas", "N").Salida);
        Assert.Contains("35%  Mi charla", Correr("", "--lista").Salida);
        Assert.Contains("35%  ·  140.2k tokens", Correr("", "--sesiones").Salida);

        var ver = Correr("", "--ver", "mi-charla").Salida;
        Assert.Contains("contexto : 35%", ver);
        Assert.Contains("notas    : N", ver);
    }

    [Fact]
    public void El_enlace_solo_abre_lo_que_esta_en_la_base()
    {
        Assert.Equal(1, Correr("", "claudeconv://abrir?id=no-existe").Codigo);
        Assert.Equal(1, Correr("", "claudeconv://abrir?id=$(rm)").Codigo);
    }
}
