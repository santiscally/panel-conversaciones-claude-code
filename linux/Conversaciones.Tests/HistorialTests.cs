using System;
using System.IO;
using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class HistorialTests : Entorno
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    private static string Nombre(string titulo) => $$"""{"type":"ai-title","aiTitle":"{{titulo}}"}""";

    private string Charla(string carpeta, string sesion, string? titulo, int dias, int relleno = 0)
    {
        var cwd = Carpeta(carpeta);
        var f = Transcript(cwd, sesion, $$"""{"type":"user","cwd":"{{cwd}}"}""",
            titulo is null ? "{}" : Nombre(titulo), new string('x', relleno));
        File.SetLastWriteTime(f, DateTime.Now.AddDays(-dias));
        return cwd;
    }

    [Fact]
    public void Trae_todas_las_del_disco_esten_o_no_en_el_panel()
    {
        var cwd = Charla("p", Sesion, "Del disco", 1);
        Charla("q", Otra, null, 2);
        Datos.Guardar("Del panel", cwd, Sesion, "p", null, null, 0);

        var charlas = Historial.Leer();

        Assert.Equal(["Del panel", "(sin nombre)  99999999"], charlas.Select(c => c.Titulo));
        Assert.Equal([true, false], charlas.Select(c => c.Conv is not null));
        Assert.Equal(cwd, charlas[0].Cwd);
    }

    [Fact]
    public void Una_archivada_tambien_esta_guardada()
    {
        var cwd = Charla("p", Sesion, "A", 1);
        Datos.Archivar(Datos.Guardar("A", cwd, Sesion, "p", null, null, 0).Id, true);

        Assert.True(Historial.Leer().Single().Conv!.Archivada);
    }

    [Fact]
    public void El_tamano_cuenta_los_adjuntos()
    {
        var cwd = Charla("p", Sesion, "A", 1);
        var transcript = Transcripts.RutaTranscript(cwd, Sesion)!;
        var adjuntos = Directory.CreateDirectory(transcript[..^".jsonl".Length]).FullName;
        File.WriteAllText(Path.Combine(adjuntos, "a"), new string('x', 5000));

        Assert.Equal(new FileInfo(transcript).Length + 5000, Historial.Leer().Single().Bytes);
    }

    [Fact]
    public void Lo_que_no_es_una_charla_no_aparece()
    {
        Charla("p", Sesion, "A", 1);
        File.WriteAllText(Path.Combine(DirClaude, "projects", "suelto.jsonl"), "{}");
        File.WriteAllText(Path.Combine(Directory.GetDirectories(Path.Combine(DirClaude, "projects"))[0], "notas.jsonl"), "{}");

        Assert.Single(Historial.Leer());
    }

    [Theory]
    [InlineData("", OrdenHistorial.Fecha, "Nueva,Pesada")]
    [InlineData("", OrdenHistorial.Tamano, "Pesada,Nueva")]
    [InlineData(" pesa ", OrdenHistorial.Fecha, "Pesada")]
    [InlineData("CLIENTES", OrdenHistorial.Fecha, "Nueva")]
    [InlineData("nada", OrdenHistorial.Fecha, "")]
    public void Se_filtra_por_nombre_o_carpeta_y_se_ordena(string filtro, OrdenHistorial orden, string esperadas)
    {
        Charla("clientes", Sesion, "Nueva", 1);
        Charla("p", Otra, "Pesada", 9, 9000);

        Assert.Equal(esperadas, string.Join(",", Historial.Ver(Historial.Leer(), filtro, orden).Select(c => c.Titulo)));
    }

    [Fact]
    public void Con_dos_copias_se_borra_solo_la_elegida()
    {
        var cwd = Charla("p", Sesion, "A", 1);
        Charla("copia", Sesion, "A", 2);
        Datos.Guardar("A", cwd, Sesion, "p", null, null, 0);
        var charlas = Historial.Leer();
        Assert.Equal([true, false], charlas.Select(c => c.Conv is not null));

        Assert.Empty(Borrado.Borrar([charlas[1]]));

        Assert.Equal(charlas[0].Ruta, Historial.Leer().Single().Ruta);
        Assert.Single(Datos.Conversaciones());
    }

    [Fact]
    public void Antes_de_confirmar_se_pone_al_dia()
    {
        var cwd = Charla("p", Sesion, "A", 1);
        var vieja = Historial.Leer();
        Datos.Guardar("A", cwd, Sesion, "p", null, null, 0);
        File.AppendAllText(vieja[0].Ruta!, new string('x', 7000));

        var ahora = Historial.AlDia(vieja).Single();

        Assert.NotNull(ahora.Conv);
        Assert.Equal(vieja[0].Bytes + 7000, ahora.Bytes);
    }

    [Fact]
    public void Un_proyecto_movido_no_obliga_a_leer_todo()
    {
        var dir = Directory.CreateDirectory(Path.Combine(DirClaude, "projects", "-otra-carpeta")).FullName;
        File.WriteAllLines(Path.Combine(dir, Sesion + ".jsonl"),
            Enumerable.Range(0, 5000).Select(i => i == 4999 ? """{"cwd":"/otra/carpeta"}""" : """{"cwd":"/vieja"}"""));

        Assert.Equal("/vieja", Historial.Leer().Single().Cwd);
    }

    [Fact]
    public void Sin_charlas_no_hay_historial() => Assert.Empty(Historial.Leer());
}
