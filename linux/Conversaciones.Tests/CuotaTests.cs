using System;
using System.IO;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class CuotaTests : Entorno
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";
    private static readonly long Luego = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds();

    private static void Informar(string sesion, double diario, double semanal) =>
        Estados.Registrar(Barra(sesion, "10", 1000, extra: Limites(diario, Luego, semanal, Luego + 9000)));

    [Fact]
    public void Sin_datos_no_hay_cuota() => Assert.Null(Cuota.Leer());

    [Fact]
    public void Guarda_lo_que_informa_Claude()
    {
        Informar(Sesion, 7.5, 30);

        var c = Cuota.Leer()!;

        Assert.Equal((7.5, Luego), (c.Diaria!.Porcentaje, c.Diaria.Renueva));
        Assert.Equal((30, Luego + 9000), (c.Semanal!.Porcentaje, c.Semanal.Renueva));
    }

    [Fact]
    public void Una_charla_quieta_no_pisa_el_dato_mas_nuevo_de_otra()
    {
        Informar(Sesion, 7, 30);
        Informar(Otra, 12, 31);
        Informar(Sesion, 7, 30);

        Assert.Equal(12, Cuota.Leer()!.Diaria!.Porcentaje);
    }

    [Fact]
    public void Un_estado_sin_cuota_conserva_la_anterior()
    {
        Informar(Sesion, 7, 30);
        Estados.Registrar(Barra(Sesion, "11", 1100));
        Informar(Otra, 12, 31);
        Informar(Sesion, 7, 30);

        Assert.Equal(12, Cuota.Leer()!.Diaria!.Porcentaje);
    }

    [Fact]
    public void Si_informa_una_sola_ventana_la_otra_queda()
    {
        Informar(Sesion, 7, 30);
        Estados.Registrar(Barra(Sesion, "10", 1000,
            extra: ",\"rate_limits\":{\"five_hour\":{\"used_percentage\":9,\"resets_at\":" + Luego + "} }"));

        Assert.Equal((9, 30), (Cuota.Leer()!.Diaria!.Porcentaje, Cuota.Leer()!.Semanal!.Porcentaje));
    }

    [Fact]
    public void Pasada_la_hora_de_renovacion_el_dato_ya_no_vale()
    {
        var v = new VentanaCuota(80, Luego);

        Assert.True(v.Vigente(DateTimeOffset.FromUnixTimeSeconds(Luego - 1)));
        Assert.False(v.Vigente(DateTimeOffset.FromUnixTimeSeconds(Luego)));
    }

    [Fact]
    public void Un_archivo_roto_es_como_no_tener_dato()
    {
        Informar(Sesion, 7, 30);
        File.WriteAllText(Path.Combine(Estados.Dir, "cuota.json"), "{");

        Assert.Null(Cuota.Leer());
    }
}
