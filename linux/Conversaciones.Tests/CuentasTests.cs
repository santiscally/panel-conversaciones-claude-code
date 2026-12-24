using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Conversaciones.Nucleo;
using Xunit;

namespace Conversaciones.Tests;

public class CuentasTests : Entorno
{
    private void Claude(string json) => File.WriteAllText(Path.Combine(DirClaude, ".claude.json"), json);

    private void GitHub(string yaml) =>
        File.WriteAllText(Path.Combine(Carpeta(Path.Combine("config", "gh")), "hosts.yml"), yaml);

    [Fact]
    public void Dice_la_cuenta_de_Claude()
    {
        Claude("""{"oauthAccount":{"emailAddress":"ana@ejemplo.com","displayName":"Ana","organizationName":"Ejemplo"}}""");

        Assert.Equal(new CuentaClaude("ana@ejemplo.com", "Ejemplo"), Cuentas.Claude());
    }

    [Fact]
    public void Sin_mail_muestra_el_nombre()
    {
        Claude("""{"oauthAccount":{"displayName":"Ana"}}""");

        Assert.Equal("Ana", Cuentas.Claude()!.Nombre);
    }

    [Fact]
    public void Al_cambiar_de_cuenta_se_entera()
    {
        Claude("""{"oauthAccount":{"emailAddress":"ana@ejemplo.com"}}""");
        Assert.Equal("ana@ejemplo.com", Cuentas.Claude()!.Nombre);
        Claude("""{"oauthAccount":{"emailAddress":"beto@ejemplo.com.ar"}}""");
        Assert.Equal("beto@ejemplo.com.ar", Cuentas.Claude()!.Nombre);
        Claude("{ a medio escribir");
        Assert.Equal("beto@ejemplo.com.ar", Cuentas.Claude()!.Nombre);
        Claude("{}");
        Assert.Null(Cuentas.Claude());
        Claude("[1]");
        Assert.Null(Cuentas.Claude());
    }

    [Theory]
    [InlineData("un-valor-mas-largo-que-un-usuario-de-github")]
    [InlineData("ana # secreto")]
    public void Lo_que_no_parece_un_usuario_no_se_muestra(string valor)
    {
        GitHub($"github.com:\n    user: {valor}\n");

        Assert.Null(Cuentas.GitHub());
    }

    [Fact]
    public void Sin_archivos_no_hay_cuentas()
    {
        Assert.Null(Cuentas.Claude());
        Assert.Null(Cuentas.GitHub());
    }

    [Fact]
    public void Dice_el_usuario_activo_de_GitHub()
    {
        GitHub("""
            empresa.ghe.com:
                user: otra
            github.com:
                users:
                    ana:
                        oauth_token: secreto
                    beto:
                git_protocol: https
                user: beto
            """);

        Assert.Equal("beto", Cuentas.GitHub());
    }

    [Fact]
    public void Solo_vale_github_com()
    {
        GitHub("empresa.ghe.com:\n    user: otra\n");

        Assert.Null(Cuentas.GitHub());
    }
}

public class PanelCuentasTests : EntornoGrafico
{
    private static Button Chip(VentanaPanel v, string nombre) =>
        v.FindControl<PanelCuentas>("cuentas")!.GetLogicalDescendants().OfType<Button>().Single(b => b.Name == nombre);

    [Fact]
    public Task Se_ven_las_dos_cuentas()
    {
        File.WriteAllText(Path.Combine(DirClaude, ".claude.json"), """{"oauthAccount":{"emailAddress":"ana@ejemplo.com"}}""");
        File.WriteAllText(Path.Combine(Carpeta(Path.Combine("config", "gh")), "hosts.yml"), "github.com:\n    user: ana-gh\n");
        return EnPanel(v =>
        {
            Assert.Contains("ana@ejemplo.com", Textos(v));
            Assert.Contains("ana-gh", Textos(v));
        });
    }

    [Theory]
    [InlineData("claude", "claude auth login")]
    [InlineData("github", "gh auth login")]
    public Task Cambiar_de_cuenta_avisa_y_abre_el_login(string chip, string comando)
    {
        var salida = TerminalFalsa();
        return EnPanel(v =>
        {
            Assert.Contains("sin sesión", Textos(v));
            Tocar(Chip(v, chip));
            Hasta(() => v.OwnedWindows.Any());
            Assert.False(File.Exists(salida));
            Tocar(v.OwnedWindows.Single().GetLogicalDescendants().OfType<Button>().Single(b => Equals(b.Content, "Abrir el login")));
            Assert.Contains(comando, Esperar(salida));
        });
    }

    [Fact]
    public Task La_ayuda_explica_todo_lo_que_hay_en_el_panel()
    {
        return EnPanel(v =>
        {
            Tocar(v, "btnAyuda");
            Hasta(() => v.OwnedWindows.OfType<DialogoAyuda>().Any());
            var textos = Textos(v.OwnedWindows.Single());
            Assert.All(new[] { "Remote Control", "Etiquetas", "Archivar", "Historial", "Chat nuevo", "Tu cuenta" },
                t => Assert.Contains(textos, x => x.StartsWith(t)));
            Tocar(v.OwnedWindows.Single().GetLogicalDescendants().OfType<Button>().Single(b => Equals(b.Content, "Entendido")));
            Hasta(() => !v.OwnedWindows.Any());
        });
    }
}
