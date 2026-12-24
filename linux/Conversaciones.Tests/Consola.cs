using System;
using System.IO;

namespace Conversaciones.Tests;

internal static class Consola
{
    public static (int Codigo, string Salida, string Error) Correr(string entrada, params string[] args)
    {
        var (antesIn, antesOut, antesErr) = (Console.In, Console.Out, Console.Error);
        using var salida = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Environment.ExitCode = 0;
            Console.SetIn(new StringReader(entrada));
            Console.SetOut(salida);
            Console.SetError(error);
            Programa.Main(args);
            return (Environment.ExitCode, salida.ToString(), error.ToString());
        }
        finally
        {
            Environment.ExitCode = 0;
            Console.SetIn(antesIn);
            Console.SetOut(antesOut);
            Console.SetError(antesErr);
        }
    }
}
