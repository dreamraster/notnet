using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.VisualBasic;

using NotNet.Common;
using NotNet.CppRuntime;
using NotNet.CSharpRuntime;

namespace NotNet.Net
{
    /// <summary>
    /// RoslynProvider - Provides Roslyn-based code analysis and generation
    /// Replaces the old Reflector-based Provider
    /// </summary>
    public static class RoslynProvider
    {
        private static bool mInitialized = false;
        
        public static void Initialize()
        {
            Initialize("C++", null);
        }

        public static void Initialize(string language, HashSet<string> excludedTypes)
        {
            // Initialize the Roslyn-based language manager with appropriate generators
            excludedTypes = excludedTypes ?? new HashSet<string>();
            
            switch (language.ToUpper())
            {
                case "C++":
                    // Convert excluded type names to Type objects
                    var excludedTypeObjects = new List<Type>();
                    foreach (var typeName in excludedTypes)
                    {
                        try
                        {
                            var type = Type.GetType(typeName);
                            if (type != null)
                            {
                                excludedTypeObjects.Add(type);
                            }
                            else
                            {
                                // Try to find in loaded assemblies
                                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                                {
                                    type = assembly.GetType(typeName);
                                    if (type != null)
                                    {
                                        excludedTypeObjects.Add(type);
                                        break;
                                    }
                                }
                            }
                        }
                        catch
                        {
                            // Type not found, skip it
                        }
                    }
                    
                    LanguageManager.Init(
                        new CppTypeGenerator(excludedTypeObjects.ToArray()),
                        new CppStatementGenerator(),
                        new CppExpressionGenerator(),
                        new CppReferenceGenerator(),
                        new CppNameFixup(),
                        new CppLocalTypeManager(),
                        new CppTypeInfoFactory()
                    );
                    break;
                    
                case "C#":
                    LanguageManager.Init(
                        new CSharpTypeGenerator(),
                        new CSharpStatementGenerator(),
                        new CSharpExpressionGenerator(),
                        new CSharpReferenceGenerator(),
                        new CSharpNameFixup(),
                        new CSharpLocalTypeManager(),
                        new CSharpTypeInfoFactory()
                    );
                    break;
                    
                default:
                    throw new ArgumentException($"Unsupported language: {language}. Supported languages are 'C++' and 'C#'.");
            }
            
            mInitialized = true;
        }
        
        public static bool GenerateCodeFromAssembly(string assemblyPath)
        {
            return GenerateCodeFromAssembly(assemblyPath, "C++", null, null);
        }

        public static bool GenerateCodeFromAssembly(string assemblyPath, string outputFolder)
        {
            return GenerateCodeFromAssembly(assemblyPath, "C++", null, outputFolder);
        }

        public static bool GenerateCodeFromAssembly(string assemblyPath, string language, HashSet<string> excludedTypes)
        {
            return GenerateCodeFromAssembly(assemblyPath, language, excludedTypes, null);
        }

