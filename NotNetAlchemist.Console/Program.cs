using System;
using System.IO;
using NotNet.Net;

namespace NotNetAlchemist.Console
{
    /// <summary>
    /// Command-line tool to convert .NET assemblies to C++ or C# code
    /// </summary>
    class Program
    {
        static int Main(string[] args)
        {
            System.Console.WriteLine("NotNetAlchemist - .NET Assembly to C++/C# Converter");
            System.Console.WriteLine("================================================");
            System.Console.WriteLine();

            if (args.Length == 0)
            {
                ShowUsage();
                return 1;
            }

            try
            {
                string command = args[0].ToLower();

                switch (command)
                {
                    case "convert":
                    case "-convert":
                    case "--convert":
                        if (args.Length < 2)
                        {
                            System.Console.WriteLine("Error: Assembly path or config file required");
                            ShowUsage();
                            return 1;
                        }
                        return ConvertAssembly(args[1], args.Length > 2 ? args[2] : null);

                    case "config":
                    case "-config":
                    case "--config":
                        if (args.Length < 2)
                        {
                            System.Console.WriteLine("Error: Config file path required");
                            ShowUsage();
                            return 1;
                        }
                        return ConvertFromConfig(args[1]);

                    case "help":
                    case "-h":
                    case "--help":
                    case "/?":
                        ShowUsage();
                        return 0;

                    default:
                        // If first argument is a file path, try to process it
                        if (File.Exists(args[0]))
                        {
                            string ext = Path.GetExtension(args[0]).ToLower();
                            if (ext == ".xml" || ext == ".config")
                            {
                                return ConvertFromConfig(args[0]);
                            }
                            else if (ext == ".dll" || ext == ".exe")
                            {
                                return ConvertAssembly(args[0], args.Length > 1 ? args[1] : null);
                            }
                        }

                        System.Console.WriteLine($"Error: Unknown command '{args[0]}'");
                        ShowUsage();
                        return 1;
                }
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Error: {ex.Message}");
                if (ex.InnerException != null)
                {
                    System.Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                System.Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return 1;
            }
        }

        static int ConvertAssembly(string assemblyPath, string? outputFolder)
        {
            if (!File.Exists(assemblyPath))
            {
                System.Console.WriteLine($"Error: Assembly file not found: {assemblyPath}");
                return 1;
            }

            System.Console.WriteLine($"Converting assembly: {assemblyPath}");
            if (!string.IsNullOrEmpty(outputFolder))
            {
                System.Console.WriteLine($"Output folder: {outputFolder}");
            }

            try
            {
                // Initialize RoslynProvider
                // Note: This currently requires LanguageManager to be initialized first
                // For now, we'll use the direct method
                bool result = RoslynProvider.GenerateCodeFromAssembly(assemblyPath, outputFolder ?? "");

                if (result)
                {
                    System.Console.WriteLine("Conversion completed successfully!");
                    return 0;
                }
                else
                {
                    System.Console.WriteLine("Conversion failed. Check error messages above.");
                    return 1;
                }
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Error during conversion: {ex.Message}");
                return 1;
            }
        }

        static int ConvertFromConfig(string configFile)
        {
            if (!File.Exists(configFile))
            {
                System.Console.WriteLine($"Error: Config file not found: {configFile}");
                return 1;
            }

            System.Console.WriteLine($"Processing config file: {configFile}");

            try
            {
                bool result = RoslynProvider.GenerateCodeFromConfigFile(configFile);

                if (result)
                {
                    System.Console.WriteLine("Conversion completed successfully!");
                    return 0;
                }
                else
                {
                    System.Console.WriteLine("Conversion failed. Check error messages above.");
                    return 1;
                }
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Error during conversion: {ex.Message}");
                return 1;
            }
        }

        static void ShowUsage()
        {
            System.Console.WriteLine("Usage:");
            System.Console.WriteLine("  NotNetAlchemist.Console convert <assembly.dll|assembly.exe> [output_folder]");
            System.Console.WriteLine("  NotNetAlchemist.Console config <config.xml>");
            System.Console.WriteLine("  NotNetAlchemist.Console <assembly.dll|config.xml>  (auto-detect)");
            System.Console.WriteLine();
            System.Console.WriteLine("Examples:");
            System.Console.WriteLine("  NotNetAlchemist.Console convert MyAssembly.dll");
            System.Console.WriteLine("  NotNetAlchemist.Console convert MyAssembly.dll output");
            System.Console.WriteLine("  NotNetAlchemist.Console config decompile.xml");
            System.Console.WriteLine();
            System.Console.WriteLine("Config File Format:");
            System.Console.WriteLine("  Create an XML file with the following structure:");
            System.Console.WriteLine();
            System.Console.WriteLine("  <TopItem>");
            System.Console.WriteLine("    <dependency>path\\to\\dependency.dll</dependency>");
            System.Console.WriteLine("    <Language>C++</Language>  <!-- or C# -->");
            System.Console.WriteLine("    <OutputFolder>output</OutputFolder>");
            System.Console.WriteLine("    <AssemblyToParse>path\\to\\assembly.dll</AssemblyToParse>");
            System.Console.WriteLine("    <ExcludeDefaultTypes>True</ExcludeDefaultTypes>");
            System.Console.WriteLine("    <ExcludeType>System.Object</ExcludeType>");
            System.Console.WriteLine("  </TopItem>");
            System.Console.WriteLine();
        }
    }
}
