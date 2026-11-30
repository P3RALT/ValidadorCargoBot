using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.IO;

namespace ValidadorCargoBot;

public class Validador
{  
        // Regex equivalentes aos AFDs modelados no JFLAP
    static readonly Regex RegexInteiro = new Regex(@"^[1-9][0-9]*$", RegexOptions.Compiled);
    static readonly Regex RegexIdentificador = new Regex(@"^[A-Z][A-Z0-9_]*$", RegexOptions.Compiled);
    static readonly HashSet<string> DirecoesValidas = new HashSet<string> { "NORTE", "SUL", "LESTE", "OESTE" };
    public static void ValidarArquivo(string caminho)
        {
            string[] linhas = File.ReadAllLines(caminho);
            List<(int numeroLinha, string conteudo)> linhasValidas = new List<(int, string)>();

            //  Filtrar linhas vazias preservando a numeração original
            for (int i = 0; i < linhas.Length; i++) {
            string linhaLimpa = linhas[i].Trim();

                if (!string.IsNullOrEmpty(linhaLimpa))
                { linhasValidas.Add((i + 1, linhaLimpa)); }
            }

            if (linhasValidas.Count == 0)
            {   Console.WriteLine("Erro: O arquivo está vazio.");
                return;
            }

            // Delimitadores globais
            if (linhasValidas[0].conteudo != "INICIO")
            {   Console.WriteLine($"Erro na linha {linhasValidas[0].numeroLinha}: O programa deve iniciar com 'INICIO'.");
                return;
            }

            if (linhasValidas[linhasValidas.Count - 1].conteudo != "FIM")
            {   Console.WriteLine($"Erro na linha {linhasValidas[linhasValidas.Count - 1].numeroLinha}: O programa deve terminar com 'FIM'.");
                return;
            }

            Stack<int> pilhaRepeticao = new Stack<int>();
            Stack<bool> acaoNoBlocoAtual = new Stack<bool>();
            bool possuiAcaoGeral = false;

            // 3. Analisar cada comando entre INICIO e FIM
            for (int i = 1; i < linhasValidas.Count - 1; i++)
            {
                int numLinha = linhasValidas[i].numeroLinha;
                string linha = linhasValidas[i].conteudo;
                string[] partes = Regex.Split(linha, @"\s+");
                string comando = partes[0];

                if (comando == "INICIO" || comando == "FIM")
                {   Console.WriteLine($"Erro na linha {numLinha}: Delimitador '{comando}' posicionado incorretamente.");
                    return;
                }

                switch (comando)
                {
                    case "MOVER":
                        if (partes.Length != 3)
                        {   Console.WriteLine($"Erro na linha {numLinha}: MOVER exige 2 argumentos (direção e distância).");
                            return; }

                        if (!DirecoesValidas.Contains(partes[1]))
                        {   Console.WriteLine($"Erro na linha {numLinha}: Direção inválida '{partes[1]}'. Use NORTE, SUL, LESTE ou OESTE.");
                            return;}

                        if (!RegexInteiro.IsMatch(partes[2]))
                        {   Console.WriteLine($"Erro na linha {numLinha}: Distância '{partes[2]}' fora do padrão de inteiros positivos.");
                            return; }

                        RegistrarAcao(ref possuiAcaoGeral, acaoNoBlocoAtual);
                        break;

                    case "COLETAR":
                        if (partes.Length != 2)
                        {   Console.WriteLine($"Erro na linha {numLinha}: COLETAR exige 1 argumento (identificador da carga).");
                            return;
                        }
                        if (!RegexIdentificador.IsMatch(partes[1]))
                        {   Console.WriteLine($"Erro na linha {numLinha}: Identificador '{partes[1]}' fora do padrão permitido.");
                            return; }

                        RegistrarAcao(ref possuiAcaoGeral, acaoNoBlocoAtual);
                        break;

                    case "DEPOSITAR":
                        if (partes.Length != 2)
                        {   Console.WriteLine($"Erro na linha {numLinha}: DEPOSITAR exige 1 argumento (identificador do setor).");
                            return;}

                        if (!RegexIdentificador.IsMatch(partes[1]))
                        {   Console.WriteLine($"Erro na linha {numLinha}: Identificador '{partes[1]}' fora do padrão permitido.");
                            return;}
                            
                        RegistrarAcao(ref possuiAcaoGeral, acaoNoBlocoAtual);
                        break;

                    case "AGUARDAR":
                        if (partes.Length != 2)
                        {   Console.WriteLine($"Erro na linha {numLinha}: AGUARDAR exige 1 argumento (tempo em segundos).");
                            return;}

                        if (!RegexInteiro.IsMatch(partes[1]))
                        {   Console.WriteLine($"Erro na linha {numLinha}: Tempo '{partes[1]}' fora do padrão de inteiros positivos.");
                            return; }
                        RegistrarAcao(ref possuiAcaoGeral, acaoNoBlocoAtual);
                        break;

                    case "REPETIR":
                        if (partes.Length != 2)
                        {   Console.WriteLine($"Erro na linha {numLinha}: REPETIR exige 1 argumento (quantidade de repetições).");
                            return;}

                        if (!RegexInteiro.IsMatch(partes[1]))
                        {   Console.WriteLine($"Erro na linha {numLinha}: Argumento de REPETIR '{partes[1]}' deve ser um inteiro positivo.");
                            return; }

                        pilhaRepeticao.Push(numLinha);
                        acaoNoBlocoAtual.Push(false); // bloco novo, ainda sem ações
                        break;

                    case "FIMREP":
                        if (partes.Length != 1)
                        {  Console.WriteLine($"Erro na linha {numLinha}: FIMREP não aceita argumentos.");
                            return; }

                        if (pilhaRepeticao.Count == 0)
                        {  Console.WriteLine($"Erro na linha {numLinha}: Fechamento de repetição 'FIMREP' sem abertura correspondente.");
                            return; }

                        bool teveAcaoNoBloco = acaoNoBlocoAtual.Pop();
                        int linhaAbertura = pilhaRepeticao.Pop();

                        if (!teveAcaoNoBloco)
                        {  Console.WriteLine($"Erro na linha {numLinha}: O bloco de repetição aberto na linha {linhaAbertura} não possui nenhuma ação.");
                            return; }
                        break;

                    default:
                        Console.WriteLine($"Erro na linha {numLinha}: Comando desconhecido '{comando}'.");
                        return;
                }
            }

            // 4. Verificações finais
            if (pilhaRepeticao.Count > 0)
            {  Console.WriteLine($"Erro: Bloco de repetição aberto na linha {pilhaRepeticao.Peek()} não foi encerrado.");
                return; }

            if (!possuiAcaoGeral)
            {  Console.WriteLine("Erro: O programa deve possuir pelo menos uma ação válida.");
                return; }

            Console.WriteLine("Arquivo valido: todos os comandos respeitam as regras.");
        }
        static void RegistrarAcao(ref bool possuiAcaoGeral, Stack<bool> acaoNoBlocoAtual)
            {
                possuiAcaoGeral = true;
                if (acaoNoBlocoAtual.Count > 0)
                {
                    // Marca o bloco do topo da pilha como tendo ao menos uma ação
                    acaoNoBlocoAtual.Pop();
                    acaoNoBlocoAtual.Push(true);
                }
            }
}
