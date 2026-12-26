using System;
using System.IO;
using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class GruposTests : Entorno
{
    private const string Otra = "99999999-2222-3333-4444-555555555555", Tercera = "77777777-2222-3333-4444-555555555555";

    private string Charla(string carpeta, string sesion, int haceDias = 0, params string[] lineas)
    {
        var cwd = Carpeta(carpeta);
        var f = Transcript(cwd, sesion, lineas);
        File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-haceDias));
        return cwd;
    }

    private static Grupo[] Leer() => Grupos.Leer(Sesiones.Vivas()).ToArray();

    [Fact]
    public void Cada_carpeta_trae_sus_charlas_guardadas_o_no_de_la_mas_reciente_a_la_mas_vieja()
    {
        var p = Charla("p", Sesion, 5);
        Charla("p", Otra, 1);
        Charla("casa", Tercera);
        Carpetas.Agregar(p);
        Datos.Guardar("Guardada", p, Sesion, "p", null, null, 0);

        var grupos = Leer();

        Assert.Equal(new[] { Casa, p }, grupos.Select(g => g.Carpeta.Ruta));
        Assert.Equal(new[] { Tercera }, grupos[0].Hilos.Select(h => h.Sesion));
        Assert.Equal(new[] { Otra, Sesion }, grupos[1].Hilos.Select(h => h.Sesion));
        Assert.Equal(new[] { null, "Guardada" }, grupos[1].Hilos.Select(h => h.Ficha?.Titulo));
    }

    [Fact]
    public void Las_abiertas_van_primero_y_no_saltan_cuando_escriben()
    {
        var p = Charla("p", Sesion, 9);
        Charla("p", Otra, 1);
        Charla("p", Tercera, 7);
        Carpetas.Agregar(p);
        using var uno = Dormido(null);
        SesionAbierta(Sesion);
        SesionAbierta(Tercera, pid: uno.Id);
        var antes = Leer()[1].Hilos.Select(h => h.Sesion).ToArray();
        File.SetLastWriteTimeUtc(Transcripts.RutaTranscript(p, antes[1])!, DateTime.UtcNow);

        var ahora = Leer()[1].Hilos;

        Assert.Equal(antes, ahora.Select(h => h.Sesion));
        Assert.Equal(new[] { true, true, false }, ahora.Select(h => h.Viva is not null));
        Assert.Equal(Otra, ahora[2].Sesion);
        uno.Kill();
    }

    [Fact]
    public void No_entran_las_archivadas_ni_las_de_otras_carpetas_ni_las_que_no_tienen_mensajes()
    {
        var p = Charla("p", Sesion);
        Charla("suelta", Otra);
        Charla("p", Tercera, 0, $$"""{"type":"user","cwd":"{{Raiz}}/p","isMeta":true}""");
        Carpetas.Agregar(p);
        Datos.Guardar("Archivada", p, Sesion, "p", null, null, 0);
        Datos.Archivar(Datos.Conversaciones().Single().Id, true);

        Assert.All(Leer(), g => Assert.Empty(g.Hilos));
    }

    [Fact]
    public void Una_guardada_se_ve_aunque_su_charla_ya_no_este_en_disco()
    {
        var p = Carpeta("p");
        Carpetas.Agregar(p);
        Datos.Guardar("Sola", p, Sesion, "p", null, null, 0);

        var hilo = Leer()[1].Hilos.Single();
        Assert.Equal("Sola", hilo.Titulo);
        Assert.Equal(DateTime.Today, hilo.Charla.Fecha.Date);
    }

    [Fact]
    public void Una_archivada_no_reaparece_por_tener_otra_copia()
    {
        var p = Charla("p", Sesion);
        Charla("casa", Sesion);
        Carpetas.Agregar(p);
        Datos.Guardar("Archivada", p, Sesion, "p", null, null, 0);
        Datos.Archivar(Datos.Conversaciones().Single().Id, true);

        Assert.All(Leer(), g => Assert.Empty(g.Hilos));
    }

    [Fact]
    public void Una_sin_guardar_muestra_el_nombre_que_tiene_ahora()
    {
        Charla("casa", Sesion);
        SesionAbierta(Sesion, nombre: "Recién renombrada");

        Assert.Equal("Recién renombrada", Leer()[0].Hilos.Single().Titulo);
    }

    [Fact]
    public void Sin_nombre_se_la_reconoce_por_el_ultimo_pedido()
    {
        Charla("casa", Sesion, 0,
            $$"""{"type":"user","cwd":"{{Casa}}"}""", """{"type":"last-prompt","lastPrompt":"arreglá el login"}""");

        var hilo = Leer()[0].Hilos.Single();

        Assert.Equal("arreglá el login", hilo.Titulo);
        Assert.Null(hilo.Charla.Nombre);
    }

    [Fact]
    public void Una_lista_rota_muestra_la_home_y_lo_dice()
    {
        Charla("casa", Sesion);
        Directory.CreateDirectory(Path.GetDirectoryName(Carpetas.Archivo)!);
        File.WriteAllText(Carpetas.Archivo, "[roto");

        var l = Lectura.Hacer("", true);

        Assert.Equal(Casa, Assert.Single(l.Grupos!).Carpeta.Ruta);
        Assert.Single(l.Grupos![0].Hilos);
        Assert.Contains("carpetas.json", l.Problema);
    }

    [Fact]
    public void Tocar_la_lista_de_carpetas_es_una_novedad()
    {
        var antes = Lectura.Hacer("", true).Sello;
        Carpetas.Agregar(Carpeta("p"));

        Assert.NotNull(Lectura.Hacer(antes, false).Grupos);
    }
}