        public static bool GenerateCodeFromAssembly(string assemblyPath, string language, HashSet<string> excludedTypes, string outputFolder)
        {
            try
            {
                // Initialize LanguageManager if not already initialized
                if (!mInitialized || LanguageManager.TypeGenerator == null)
                {
                    Initialize(language, excludedTypes);
                }
                
                // Parse the assembly using Roslyn
                Console.WriteLine("About to parse assembly...");
                var assemblyData = RoslynAssemblyParser.ParseAssembly(assemblyPath);
                Console.WriteLine($"ParseAssembly returned: {(assemblyData != null ? "not null" : "null")}");
                
                if (assemblyData == null)
                {
                    Console.WriteLine("ERROR: Failed to parse assembly");
                    return false;
                }
                
                Console.WriteLine($"AssemblyData created - AssemblyFileName: {assemblyData.AssemblyFileName}, AssemblyName: {assemblyData.AssemblyName}");
                
                // Set output folder if specified
                if (!string.IsNullOrEmpty(outputFolder))
                {
                    assemblyData.OutputFolderName = outputFolder;
                }
                else if (!string.IsNullOrEmpty(assemblyPath))
                {
                    string assemblyDir = Path.GetDirectoryName(Path.GetFullPath(assemblyPath)) ?? ".";
                    if (string.IsNullOrEmpty(assemblyData.OutputFolderName))
                    {
                        assemblyData.OutputFolderName = assemblyDir;
                    }
                }
                
                Console.WriteLine($"  Output folder: {assemblyData.OutputFolderName ?? "(not set)"}");
                
                // Generate code using the language manager
                Console.WriteLine("About to call LanguageManager.GenerateCode...");
                Console.WriteLine($"LanguageManager initialized: {LanguageManager.TypeGenerator != null}");
                GeneratedData generatedData = null;
                try
                {
                    Console.WriteLine("BEFORE calling LanguageManager.GenerateCode");
                    generatedData = LanguageManager.GenerateCode(assemblyData);
                    Console.WriteLine("AFTER calling LanguageManager.GenerateCode - SUCCESS");
                }
                catch (Exception genEx)
                {
                    Console.WriteLine($"ERROR: Exception in LanguageManager.GenerateCode: {genEx.Message}");
                    Console.WriteLine($"ERROR: Exception type: {genEx.GetType().FullName}");
                    Console.WriteLine($"ERROR: Stack: {genEx.StackTrace}");
                    if (genEx.InnerException != null)
                    {
                        Console.WriteLine($"ERROR: Inner: {genEx.InnerException.Message}");
                    }
                    generatedData = new GeneratedData();
                }
                Console.WriteLine($"  GenerateCode returned {generatedData?.Files?.Count ?? 0} files");
                
                // Save the generated code
                SaveGeneratedCode(generatedData);
                
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR in GenerateCodeFromAssembly: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                return false;
            }
        }
        
