using System;
using System.IO;
using ValidadorCargoBot;

class Program
{


    static void Main(string[] args)
    {
        string caminhoArquivo = args.Length > 0 ? args[0] : "teste.txt";
        if (!File.Exists(caminhoArquivo))
        {
            Console.WriteLine($"Erro: Arquivo '{caminhoArquivo}' não encontrado.");
            return;
        }
        Validador.ValidarArquivo(caminhoArquivo);
    }

    


}
