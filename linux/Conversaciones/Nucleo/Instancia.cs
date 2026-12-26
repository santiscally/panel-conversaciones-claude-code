using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading;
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

    private const byte PedidoDeCierre = (byte)'C';
    private static readonly TimeSpan EsperaDelPedido = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan EsperaDelCierre = TimeSpan.FromSeconds(5);

    public static Instancia? Tomar(Action alMostrar, Action? alCerrar = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        if (Cerrojo() is not { } cerrojo)
        {
            if (!Avisar()) Console.Error.WriteLine("El otro panel no responde.");
            return null;
        }
        File.Delete(Ruta);
        var escucha = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        escucha.Bind(new UnixDomainSocketEndPoint(Ruta));
        File.SetUnixFileMode(Ruta, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        escucha.Listen();
        _ = Atender(escucha, alMostrar, alCerrar ?? (() => { }));
        return new Instancia(cerrojo, escucha);
    }

    private static FileStream? Cerrojo()
    {
        try { return new FileStream(Ruta + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { return null; }
    }

    /// <summary>Le pide al panel que se cierre y espera. Null si no habia ninguno; falso si sigue abierto.</summary>
    public static bool? Cerrar()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        if (Libre()) return null;
        Avisar(PedidoDeCierre);
        var reloj = Stopwatch.StartNew();
        while (reloj.Elapsed < EsperaDelCierre)
        {
            Thread.Sleep(50);
            if (Libre()) return true;
        }
        return false;
    }

    private static bool Libre()
    {
        using var cerrojo = Cerrojo();
        return cerrojo is not null;
    }

    private static bool Avisar(params byte[] pedido)
    {
        using var s = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            s.Connect(new UnixDomainSocketEndPoint(Ruta));
            if (pedido.Length > 0) s.Send(pedido);
            return true;
        }
        catch (SocketException) { return false; }
    }

    private static async Task<bool> PideCerrar(Socket cliente)
    {
        using var plazo = new CancellationTokenSource(EsperaDelPedido);
        var pedido = new byte[1];
        try { return await cliente.ReceiveAsync(pedido, plazo.Token) == 1 && pedido[0] == PedidoDeCierre; }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException) { return false; }
    }

    private static async Task Atender(Socket escucha, Action alMostrar, Action alCerrar)
    {
        while (true)
        {
            try
            {
                using var cliente = await escucha.AcceptAsync();
                if (await PideCerrar(cliente)) alCerrar();
                else alMostrar();
            }
            catch (ObjectDisposedException) { return; }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.OperationAborted) { return; }
            catch (SocketException) { await Task.Delay(EsperaDelPedido); }
        }
    }

    public void Dispose()
    {
        _escucha.Dispose();
        File.Delete(Ruta);
        _cerrojo.Dispose();
    }
}
