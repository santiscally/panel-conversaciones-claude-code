using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Conversaciones.Nucleo;

namespace Conversaciones;

/// <summary>Con que cuenta de Claude y de GitHub se esta trabajando.</summary>
internal sealed class PanelCuentas : Grid
{
    private const string LogoClaude = "m4.7144 15.9555 4.7174-2.6471.079-.2307-.079-.1275h-.2307l-.7893-.0486-2.6956-.0729-2.3375-.0971-2.2646-.1214-.5707-.1215-.5343-.7042.0546-.3522.4797-.3218.686.0608 1.5179.1032 2.2767.1578 1.6514.0972 2.4468.255h.3886l.0546-.1579-.1336-.0971-.1032-.0972L6.973 9.8356l-2.55-1.6879-1.3356-.9714-.7225-.4918-.3643-.4614-.1578-1.0078.6557-.7225.8803.0607.2246.0607.8925.686 1.9064 1.4754 2.4893 1.8336.3643.3035.1457-.1032.0182-.0728-.164-.2733-1.3539-2.4467-1.445-2.4893-.6435-1.032-.17-.6194c-.0607-.255-.1032-.4674-.1032-.7285L6.287.1335 6.6997 0l.9957.1336.419.3642.6192 1.4147 1.0018 2.2282 1.5543 3.0296.4553.8985.2429.8318.091.255h.1579v-.1457l.1275-1.706.2368-2.0947.2307-2.6957.0789-.7589.3764-.9107.7468-.4918.5828.2793.4797.686-.0668.4433-.2853 1.8517-.5586 2.9021-.3643 1.9429h.2125l.2429-.2429.9835-1.3053 1.6514-2.0643.7286-.8196.85-.9046.5464-.4311h1.0321l.759 1.1293-.34 1.1657-1.0625 1.3478-.8804 1.1414-1.2628 1.7-.7893 1.36.0729.1093.1882-.0183 2.8535-.607 1.5421-.2794 1.8396-.3157.8318.3886.091.3946-.3278.8075-1.967.4857-2.3072.4614-3.4364.8136-.0425.0304.0486.0607 1.5482.1457.6618.0364h1.621l3.0175.2247.7892.522.4736.6376-.079.4857-1.2142.6193-1.6393-.3886-3.825-.9107-1.3113-.3279h-.1822v.1093l1.0929 1.0686 2.0035 1.8092 2.5075 2.3314.1275.5768-.3218.4554-.34-.0486-2.2039-1.6575-.85-.7468-1.9246-1.621h-.1275v.17l.4432.6496 2.3436 3.5214.1214 1.0807-.17.3521-.6071.2125-.6679-.1214-1.3721-1.9246L14.38 17.959l-1.1414-1.9428-.1397.079-.674 7.2552-.3156.3703-.7286.2793-.6071-.4614-.3218-.7468.3218-1.4753.3886-1.9246.3157-1.53.2853-1.9004.17-.6314-.0121-.0425-.1397.0182-1.4328 1.9672-2.1796 2.9446-1.7243 1.8456-.4128.164-.7164-.3704.0667-.6618.4008-.5889 2.386-3.0357 1.4389-1.882.929-1.0868-.0062-.1579h-.0546l-6.3385 4.1164-1.1293.1457-.4857-.4554.0608-.7467.2307-.2429 1.9064-1.3114Z";
    private const string LogoGitHub = "M6.766 11.328c-2.063-.25-3.516-1.734-3.516-3.656 0-.781.281-1.625.75-2.188-.203-.515-.172-1.609.063-2.062.625-.078 1.468.25 1.968.703.594-.187 1.219-.281 1.985-.281.765 0 1.39.094 1.953.265.484-.437 1.344-.765 1.969-.687.218.422.25 1.515.046 2.047.5.593.766 1.39.766 2.203 0 1.922-1.453 3.375-3.547 3.64.531.344.89 1.094.89 1.954v1.625c0 .468.391.734.86.547C13.781 14.359 16 11.53 16 8.03 16 3.61 12.406 0 7.984 0 3.563 0 0 3.61 0 8.031a7.88 7.88 0 0 0 5.172 7.422c.422.156.828-.125.828-.547v-1.25c-.219.094-.5.156-.75.156-1.031 0-1.64-.562-2.078-1.609-.172-.422-.36-.672-.719-.719-.187-.015-.25-.093-.25-.187 0-.188.313-.328.625-.328.453 0 .844.281 1.25.86.313.452.64.655 1.031.655s.641-.14 1-.5c.266-.265.47-.5.657-.656";
    private const string ConSesion = "#86EFAC", SinSesion = "#8A94A6";

    private readonly TextBlock _claude = Estilo.Texto("", 10.5, SinSesion);
    private readonly TextBlock _gitHub = Estilo.Texto("", 10.5, SinSesion);
    private readonly Path _gato = Logo(LogoGitHub, 12, Estilo.Tenue);
    private readonly Button _chipClaude;
    private readonly Button _chipGitHub;

    public PanelCuentas()
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*");
        _chipClaude = Chip("claude", Logo(LogoClaude, 11, "#D97757"), _claude);
        _chipGitHub = Chip("github", _gato, _gitHub);
        _chipGitHub.Margin = new Thickness(12, 0, 0, 0);
        SetColumn(_chipGitHub, 1);
        Children.AddRange([_chipClaude, _chipGitHub]);
    }

    public void Conectar(Action alTocarClaude, Action alTocarGitHub)
    {
        _chipClaude.Click += (_, _) => alTocarClaude();
        _chipGitHub.Click += (_, _) => alTocarGitHub();
    }

    public void Mostrar(CuentaClaude? claude, string? gitHub)
    {
        Poner(_claude, claude?.Nombre, "sin sesión");
        Poner(_gitHub, gitHub, "iniciar sesión");
        _gato.Fill = Estilo.Pincel(gitHub is null ? Estilo.Tenue : "#4FA878");
        ToolTip.SetTip(_chipClaude, claude is null ? "Claude Code no tiene una sesión iniciada"
            : $"Cuenta de Claude Code{(claude.Organizacion is null ? "" : "\n" + claude.Organizacion)}\nEs una sola para todas las conversaciones");
        ToolTip.SetTip(_chipGitHub, gitHub is null ? "No hay ninguna cuenta de GitHub en gh"
            : $"GitHub: {gitHub}\nLa cuenta de gh es de toda la computadora");
    }

    private static void Poner(TextBlock texto, string? cuenta, string siNoHay)
    {
        texto.Text = cuenta ?? siNoHay;
        texto.Foreground = Estilo.Pincel(cuenta is null ? SinSesion : ConSesion);
    }

    private static Button Chip(string nombre, Path logo, TextBlock texto)
    {
        texto.MaxWidth = 170;
        texto.VerticalAlignment = VerticalAlignment.Center;
        return new Button
        {
            Name = nombre,
            Cursor = new Cursor(StandardCursorType.Hand),
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Children = { logo, texto } },
            Template = new FuncControlTemplate<Button>((b, _) => new Border
            {
                Background = Brushes.Transparent,
                Child = new ContentPresenter { [!ContentPresenter.ContentProperty] = b[!ContentControl.ContentProperty] }
            })
        };
    }

    private static Path Logo(string trazo, double medida, string color) => new()
    {
        Data = Geometry.Parse(trazo), Stretch = Stretch.Uniform, Width = medida, Height = medida,
        Fill = Estilo.Pincel(color), VerticalAlignment = VerticalAlignment.Center
    };
}
