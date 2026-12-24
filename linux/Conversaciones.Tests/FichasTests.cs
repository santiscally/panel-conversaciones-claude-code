using System.Linq;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class FichasTests : Entorno
{
    private Ficha Leer() => Fichas.Leer(Sesiones.Vivas()).Single();

    private void Guardar(string? recap = null)
    {
        var cwd = Carpeta("proyecto");
        Transcript(cwd, Sesion, """{"type":"last-prompt","lastPrompt":"arreglá el login"}""");
        Datos.Guardar("Viejo", cwd, Sesion, "proyecto", "main", recap, 0);
    }

    [Fact]
    public void El_nombre_de_la_terminal_manda_y_queda_guardado()
    {
        Guardar();
        SesionAbierta(Sesion, nombre: "Nuevo");

        Assert.Equal("Nuevo", Leer().Titulo);
        Assert.Equal("Nuevo", Datos.Conversaciones().Single().Titulo);
    }

    [Fact]
    public void Cerrada_conserva_el_ultimo_nombre_que_informo_Claude()
    {
        Guardar();
        Estados.Registrar(Barra(Sesion, "10", 1000, extra: ",\"session_name\":\"Renombrada\""));

        Assert.Equal("Renombrada", Leer().Titulo);
    }

    [Fact]
    public void Entre_varios_titulos_automaticos_vale_el_ultimo()
    {
        Guardar();
        Transcript(Carpeta("proyecto"), Sesion, """{"type":"ai-title","aiTitle":"Primero"}""", """{"type":"ai-title","aiTitle":"Segundo"}""");

        Assert.Equal("Segundo", Leer().Titulo);
    }

    [Fact]
    public void Sin_nombre_de_Claude_queda_el_guardado()
    {
        Guardar();

        Assert.Equal("Viejo", Leer().Titulo);
    }

    [Fact]
    public void Sin_recap_muestra_el_ultimo_pedido()
    {
        Guardar();

        Assert.Equal((null, "arreglá el login"), (Leer().Recap, Leer().UltimoPedido));
    }

    [Fact]
    public void Con_recap_no_muestra_el_pedido()
    {
        Guardar("Estamos con el login.");

        Assert.Equal(("Estamos con el login.", null), (Leer().Recap, Leer().UltimoPedido));
    }
}
