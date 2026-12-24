using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class OrganizarTests : Entorno
{
    private const string Otra = "99999999-2222-3333-4444-555555555555";

    private string Nueva(string titulo, string sesion) =>
        Datos.Guardar(titulo, Carpeta("p"), sesion, "p", null, null, 0, "notas").Id;

    private static IEnumerable<string> Titulos(bool archivadas = false) =>
        Datos.Conversaciones(archivadas).Select(c => c.Titulo);

    [Fact]
    public void El_orden_nuevo_queda_guardado()
    {
        var (a, b) = (Nueva("A", Sesion), Nueva("B", Otra));

        Datos.Ordenar([b, a]);

        Assert.Equal(["B", "A"], Titulos());
    }

    [Fact]
    public void Archivar_la_esconde_y_se_puede_devolver()
    {
        var a = Nueva("A", Sesion);

        Datos.Archivar(a, true);
        Assert.Empty(Titulos());
        Assert.Equal(["A"], Titulos(archivadas: true));

        Datos.Archivar(a, false);
        Assert.Equal(["A"], Titulos());
    }

    [Fact]
    public void Quitar_saca_todo_lo_suyo_y_deja_respaldo()
    {
        var a = Nueva("A", Sesion);
        Datos.PonerEtiquetas(a, [Datos.CrearEtiqueta("urgente", "rojo")]);

        Datos.Quitar(a);

        Assert.Empty(Titulos());
        Assert.Equal(0, Datos.Etiquetas().Single().Usos);
        Fijar("CONVERSACIONES_DATOS", Datos.Ruta + ".bak");
        Assert.Equal(["A"], Titulos());
    }

    [Fact]
    public void Las_etiquetas_se_crean_se_ponen_se_cambian_y_se_borran()
    {
        var a = Nueva("A", Sesion);
        var id = Datos.CrearEtiqueta("  cliente ", "verde");
        Datos.PonerEtiquetas(a, [id]);
        Datos.CambiarEtiqueta(id, "Cliente nuevo", "azul");

        Assert.Equal(new Etiqueta(id, "Cliente nuevo", "azul"), Datos.Conversaciones().Single().Etiquetas.Single());
        Assert.Equal(1, Datos.Etiquetas().Single().Usos);

        Datos.BorrarEtiqueta(id);
        Assert.Empty(Datos.Etiquetas());
        Assert.Empty(Datos.Conversaciones().Single().Etiquetas);
    }

    [Theory]
    [InlineData(" ", "necesita un nombre")]
    [InlineData("una etiqueta demasiado larga", "24 caracteres")]
    [InlineData("CLIENTE", "Ya existe")]
    public void Un_nombre_que_no_sirve_se_explica(string nombre, string motivo)
    {
        Datos.Inicializar();
        var otra = Datos.CrearEtiqueta("cliente", "verde");
        var tercera = Datos.CrearEtiqueta("tercera", "verde");

        Assert.Contains(motivo, Assert.Throws<DatoInvalido>(() => Datos.CrearEtiqueta(nombre, "verde")).Message);
        Assert.Contains(motivo, Assert.Throws<DatoInvalido>(() => Datos.CambiarEtiqueta(tercera, nombre, "verde")).Message);
        Assert.Equal([otra, tercera], Datos.Etiquetas().Select(e => e.Etiqueta.Id));
    }
}
