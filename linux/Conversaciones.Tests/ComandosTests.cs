using System;
using System.Linq;
using System.Threading;
using Conversaciones.Nucleo;
using Xunit;
using static Conversaciones.Tests.Consola;

namespace Conversaciones.Tests;

public class ComandosTests : Entorno
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    private string Guardada(string titulo, string sesion = Sesion)
    {
        var cwd = Carpeta("p");
        Transcript(cwd, sesion);
        return Datos.Guardar(titulo, cwd, sesion, "p", null, null, 0).Id;
    }

    [Fact]
    public void Borrar_sin_id_muestra_las_que_hay()
    {
        var id = Guardada("Charla");

        var r = Correr("", "borrar");

        Assert.Contains(id, r.Salida);
        Assert.Contains("Charla", r.Salida);
        Assert.Single(Datos.Conversaciones());
    }

    [Theory]
    [InlineData("BORRAR\n", 0, 0)]
    [InlineData("si\n", 1, 0)]
    [InlineData("", 1, 1)]
    public void Borrar_pide_escribir_la_palabra(string respuesta, int quedan, int codigo)
    {
        var r = Correr(respuesta, "borrar", Guardada("Charla"));

        Assert.Equal(codigo, r.Codigo);
        Assert.Contains(Sesion + ".jsonl", r.Salida);
        Assert.Equal(quedan, Datos.Conversaciones().Count);
        Assert.Equal(quedan, Transcripts.Todos().Count());
    }

    [Theory]
    [InlineData("-y", 0)]
    [InlineData("--simular", 1)]
    public void Borrar_se_puede_simular_o_confirmar_de_antemano(string opcion, int quedan)
    {
        Correr("", "borrar", Guardada("Charla"), opcion);

        Assert.Equal(quedan, Datos.Conversaciones().Count);
    }

    [Fact]
    public void Borrar_una_abierta_o_que_no_existe_dice_por_que_no()
    {
        var id = Guardada("Charla");
        SesionAbierta(Sesion);

        Assert.Contains("abierta", Correr("", "borrar", id, "-y").Error);
        var r = Correr("", "borrar", "no-existe", "-y");
        Assert.Contains("no-existe", r.Error);
        Assert.Equal(1, r.Codigo);
        Assert.Single(Datos.Conversaciones());
    }

    [Fact]
    public void Remoto_abre_la_unica_que_coincide()
    {
        Guardada("Migración del login");
        Guardada("Otra", Otra);
        var salida = TerminalFalsa();

        Assert.Contains("Migración", Correr("", "remoto", "LOGIN").Salida);

        Assert.Contains($"--resume {Sesion} --remote-control", Esperar(salida));
    }

    [Fact]
    public void Remoto_con_varias_no_elige()
    {
        Guardada("Login web");
        Guardada("Login celular", Otra);
        SesionAbierta(Otra, extra: ",\"bridgeSessionId\":\"x\"");

        var r = Correr("", "remoto", "login");

        Assert.Contains("[cerrada] Login web", r.Salida);
        Assert.Contains("[REMOTO ] Login celular", r.Salida);
    }

    [Theory]
    [InlineData("", "/remote-control")]
    [InlineData(",\"bridgeSessionId\":\"x\"", "ya está en remoto")]
    public void Remoto_no_abre_dos_veces_la_misma(string extra, string dice)
    {
        Guardada("Charla");
        SesionAbierta(Sesion, extra: extra);

        Assert.Contains(dice, Correr("", "remoto", "charla").Salida);
    }

    [Fact]
    public void Remoto_simulado_solo_muestra_el_comando()
    {
        Guardada("Charla");

        Assert.Contains("--remote-control 'Charla'", Correr("", "remoto", "charla", "--simular").Salida);
        Assert.Contains("No encontré", Correr("", "remoto", "nada").Salida);
        Assert.Contains("[cerrada] Charla", Correr("", "remoto").Salida);
    }

    [Fact]
    public void Cerrar_le_avisa_al_panel()
    {
        Assert.Contains("No hay ningún panel", Correr("", "cerrar").Salida);

        using var mostrado = new ManualResetEventSlim();
        Instancia? panel = null;
        panel = Instancia.Tomar(mostrado.Set, () => panel!.Dispose());

        Assert.Contains("cerré", Correr("", "cerrar").Salida);

        Assert.False(mostrado.IsSet);
        using var otro = Instancia.Tomar(() => { });
        Assert.NotNull(otro);
    }

    [Fact]
    public void Si_el_panel_no_se_cierra_no_dice_que_si()
    {
        using var colgado = Instancia.Tomar(() => { }, () => { });

        var r = Correr("", "cerrar");

        Assert.Equal(1, r.Codigo);
        Assert.Contains("no se cerró", r.Error);
    }

    [Theory]
    [InlineData("borrar", "--dry-run")]
    [InlineData("borrar", "--simula")]
    [InlineData("remoto", "-y")]
    public void Una_opcion_desconocida_no_hace_nada(string comando, string opcion)
    {
        var id = Guardada("Charla");
        var salida = TerminalFalsa();

        var r = Correr("", comando == "borrar" ? [comando, id, opcion, "-y"] : [comando, "charla", opcion]);

        Assert.Equal(1, r.Codigo);
        Assert.Contains(opcion, r.Error);
        Assert.Single(Datos.Conversaciones());
        Assert.False(System.IO.File.Exists(salida));
    }

    [Fact]
    public void Remoto_avisa_si_la_carpeta_ya_no_existe()
    {
        Guardada("Charla");
        System.IO.Directory.Delete(System.IO.Path.Combine(Raiz, "p"));
        TerminalFalsa();

        var r = Correr("", "remoto", "charla");

        Assert.Equal(1, r.Codigo);
        Assert.Contains("ya no existe", r.Error);
    }

    [Fact]
    public void Mirar_no_cambia_los_titulos_guardados()
    {
        Guardada("Viejo");
        SesionAbierta(Sesion, nombre: "Nuevo", origen: "user");

        Assert.Contains("Nuevo", Correr("", "remoto").Salida);
        Assert.Equal("Viejo", Datos.Conversaciones().Single().Titulo);
    }

    [Fact]
    public void Una_base_rota_se_explica_sin_volcar_el_error()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Datos.Ruta)!);
        System.IO.File.WriteAllText(Datos.Ruta, new string('x', 4096));

        var r = Correr("", "borrar");

        Assert.Equal(1, r.Codigo);
        Assert.DoesNotContain("   at ", r.Error);
    }
}
