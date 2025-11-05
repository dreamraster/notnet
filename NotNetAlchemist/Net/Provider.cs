/*
    NotNet - Copyright (c) 2007 Olivier Nallet & (c) 2010-2025 dreamraster

    Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"),
    to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense,
    and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

    The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
    DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE
    OR OTHER DEALINGS IN THE SOFTWARE.
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Xml;

using Microsoft.CodeAnalysis;

// TODO: Reflector API has been replaced with Roslyn - these using statements are commented out
// using Reflector;
// using Reflector.CodeModel;
// using Reflector.CodeModel.Memory;

using NotNet.Common;
using NotNet.Net;
using NotNet.CppRuntime;
using NotNet.CSharpRuntime;

namespace NotNet.Net
{
    public class Provider
    {
        public static void Initialize()
        {
            // TODO: Reflector API replaced with Roslyn - this method needs to be reimplemented
            // For now, stub out to allow compilation
            throw new NotImplementedException("Provider.Initialize() has been replaced with RoslynProvider. Please use RoslynProvider instead.");
        }

        public static void Initialize(IServiceProvider serviceProvider)
        {
            // TODO: Reflector API replaced with Roslyn - this method needs to be reimplemented
            // For now, stub out to allow compilation
            throw new NotImplementedException("Provider.Initialize() has been replaced with RoslynProvider. Please use RoslynProvider instead.");
        }

        public static bool GenerateCodeFromConfigFile(string fileName)
        {
            string location1 = typeof(AppDomain).Assembly.Location;
            string location2 = typeof(Uri).Assembly.Location;

            IList<AssemblyData> assemblies = new List<AssemblyData>();
            List<string> dependencies = new List<string>();
            dependencies.Add(location1);
            dependencies.Add(location2);

            IList<string> excludedTypeNames = new List<string>();
            bool excludeDefaultTypes = true;
            bool playBeep = true;

            string language = "C++";
            string outputFolder = Path.GetTempPath();
            OutputMode outputMode = OutputMode.ThreeFilesPerAssembly;
            string outputSourceFolder = Path.GetTempPath();
            string outputHeaderFolder = Path.GetTempPath();
            bool generateImplementation = true;
            string mainInclude = Path.GetTempFileName();

            XmlReader reader = XmlReader.Create(fileName);
            XmlDocument doc = new XmlDocument();
            doc.Load(reader);

            XmlNode topNode = doc.ChildNodes[0];
            foreach (XmlNode childNode in topNode.ChildNodes)
            {
                switch (childNode.Name.ToLower())
                {
                    case DEPENDENCY:
                        dependencies.Add(childNode.InnerText);
                        break;

                    case EXPORT_LANGUAGE:
                        language = childNode.InnerText;
                        break;

                    case ASSEMBLY_TO_PARSE:
                        {
                            AssemblyData data = new AssemblyData(childNode.InnerText, outputFolder);
                            data.OutputSourceFolder = outputSourceFolder;
                            data.OutputHeaderFolder = outputHeaderFolder;
                            data.GenerateImplementation = generateImplementation;
                            data.Mode = outputMode;
                            data.MainInclude = mainInclude;
                            assemblies.Add(data);
                        }
                        break;

                    case EXCLUDE_TYPE:
                        excludedTypeNames.Add(childNode.InnerText);
                        break;

                    case EXCLUDE_DEFAULT_TYPES:
                        {
                            bool excludeDefault;
                            if (bool.TryParse(childNode.InnerText, out excludeDefault))
                            {
                                excludeDefaultTypes = excludeDefault;
                            }
                            else
                            {
                                Console.WriteLine("The XML tag " + childNode.Name + " doesn't have a correct value! It should be 'true' or 'false'.");
                                return (false);
                            }
                        }
                        break;

                    case OUTPUT_FOLDER:
                        outputFolder = childNode.InnerText;
                        break;

                    case OUTPUT_MODE:
                        {
                            try
                            {
                                outputMode = (OutputMode)Enum.Parse(typeof(OutputMode), childNode.InnerText, true);
                            }
                            catch
                            {
                                string text = "The XML tag " + childNode.Name + " cannot be converted. ";
                                text += "It should be '" + OutputMode.ThreeFilesPerAssembly.ToString() + "' ";
                                text += "or '" + OutputMode.TwoFilesPerClass.ToString() + "' .";
                                Console.WriteLine(text);
                                return (false);
                            }
                        }
                        break;

                    case OUTPUT_SOURCE_FOLDER:
                        outputSourceFolder = childNode.InnerText;
                        break;

                    case OUTPUT_HEADER_FOLDER:
                        outputHeaderFolder = childNode.InnerText;
                        break;

                    case GENERATE_IMPLEMENTATION:
                        {
                            bool result;
                            if (bool.TryParse(childNode.InnerText, out result))
                            {
                                generateImplementation = result;
                            }
                            else
                            {
                                Console.WriteLine("The XML tag " + childNode.Name + " cannot be converted to a boolean! It should be 'true' or 'false'.");
                                return (false);
                            }
                        }
                        break;

                    case MAIN_INCLUDE:
                        mainInclude = childNode.InnerText;
                        break;

                    case NO_BEEP:
                        playBeep = false;
                        break;

                    case COMMENT:
                        // It's a comment, do nothing...
                        break;

                    default:
                        Console.WriteLine("Unrecognized element " + childNode.Name + "! Skipped.");
                        Console.WriteLine("Elements expected:");
                        Console.WriteLine("\t" + DEPENDENCY);
                        Console.WriteLine("\t" + EXPORT_LANGUAGE + " = [C++|C#]");
                        Console.WriteLine("\t" + ASSEMBLY_TO_PARSE);
                        Console.WriteLine("\t" + EXCLUDE_TYPE);
                        Console.WriteLine("\t" + EXCLUDE_DEFAULT_TYPES + " = [true|false]");
                        Console.WriteLine("\t" + OUTPUT_FOLDER);
                        Console.WriteLine("\t" + NO_BEEP);
                        return (false);
                }
            }

            List<Type> excludedTypes = new List<Type>();

            if (excludeDefaultTypes)
            {
                // Primitive types
                excludedTypes.AddRange(new Type[]
                    {
                        typeof(Boolean),
                        typeof(SByte),
                        typeof(Byte),
                        typeof(Int16),
                        typeof(UInt16),
                        typeof(Char),
                        typeof(Int32),
                        typeof(UInt32),
                        typeof(Int64),
                        typeof(UInt64),
                        typeof(Single),
                        typeof(Double),
                        typeof(String),
                        typeof(Decimal),

                        // Base types
                        typeof(object),
                        typeof(ValueType),
                        typeof(Enum),
                        typeof(Array),
                        typeof(void),

                        // These interfaces are needed for the array
                        typeof(ICloneable),
                        typeof(System.Collections.IList),
                        typeof(System.Collections.ICollection),
                        typeof(System.Collections.IEnumerable),
                        typeof(System.Collections.IEnumerator),

                        typeof(System.Collections.Generic.IList<>),
                        typeof(System.Collections.Generic.ICollection<>),
                        typeof(System.Collections.Generic.IEnumerable<>),
                        typeof(System.Collections.Generic.IEnumerator<>),
                        typeof(System.IDisposable),

                        // These enums, classes are needed for the predefined types
                        typeof(System.Globalization.NumberStyles),
                        typeof(System.StringComparison),
                        typeof(System.CharEnumerator),
                        typeof(System.IFormattable),
                        typeof(System.IComparable),
                        typeof(System.IComparable<>),
                        typeof(System.IEquatable<>),
                        typeof(System.Text.StringBuilder),

                        // Also delegates are needed as well
                        typeof(System.Delegate),
                        typeof(System.MulticastDelegate)
                    });
            }

            // Now add the types defined by the user
            bool missedAType = false;
            foreach (string excludedTypeName in excludedTypeNames)
            {
                Type oneType = Type.GetType(excludedTypeName, false, true);
                if (oneType == null)
                {
                    Console.WriteLine("Type " + excludedTypeName + " not found! ");
                    missedAType = true;
                    continue;
                }
                excludedTypes.Add(oneType);
            }

            if (missedAType)
            {
                // We were not able to parse all the types
                Console.WriteLine("Could not find all the types, abort...");
                return (false);
            }

            switch (language.ToLower())
            {
                case "c++":
                    LanguageManager.Init(new CppTypeGenerator(excludedTypes.ToArray()), new CppStatementGenerator(),
                        new CppExpressionGenerator(), new CppReferenceGenerator(), new CppNameFixup(),
                        new CppLocalTypeManager(), new CppTypeInfoFactory());
                    break;

                case "c#":
                    LanguageManager.Init(new CSharpTypeGenerator(), new CSharpStatementGenerator(),
                        new CSharpExpressionGenerator(), new CSharpReferenceGenerator(), new CSharpNameFixup(),
                        new CSharpLocalTypeManager(), new CSharpTypeInfoFactory());
                    break;

                default:
                    Console.WriteLine("The element " + EXPORT_LANGUAGE + " doesn't have a correct value! It should be 'C++' or 'C#'. Export cancelled.");
                    return (false);
            }

            bool noError = true;
            // TODO: Reflector API replaced with Roslyn - commented out for now
            // Provider.Initialize();
            // foreach (AssemblyData data in assemblies)
            // {
            //     IAssembly assembly = Provider.LoadAssembly(data.AssemblyFileName, dependencies.ToArray());
            //     noError &= GenerateFiles(assembly, data);
            // }
            throw new NotImplementedException("GenerateCodeFromConfigFile() using Reflector API has been replaced. Please use RoslynProvider.GenerateCodeFromConfigFile() instead.");
        }

        // TODO: Reflector API types - these methods need to be reimplemented using Roslyn
        // All methods commented out to allow compilation
        /*
        public static IAssembly LoadAssembly(string assemblyLocation, string[] dependencies)
        {
            throw new NotImplementedException("LoadAssembly() has been replaced. Please use RoslynProvider instead.");
        }

        public static IType GetEmbeddedType(Type type)
        {
            throw new NotImplementedException("GetEmbeddedType() has been replaced. Please use RoslynProvider instead.");
        }

        public static ITypeDeclaration TranslateTypeDeclaration(ITranslator translator, ITypeDeclaration type)
        {
            throw new NotImplementedException("TranslateTypeDeclaration() has been replaced. Please use RoslynProvider instead.");
        }
        */

        // TODO: Reflector API - all methods commented out to allow compilation
        // These methods used IAssembly and other Reflector types that are no longer available
        /*
        public static void UnloadAssembly(IAssembly assembly)
        {
            throw new NotImplementedException("UnloadAssembly() has been replaced. Please use RoslynProvider instead.");
        }

        private static bool GenerateFiles(IAssembly assembly, AssemblyData data)
        {
            throw new NotImplementedException("GenerateFiles() has been replaced. Please use RoslynProvider instead.");
        }
        */

        public const string DEPENDENCY = "dependency";
        public const string EXPORT_LANGUAGE = "language";
        public const string ASSEMBLY_TO_PARSE = "assemblytoparse";
        public const string EXCLUDE_TYPE = "excludetype";
        public const string EXCLUDE_DEFAULT_TYPES = "excludedefaulttypes";
        public const string OUTPUT_FOLDER = "outputfolder";
        public const string NO_BEEP = "nobeep";
        public const string OUTPUT_MODE = "outputmode";
        public const string OUTPUT_SOURCE_FOLDER = "outputsourcefolder";
        public const string OUTPUT_HEADER_FOLDER = "outputheaderfolder";
        public const string GENERATE_IMPLEMENTATION = "generateimplementation";
        public const string MAIN_INCLUDE = "maininclude";
        public const string COMMENT = "#comment";

        // TODO: GetTypeSymbol - this needs a compilation context to work properly
        // For now, return null as a placeholder
        public static ITypeSymbol? GetTypeSymbol(Type type)
        {
            // This requires a compilation context with references
            // For now, return null - callers should handle this
            return null;
        }

        // TODO: Reflector API types - commented out
        // static IServiceProvider sServiceProvider = null;
        // static IAssemblyManager sAssemblyManager = null;
        // static ITranslatorManager sTranslatorManager = null;
        // static List<IAssembly> sDependentsAssemblies = new List<IAssembly>();
        // static List<IAssembly> sLoadedAssemblies = new List<IAssembly>();
    }
}