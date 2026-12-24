using System;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Conversaciones.Nucleo;

/// <summary>Un solo panel por usuario: el segundo avisa al primero y no arranca.</summary>
public sealed class Instancia : IDisposable
{
    private readonly FileStream _cerrojo;
    private readonly Socket _escucha;

    public static string Ruta => Path.Combine(
        Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") is { Length: > 0 } d ? d : Path.GetDirectoryName(Datos.Ruta)!,
        "hilos-de-claudio.sock");

    private Instancia(FileStream cerrojo, Socket escucha) => (_cerrojo, _escucha) = (cerrojo, escucha);

    public static Instancia? Tomar(Action alMostrar)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        if (Cerrojo() is not { } cerrojo)
        {
            Avisar();
            return null;
        }
        File.Delete(Ruta);
        var escucha = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        escucha.Bind(new UnixDomainSocketEndPoint(Ruta));
        escucha.Listen();
        _ = Atender(escucha, alMostrar);
        return new Instancia(cerrojo, escucha);
    }

    private static FileStream? Cerrojo()
    {
        try { return new FileStream(Ruta + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { return null; }
    }

    private static void Avisar()
    {
        using var s = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try { s.Connect(new UnixDomainSocketEndPoint(Ruta)); }
        catch (SocketException ex) { Console.Error.WriteLine("El otro panel no responde: " + ex.Message); }
    }

    private static async Task Atender(Socket escucha, Action alMostrar)
    {
        try
        {
            while (true)
            {
                using var _ = await escucha.AcceptAsync();
                alMostrar();
            }
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException) { }
    }

    public void Dispose()
    {
        _escucha.Dispose();
        File.Delete(Ruta);
        _cerrojo.Dispose();
    }
}
