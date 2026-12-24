using System.IO;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class SesionesTests : Entorno
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    [Fact]
    public void Sin_carpeta_de_sesiones_no_hay_ninguna_viva() => Assert.Empty(Sesiones.Vivas());

    [Theory]
    [InlineData("busy", true)]
    [InlineData("idle", false)]
    public void Una_sesion_abierta_dice_si_Claude_trabaja(string estado, bool trabajando)
    {
        SesionAbierta(Sesion, estado, "Mi charla");

        var viva = Sesiones.Vivas()[Sesion];

        Assert.Equal("Mi charla", viva.Nombre);
        Assert.Equal(trabajando, viva.Trabajando);
        Assert.False(viva.Remota);
    }

    [Fact]
    public void Un_proceso_muerto_o_reciclado_no_cuenta()
    {
        SesionAbierta(Sesion, pid: System.Environment.ProcessId, inicio: "1");
        SesionAbierta(Otra, pid: int.MaxValue, inicio: "1");

        Assert.Empty(Sesiones.Vivas());
    }

    [Fact]
    public void Un_archivo_roto_no_tapa_a_los_demas()
    {
        SesionAbierta(Sesion);
        File.WriteAllText(Path.Combine(DirClaude, "sessions", "rota.json"), "{");

        Assert.Single(Sesiones.Vivas());
    }

    [Fact]
    public void Con_puente_figura_como_remota()
    {
        SesionAbierta(Sesion, extra: ",\"bridgeSessionId\":\"abc\"");

        Assert.True(Sesiones.Vivas()[Sesion].Remota);
    }

    [Theory]
    [InlineData("active", true)]
    [InlineData("idle", false)]
    public void Si_mando_el_trabajo_al_fondo_cuenta_el_trabajo(string ritmo, bool trabajando)
    {
        SesionAbierta(Sesion, "idle", extra: ",\"parkedJobId\":\"t1\"");
        var dir = Directory.CreateDirectory(Path.Combine(DirClaude, "jobs", "t1")).FullName;
        File.WriteAllText(Path.Combine(dir, "state.json"), $$"""{"tempo":"{{ritmo}}"}""");

        Assert.Equal(trabajando, Sesiones.Vivas()[Sesion].Trabajando);
    }

    [Fact]
    public void La_terminal_es_la_de_la_charla_y_no_la_del_trabajo_al_fondo()
    {
        using var fondo = Dormido(null);
        SesionAbierta(Sesion, "idle", "Mi charla");
        SesionAbierta(Sesion, "busy", extra: ",\"kind\":\"bg\",\"jobId\":\"t1\"", pid: fondo.Id, archivo: "zz");
        SesionAbierta(Sesion, "busy", extra: ",\"kind\":\"bg\",\"jobId\":\"t1\"", pid: fondo.Id, archivo: "00");

        var viva = Sesiones.Vivas()[Sesion];
        fondo.Kill();

        Assert.Equal(System.Environment.ProcessId, viva.Pid);
    }

    [Fact]
    public void Un_nombre_derivado_no_se_usa()
    {
        SesionAbierta(Sesion, nombre: "ana-4f", origen: "derived");

        Assert.Null(Sesiones.Vivas()[Sesion].Nombre);
    }
}
