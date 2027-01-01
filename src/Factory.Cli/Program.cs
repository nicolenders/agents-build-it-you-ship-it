using System.ClientModel;
using Azure.Identity;
using Factory.Cli;
using Factory.Core;

try
{
    await new Commands(Commands.FindRoot(Directory.GetCurrentDirectory()), new Terminal(Console.In, Console.Out), new AzureCli()).RunAsync(args);
    return 0;
}
catch (Exception e) when (e is FactoryException or ClientResultException or HttpRequestException or AuthenticationFailedException)
{
    Console.Error.WriteLine($"\nERROR: {e.Message}");
    return 1;
}
