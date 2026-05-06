using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace umf3;

internal static class Program
{
    private static void Main(string[] args)
    {
        string inputPath = args.Length > 0
            ? args[0]
            : "input.json";

        try
        {
            InputData input = JsonInputReader.Read(inputPath);

            var problem = AnalyticalProblemFactory.Create(input.AnalyticFunction);

            Console.WriteLine("Данные входного файла успешно загружены.");
            Console.WriteLine($"Аналитческая функция: {input.AnalyticFunction}");
            Console.WriteLine($"Частота (Omega): {input.Omega}");
            Console.WriteLine($"Число подобластей: {input.Subdomains.Count}");

            for (int i = 0; i < input.Subdomains.Count; i++)
            {
                SubdomainInput subdomain = input.Subdomains[i];

                Console.WriteLine();
                Console.WriteLine($"Подобласть #{i}");
                Console.WriteLine($"x = {subdomain.XInterval}");
                Console.WriteLine($"y = {subdomain.YInterval}");
                Console.WriteLine($"z = {subdomain.ZInterval}");
                Console.WriteLine($"Отрезки = [{subdomain.Nx}, {subdomain.Ny}, {subdomain.Nz}]");
                Console.WriteLine($"q = [{subdomain.Qx}, {subdomain.Qy}, {subdomain.Qz}]");
                Console.WriteLine($"lambda = {subdomain.Lambda}");
                Console.WriteLine($"sigma = {subdomain.Sigma}");
                Console.WriteLine($"chi = {subdomain.Chi}");
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("Ошибка ввода:");
            Console.Error.WriteLine(exception.Message);
        }
    }
}