        public static bool GenerateCodeFromConfigFile(string configFile)
        {
            try
            {
                if (string.IsNullOrEmpty(configFile) || !File.Exists(configFile))
                {
                    Console.WriteLine($"Error: Config file not found: {configFile}");
                    return false;
                }

                Console.WriteLine($"Generating code from config file: {configFile}");

                // Parse the XML configuration file
                var config = ParseConfigFile(configFile);
                if (config == null)
                {
                    Console.WriteLine("Error: Failed to parse configuration file");
                    return false;
                }

                // Load dependencies as metadata references
                var metadataReferences = new List<MetadataReference>();
                foreach (var dependency in config.Dependencies)
                {
                    if (File.Exists(dependency))
                    {
                        try
                        {
                            var metadataRef = MetadataReference.CreateFromFile(dependency);
                            metadataReferences.Add(metadataRef);
                            Console.WriteLine($"  Loaded dependency: {dependency}");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"  Warning: Could not load dependency {dependency}: {ex.Message}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"  Warning: Dependency file not found: {dependency}");
                    }
                }

                // Initialize LanguageManager based on the language in config
                Initialize(config.Language, config.ExcludeTypes);

                // Process each assembly to parse
                bool allSuccess = true;
                foreach (var assemblyPath in config.AssembliesToParse)
                {
                    string fullPath = assemblyPath;
                    if (!Path.IsPathRooted(fullPath))
                    {
                        // If relative path, try relative to config file directory
                        string configDir = Path.GetDirectoryName(configFile);
                        fullPath = Path.Combine(configDir ?? ".", assemblyPath);
                    }

                    if (!File.Exists(fullPath))
                    {
                        Console.WriteLine($"  Error: Assembly not found: {fullPath}");
                        allSuccess = false;
                        continue;
                    }

                    Console.WriteLine($"  Processing assembly: {fullPath}");

                    // Create AssemblyData with configuration
                    var assemblyData = new AssemblyData(fullPath, config.OutputFolder);
                    assemblyData.OutputSourceFolder = config.OutputSourceFolder ?? config.OutputFolder;
                    assemblyData.OutputHeaderFolder = config.OutputHeaderFolder ?? config.OutputFolder;
                    assemblyData.GenerateImplementation = config.GenerateImplementation;
                    assemblyData.Mode = config.OutputMode;
                    assemblyData.MainInclude = config.MainInclude;

                    // Store metadata references for use during parsing
                    // Note: This would need to be passed to the parser in a real implementation
                    
                    // Parse and generate code for this assembly
                    var parsedData = RoslynAssemblyParser.ParseAssembly(fullPath, metadataReferences);
                    if (parsedData == null)
                    {
                        Console.WriteLine($"    Failed to parse assembly: {fullPath}");
                        allSuccess = false;
                        continue;
                    }

                    // Apply configuration to parsed data
                    parsedData.OutputFolderName = config.OutputFolder;
                    parsedData.OutputSourceFolder = config.OutputSourceFolder ?? config.OutputFolder;
                    parsedData.OutputHeaderFolder = config.OutputHeaderFolder ?? config.OutputFolder;
                    parsedData.GenerateImplementation = config.GenerateImplementation;
                    parsedData.Mode = config.OutputMode;
                    parsedData.MainInclude = config.MainInclude;

                    // Generate code
                    var generatedData = LanguageManager.GenerateCode(parsedData);
                    if (generatedData != null)
                    {
                        SaveGeneratedCode(generatedData);
                    }
                }

                Console.WriteLine(allSuccess ? "Configuration processing completed successfully!" : "Configuration processing completed with errors.");
                return allSuccess;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GenerateCodeFromConfigFile: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        private class ConfigData
        {
            public List<string> Dependencies { get; set; } = new List<string>();
            public List<string> AssembliesToParse { get; set; } = new List<string>();
            public string Language { get; set; } = "C++";
            public string OutputFolder { get; set; } = "";
            public string OutputSourceFolder { get; set; }
            public string OutputHeaderFolder { get; set; }
            public bool GenerateImplementation { get; set; } = true;
            public OutputMode OutputMode { get; set; } = OutputMode.ThreeFilesPerAssembly;
            public string MainInclude { get; set; }
            public bool ExcludeDefaultTypes { get; set; } = true;
            public HashSet<string> ExcludeTypes { get; set; } = new HashSet<string>();
        }

        private static ConfigData ParseConfigFile(string configFile)
        {
            try
            {
                var config = new ConfigData();
                var xmlDoc = new XmlDocument();
                xmlDoc.Load(configFile);

                XmlNode topItem = xmlDoc.SelectSingleNode("//TopItem");
                if (topItem == null)
                {
                    Console.WriteLine("Error: Config file must contain a <TopItem> element");
                    return null;
                }

                // Parse dependencies
                XmlNodeList dependencyNodes = topItem.SelectNodes("dependency");
                if (dependencyNodes != null)
                {
                    foreach (XmlNode node in dependencyNodes)
                    {
                        string dependency = node.InnerText?.Trim();
                        if (!string.IsNullOrEmpty(dependency))
                        {
                            config.Dependencies.Add(dependency);
                        }
                    }
                }

                // Parse language
                XmlNode languageNode = topItem.SelectSingleNode("Language");
                if (languageNode != null)
                {
                    config.Language = languageNode.InnerText?.Trim() ?? "C++";
                }

                // Parse output folder
                XmlNode outputFolderNode = topItem.SelectSingleNode("OutputFolder");
                if (outputFolderNode != null)
                {
                    config.OutputFolder = outputFolderNode.InnerText?.Trim() ?? "";
                }

                // Parse output source folder
                XmlNode outputSourceFolderNode = topItem.SelectSingleNode("OutputSourceFolder");
                if (outputSourceFolderNode != null)
                {
                    config.OutputSourceFolder = outputSourceFolderNode.InnerText?.Trim();
                }

                // Parse output header folder
                XmlNode outputHeaderFolderNode = topItem.SelectSingleNode("OutputHeaderFolder");
                if (outputHeaderFolderNode != null)
                {
                    config.OutputHeaderFolder = outputHeaderFolderNode.InnerText?.Trim();
                }

                // Parse generate implementation
                XmlNode generateImplNode = topItem.SelectSingleNode("GenerateImplementation");
                if (generateImplNode != null)
                {
                    if (bool.TryParse(generateImplNode.InnerText?.Trim(), out bool generateImpl))
                    {
                        config.GenerateImplementation = generateImpl;
                    }
                }

                // Parse output mode
                XmlNode outputModeNode = topItem.SelectSingleNode("OutputMode");
                if (outputModeNode != null)
                {
                    string modeStr = outputModeNode.InnerText?.Trim();
                    if (Enum.TryParse<OutputMode>(modeStr, out OutputMode mode))
                    {
                        config.OutputMode = mode;
                    }
                }

                // Parse main include
                XmlNode mainIncludeNode = topItem.SelectSingleNode("MainInclude");
                if (mainIncludeNode != null)
                {
                    config.MainInclude = mainIncludeNode.InnerText?.Trim();
                }

                // Parse exclude default types
                XmlNode excludeDefaultTypesNode = topItem.SelectSingleNode("ExcludeDefaultTypes");
                if (excludeDefaultTypesNode != null)
                {
                    if (bool.TryParse(excludeDefaultTypesNode.InnerText?.Trim(), out bool excludeDefault))
                    {
                        config.ExcludeDefaultTypes = excludeDefault;
                    }
                }

                // Parse exclude types
                XmlNodeList excludeTypeNodes = topItem.SelectNodes("ExcludeType");
                if (excludeTypeNodes != null)
                {
                    foreach (XmlNode node in excludeTypeNodes)
                    {
                        string excludeType = node.InnerText?.Trim();
                        if (!string.IsNullOrEmpty(excludeType))
                        {
                            config.ExcludeTypes.Add(excludeType);
                        }
                    }
                }

                // Parse assemblies to parse
                XmlNodeList assemblyNodes = topItem.SelectNodes("AssemblyToParse");
                if (assemblyNodes != null && assemblyNodes.Count > 0)
                {
                    foreach (XmlNode node in assemblyNodes)
                    {
                        string assemblyPath = node.InnerText?.Trim();
                        if (!string.IsNullOrEmpty(assemblyPath))
                        {
                            config.AssembliesToParse.Add(assemblyPath);
                        }
                    }
                }
                else
                {
                    Console.WriteLine("Warning: No <AssemblyToParse> elements found in config file");
                }

                return config;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing config file: {ex.Message}");
                return null;
            }
        }
        
        private static void SaveGeneratedCode(GeneratedData generatedData)
        {
            Console.WriteLine($"\n=== SaveGeneratedCode called ===");
            Console.WriteLine($"generatedData is null: {generatedData == null}");
            
            // Save the generated code to files
            if (generatedData != null && generatedData.Files != null)
            {
                Console.WriteLine($"SaveGeneratedCode - Files count: {generatedData.Files.Count}");
                
                if (generatedData.Files.Count == 0)
                {
                    Console.WriteLine("WARNING: Files dictionary is empty - no code was generated!");
                    Console.WriteLine("This could mean:");
                    Console.WriteLine("  1. Assembly symbol could not be loaded");
                    Console.WriteLine("  2. No types were found in the assembly");
                    Console.WriteLine("  3. TypeGenerator type check failed");
                    Console.WriteLine("  4. An exception occurred during code generation");
                }
                
                foreach (var file in generatedData.Files)
                {
                    try
                    {
                        string content = file.Value ?? string.Empty;
                        Console.WriteLine($"  - {file.Key}: {content.Length} characters");
                        
                        // Write to disk if a valid path is provided
                        if (!string.IsNullOrEmpty(file.Key))
                        {
                            string directory = Path.GetDirectoryName(file.Key);
                            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                            {
                                Directory.CreateDirectory(directory);
                            }
                            File.WriteAllText(file.Key, content);
                            Console.WriteLine($"    Saved to: {file.Key}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    Error saving {file.Key}: {ex.Message}");
                    }
                }
            }
            else
            {
                Console.WriteLine("[DEBUG SaveGeneratedCode] generatedData or Files is null!");
            }
        }
    }
}