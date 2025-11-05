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
using System.Linq;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Reflection;

using NotNet.Common;
using NotNet.Interfaces;

namespace NotNet.Net
{
    /// <summary>
    /// LanguageManager - Singleton for accessing language-specific generators
    /// </summary>
    public class LanguageManager
    {
        private static bool mInitialized = false;

        private static ITypeGenerator mTypeGenerator;
        private static IStatementGenerator mStatementGenerator;
        private static IExpressionGenerator mExpressionGenerator;
        private static IReferenceGenerator mReferenceGenerator;
        private static INameFixup mNameFixup;
        private static ILocalTypeManager mLocalTypeManager;
        private static ITypeInfoFactory mTypeInfoFactory;

        public static ITypeGenerator TypeGenerator => mTypeGenerator;
        public static IStatementGenerator StatementGenerator => mStatementGenerator;
        public static IExpressionGenerator ExpressionGenerator => mExpressionGenerator;
        public static IReferenceGenerator ReferenceGenerator => mReferenceGenerator;
        public static INameFixup NameFixup => mNameFixup;
        public static ILocalTypeManager LocalTypeManager => mLocalTypeManager;
        public static ITypeInfoFactory TypeInfoFactory => mTypeInfoFactory;

        public static void Init(ITypeGenerator typeGenerator, IStatementGenerator statementGenerator,
            IExpressionGenerator expressionGenerator, IReferenceGenerator referenceGenerator,
            INameFixup nameFixup, ILocalTypeManager localTypeManager, ITypeInfoFactory typeInfoFactory)
        {
            mTypeGenerator = typeGenerator ?? throw new ArgumentNullException(nameof(typeGenerator));
            mStatementGenerator = statementGenerator ?? throw new ArgumentNullException(nameof(statementGenerator));
            mExpressionGenerator = expressionGenerator ?? throw new ArgumentNullException(nameof(expressionGenerator));
            mReferenceGenerator = referenceGenerator ?? throw new ArgumentNullException(nameof(referenceGenerator));
            mNameFixup = nameFixup ?? throw new ArgumentNullException(nameof(nameFixup));
            mLocalTypeManager = localTypeManager ?? throw new ArgumentNullException(nameof(localTypeManager));
            mTypeInfoFactory = typeInfoFactory ?? throw new ArgumentNullException(nameof(typeInfoFactory));
            mInitialized = true;
        }

        // Backward compatibility - simplified Init for cases where all components aren't provided yet
        public static void Init()
        {
            if (!mInitialized)
            {
                throw new InvalidOperationException("LanguageManager not initialized. Call Init() with all required parameters.");
            }
        }

        public static GeneratedData GenerateCode(AssemblyData assemblyData)
        {
            System.Console.WriteLine("=== LanguageManager.GenerateCode called ===");
            
            if (!mInitialized)
            {
                System.Console.WriteLine("ERROR: LanguageManager not initialized!");
                throw new InvalidOperationException("LanguageManager not initialized. Call Init() first.");
            }

            if (assemblyData == null)
            {
                System.Console.WriteLine("ERROR: assemblyData is null!");
                throw new ArgumentNullException(nameof(assemblyData));
            }

            System.Console.WriteLine($"AssemblyData: FileName={assemblyData.AssemblyFileName}, Name={assemblyData.AssemblyName}");
            
            // Ensure GenerateImplementation is enabled by default
            if (!assemblyData.GenerateImplementation)
            {
                assemblyData.GenerateImplementation = true;
                System.Console.WriteLine($"  [DEBUG] GenerateImplementation set to true");
            }

            // For now, delegate to the TypeGenerator
            // We need to create a compilation from the assembly and extract types
            try
            {
                System.Console.WriteLine($"  Starting code generation for {assemblyData.AssemblyFileName}");
                
                if (!System.IO.File.Exists(assemblyData.AssemblyFileName))
                {
                    System.Console.Error.WriteLine($"  [ERROR] Assembly file does not exist: {assemblyData.AssemblyFileName}");
                    return new GeneratedData();
                }
                
                // Try to find and load source files for method body generation FIRST
                // This allows us to skip loading as metadata reference if we have source files
                var syntaxTrees = new List<Microsoft.CodeAnalysis.SyntaxTree>();
                string assemblyDir = System.IO.Path.GetDirectoryName(assemblyData.AssemblyFileName) ?? ".";
                string assemblyNameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(assemblyData.AssemblyFileName);
                
                // Try to find the project directory by looking for .csproj file
                // Start from the assembly directory and walk up the directory tree
                // Also search in subdirectories to find the matching project
                string projectDir = assemblyDir;
                string? foundCsproj = null;
                string? searchRootDir = null;
                
                // First, find a reasonable root directory (where .sln file might be)
                for (int i = 0; i < 10; i++)
                {
                    if (string.IsNullOrEmpty(projectDir) || !System.IO.Directory.Exists(projectDir))
                    {
                        break;
                    }
                    // Check if this directory contains a .sln file (solution root)
                    var slnFiles = System.IO.Directory.GetFiles(projectDir, "*.sln", System.IO.SearchOption.TopDirectoryOnly);
                    if (slnFiles.Length > 0)
                    {
                        searchRootDir = projectDir;
                        break;
                    }
                    var parent = System.IO.Directory.GetParent(projectDir);
                    if (parent == null)
                        break;
                    projectDir = parent.FullName;
                }
                
                // If we found a solution root, search for the matching .csproj in subdirectories
                if (searchRootDir != null && System.IO.Directory.Exists(searchRootDir))
                {
                    var allCsprojFiles = System.IO.Directory.GetFiles(searchRootDir, "*.csproj", System.IO.SearchOption.AllDirectories);
                    foreach (var csproj in allCsprojFiles)
                    {
                        string csprojName = System.IO.Path.GetFileNameWithoutExtension(csproj);
                        if (csprojName.Equals(assemblyNameWithoutExt, StringComparison.OrdinalIgnoreCase))
                        {
                            foundCsproj = csproj;
                            projectDir = System.IO.Path.GetDirectoryName(foundCsproj) ?? projectDir;
                            System.Console.WriteLine($"  [DEBUG] Found matching .csproj: {foundCsproj}");
                            break;
                        }
                    }
                }
                
                // Fallback: if still not found, try walking up from assembly directory
                if (foundCsproj == null)
                {
                    projectDir = assemblyDir;
                    for (int i = 0; i < 10; i++)
                    {
                        if (string.IsNullOrEmpty(projectDir) || !System.IO.Directory.Exists(projectDir))
                        {
                            break;
                        }
                        var csprojFiles = System.IO.Directory.GetFiles(projectDir, "*.csproj", System.IO.SearchOption.TopDirectoryOnly);
                        if (csprojFiles.Length > 0)
                        {
                            foreach (var csproj in csprojFiles)
                            {
                                string csprojName = System.IO.Path.GetFileNameWithoutExtension(csproj);
                                if (csprojName.Equals(assemblyNameWithoutExt, StringComparison.OrdinalIgnoreCase))
                                {
                                    foundCsproj = csproj;
                                    projectDir = System.IO.Path.GetDirectoryName(foundCsproj) ?? projectDir;
                                    break;
                                }
                            }
                            if (foundCsproj != null)
                            {
                                break;
                            }
                        }
                        var parent = System.IO.Directory.GetParent(projectDir);
                        if (parent == null)
                            break;
                        projectDir = parent.FullName;
                    }
                }
                
                // Look for .cs files in the project directory
                System.Console.WriteLine($"  [DEBUG] Looking for source files in project directory: {projectDir}");
                if (!string.IsNullOrEmpty(projectDir) && System.IO.Directory.Exists(projectDir))
                {
                    try
                    {
                        // Look for .cs files in the project directory (excluding bin/obj folders)
                        var allSourceFiles = System.IO.Directory.GetFiles(projectDir, "*.cs", System.IO.SearchOption.AllDirectories);
                        var sourceFiles = allSourceFiles.Where(f => 
                            !f.Contains(System.IO.Path.DirectorySeparatorChar + "bin" + System.IO.Path.DirectorySeparatorChar) &&
                            !f.Contains(System.IO.Path.DirectorySeparatorChar + "obj" + System.IO.Path.DirectorySeparatorChar) &&
                            !f.Contains(System.IO.Path.AltDirectorySeparatorChar + "bin" + System.IO.Path.AltDirectorySeparatorChar) &&
                            !f.Contains(System.IO.Path.AltDirectorySeparatorChar + "obj" + System.IO.Path.AltDirectorySeparatorChar)
                        ).ToList();
                        
                        System.Console.WriteLine($"  [DEBUG] Found {sourceFiles.Count} .cs file(s) to potentially load (filtered from {allSourceFiles.Length} total)");
                        
                        foreach (var sourceFile in sourceFiles)
                        {
                            try
                            {
                                var sourceText = System.IO.File.ReadAllText(sourceFile);
                                var syntaxTree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(sourceText, path: sourceFile);
                                syntaxTrees.Add(syntaxTree);
                                System.Console.WriteLine($"  [DEBUG] Loaded source file: {System.IO.Path.GetFileName(sourceFile)}");
                            }
                            catch (Exception ex)
                            {
                                System.Console.WriteLine($"  [DEBUG] Failed to load source file {sourceFile}: {ex.Message}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Console.WriteLine($"  [DEBUG] Error searching for source files: {ex.Message}");
                    }
                }
                else
                {
                    System.Console.WriteLine($"  [DEBUG] Project directory is null/empty or doesn't exist, skipping source file search");
                }
                
                // Add standard library references
                var references = new List<Microsoft.CodeAnalysis.MetadataReference>();
                
                // Only add the assembly as a metadata reference if we don't have source files
                // When we have source files, we'll use the source compilation's assembly
                Microsoft.CodeAnalysis.MetadataReference? assemblyReference = null;
                if (syntaxTrees.Count == 0)
                {
                    assemblyReference = Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(assemblyData.AssemblyFileName);
                    references.Add(assemblyReference);
                    System.Console.WriteLine($"  [DEBUG] No source files found - using metadata reference");
                }
                else
                {
                    System.Console.WriteLine($"  [DEBUG] Source files found - will use source compilation assembly instead of metadata reference");
                }
                
                // Add standard library references
                try
                {
                    var mscorlibLocation = typeof(object).Assembly.Location;
                    if (!string.IsNullOrEmpty(mscorlibLocation))
                    {
                        references.Add(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(mscorlibLocation));
                    }
                    
                    var systemRuntimeLocation = typeof(Uri).Assembly.Location;
                    if (!string.IsNullOrEmpty(systemRuntimeLocation) && systemRuntimeLocation != mscorlibLocation)
                    {
                        references.Add(Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(systemRuntimeLocation));
                    }
                }
                catch
                {
                    // If we can't add standard references, continue with just the assembly
                }
                
                // Create a compilation with syntax trees (if found) and metadata references
                // This allows us to access type symbols AND method bodies from the assembly
                // Use the actual assembly name so types match correctly
                string compilationAssemblyName = assemblyNameWithoutExt;
                if (syntaxTrees.Count > 0)
                {
                    // When we have source files, use the actual assembly name to ensure types match
                    compilationAssemblyName = assemblyNameWithoutExt;
                    System.Console.WriteLine($"  [DEBUG] Creating compilation with assembly name '{compilationAssemblyName}' from source files");
                }
                var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
                    compilationAssemblyName,
                    syntaxTrees: syntaxTrees,  // Include source files if found
                    references: references,
                    options: new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(
                        Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary
                    ).WithUsings(new[] { "System", "System.Collections.Generic", "System.Linq" })
                );
                
                if (syntaxTrees.Count > 0)
                {
                    System.Console.WriteLine($"  [DEBUG] Created compilation with {syntaxTrees.Count} source file(s) - method bodies will be available");
                }
                else
                {
                    System.Console.WriteLine($"  [DEBUG] Created compilation without source files - only method signatures will be available");
                }
                
                // Store compilation in AssemblyData for later use in code generation
                assemblyData.Compilation = compilation;
                
                // Check for compilation errors that might prevent loading
                var diagnostics = compilation.GetDiagnostics();
                if (diagnostics.Any(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error))
                {
                    System.Console.WriteLine($"  Warning: Compilation has {diagnostics.Count(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)} errors");
                    foreach (var diag in diagnostics.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Take(5))
                    {
                        System.Console.WriteLine($"    Error: {diag.GetMessage()}");
                    }
                }

                // Get the assembly symbol from the compilation
                IAssemblySymbol assemblySymbol = null;
                
                // If we have source files, get the assembly symbol from the source compilation
                // This ensures method symbols will have DeclaringSyntaxReferences
                if (syntaxTrees.Count > 0)
                {
                    System.Console.WriteLine("  Attempting to get assembly symbol from source compilation...");
                    assemblySymbol = compilation.Assembly;
                    if (assemblySymbol != null)
                    {
                        System.Console.WriteLine($"  SUCCESS: Got assembly symbol from source compilation: {assemblySymbol.Name}");
                        System.Console.WriteLine($"  [DEBUG] This assembly will have syntax references for method bodies");
                        // Verify that methods will have syntax references by checking a sample type
                        var sampleTypes = new List<Microsoft.CodeAnalysis.INamedTypeSymbol>();
                        CollectTypes(assemblySymbol.GlobalNamespace, sampleTypes);
                        if (sampleTypes.Count > 0)
                        {
                            var sampleType = sampleTypes[0];
                            var sampleMethods = sampleType.GetMembers().OfType<IMethodSymbol>().ToList();
                            if (sampleMethods.Count > 0)
                            {
                                var sampleMethod = sampleMethods[0];
                                bool hasSyntaxRefs = sampleMethod.DeclaringSyntaxReferences.Length > 0;
                                System.Console.WriteLine($"  [DEBUG] Sample method '{sampleMethod.Name}' has syntax references: {hasSyntaxRefs}");
                            }
                        }
                    }
                }
                
                // If we don't have source files, get symbol from metadata reference
                if (assemblySymbol == null && assemblyReference != null)
                {
                    System.Console.WriteLine("  Attempting to get assembly symbol from metadata reference...");
                    var moduleSymbol = compilation.GetAssemblyOrModuleSymbol(assemblyReference);
                    System.Console.WriteLine($"  Module symbol type: {moduleSymbol?.GetType().Name ?? "null"}");
                    System.Console.WriteLine($"  Module symbol is IAssemblySymbol: {moduleSymbol is IAssemblySymbol}");
                    System.Console.WriteLine($"  Module symbol has ContainingAssembly: {(moduleSymbol != null && moduleSymbol.ContainingAssembly != null)}");
                    
                    if (moduleSymbol != null)
                    {
                        if (moduleSymbol is IAssemblySymbol asmSym)
                        {
                            assemblySymbol = asmSym;
                            System.Console.WriteLine($"  SUCCESS: Got assembly symbol directly: {asmSym.Name}");
                        }
                        else if (moduleSymbol.ContainingAssembly != null)
                        {
                            assemblySymbol = moduleSymbol.ContainingAssembly;
                            System.Console.WriteLine($"  SUCCESS: Got assembly symbol from containing assembly: {assemblySymbol.Name}");
                        }
                    }
                }
                
                // If we still don't have an assembly symbol, try to find it in all references
                if (assemblySymbol == null)
                {
                    System.Console.WriteLine($"  Trying to find assembly in all {references.Count} references...");
                    foreach (var reference in references)
                    {
                        var sym = compilation.GetAssemblyOrModuleSymbol(reference);
                        if (reference is PortableExecutableReference portableRef)
                        {
                            string refPath = portableRef.FilePath ?? "";
                            System.Console.WriteLine($"    Checking reference: {System.IO.Path.GetFileName(refPath)} - symbol type: {sym?.GetType().Name ?? "null"}");
                        }
                        else
                        {
                            System.Console.WriteLine($"    Checking reference (non-portable) - symbol type: {sym?.GetType().Name ?? "null"}");
                        }
                        
                        if (sym is IAssemblySymbol asm)
                        {
                            System.Console.WriteLine($"    Found assembly: {asm.Name}");
                            if (reference is PortableExecutableReference portableRef1)
                            {
                                string refPath = portableRef1.FilePath ?? "";
                                System.Console.WriteLine($"    Reference path: {refPath}");
                                string targetFileName = System.IO.Path.GetFileName(assemblyData.AssemblyFileName);
                                System.Console.WriteLine($"    Target file name: {targetFileName}");
                                if (refPath.EndsWith(targetFileName, StringComparison.OrdinalIgnoreCase))
                                {
                                    assemblySymbol = asm;
                                    System.Console.WriteLine($"    SUCCESS: Matched target assembly: {assemblySymbol.Name}");
                                    break;
                                }
                            }
                        }
                        else if (sym != null && sym.ContainingAssembly != null)
                        {
                            // Also check containing assembly
                            var containingAsm = sym.ContainingAssembly;
                            System.Console.WriteLine($"    Found assembly via ContainingAssembly: {containingAsm.Name}");
                            if (reference is PortableExecutableReference portableRef2)
                            {
                                string refPath = portableRef2.FilePath ?? "";
                                System.Console.WriteLine($"    Reference path: {refPath}");
                                string targetFileName = System.IO.Path.GetFileName(assemblyData.AssemblyFileName);
                                System.Console.WriteLine($"    Target file name: {targetFileName}");
                                if (refPath.EndsWith(targetFileName, StringComparison.OrdinalIgnoreCase))
                                {
                                    assemblySymbol = containingAsm;
                                    System.Console.WriteLine($"    SUCCESS: Matched target assembly via ContainingAssembly: {assemblySymbol.Name}");
                                    break;
                                }
                            }
                        }
                    }
                }
                
                if (assemblySymbol == null)
                {
                    System.Console.WriteLine($"ERROR: Could not get assembly symbol for {assemblyData.AssemblyFileName}");
                    System.Console.WriteLine($"  This usually means the assembly couldn't be loaded as a metadata reference");
                    System.Console.WriteLine($"  References count: {references.Count}");
                    foreach (var reference in references)
                    {
                        if (reference is PortableExecutableReference portableRef)
                        {
                            System.Console.WriteLine($"    Reference: {portableRef.FilePath}");
                            var sym = compilation.GetAssemblyOrModuleSymbol(reference);
                            System.Console.WriteLine($"      Symbol type: {sym?.GetType().Name ?? "null"}");
                        }
                    }
                    return new GeneratedData();
                }
                
                System.Console.Error.WriteLine($"  [DEBUG] Successfully loaded assembly symbol: {assemblySymbol.Name}");

                // Generate code for all types in the assembly
                var generatedData = new GeneratedData();
                var allTypes = new List<Microsoft.CodeAnalysis.INamedTypeSymbol>();
                
                System.Console.Error.WriteLine($"  [DEBUG] Assembly symbol: {assemblySymbol.Name}");
                System.Console.Error.WriteLine($"  [DEBUG] Global namespace: {assemblySymbol.GlobalNamespace.Name}");
                
                // Collect all types from the assembly
                System.Console.Error.WriteLine($"  [DEBUG] Collecting types from assembly...");
                CollectTypes(assemblySymbol.GlobalNamespace, allTypes);

                System.Console.Error.WriteLine($"  [DEBUG] Found {allTypes.Count} types in assembly");

                // Initialize the generator's output structures
                System.Console.WriteLine($"  [DEBUG] TypeGenerator type: {mTypeGenerator?.GetType().FullName ?? "null"}");
                if (mTypeGenerator is CppRuntime.CppTypeGenerator cppGenerator)
                {
                    System.Console.WriteLine($"  [DEBUG] TypeGenerator IS CppTypeGenerator!");
                    string safeAssemblyName = assemblyData.AssemblyName.Replace('.', '_');
                    
                    // Initialize the generator state
                    cppGenerator.InitializeGeneratorState(safeAssemblyName, assemblyData);
                    
                    // Initialize generated data with file references
                    var syntaxTree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("");
                    generatedData = cppGenerator.GenerateCode(syntaxTree, assemblyData);
                    
                    // Convert type symbols to ITypeInfo using the factory
                    var typeInfos = new Dictionary<ITypeInfo, object>();
                    var cppFactory = LanguageManager.TypeInfoFactory as CppRuntime.CppTypeInfoFactory;
                    
                    System.Console.WriteLine($"  Processing {allTypes.Count} types for code generation");
                    
                    foreach (var typeSymbol in allTypes)
                    {
                        try
                        {
                            // Filter out compiler-generated types
                            if (typeSymbol.Name.StartsWith("<") || 
                                typeSymbol.Name.Contains("PrivateImplementationDetails") ||
                                typeSymbol.Name == "_Module_")
                            {
                                continue;
                            }
                            
                            // Create CppTypeInfo from ITypeSymbol - MUST use factory for C++ generation
                            ITypeInfo typeInfo = null;
                            if (cppFactory != null)
                            {
                                string fullName = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace(".", "::");
                                // Remove "global::" prefix if present
                                if (fullName.StartsWith("global::"))
                                {
                                    fullName = fullName.Substring(8);
                                }
                                // Ensure it starts with "::" for proper namespace qualification
                                if (!fullName.StartsWith("::"))
                                {
                                    fullName = "::" + fullName;
                                }
                                typeInfo = cppFactory.Create(typeSymbol, fullName);
                            }
                            else
                            {
                                System.Console.WriteLine($"    ERROR: CppTypeInfoFactory is null! Cannot create CppTypeInfo for {typeSymbol.Name}");
                                // Skip this type - we need CppTypeInfo for code generation
                                continue;
                            }
                            
                            if (typeInfo != null && typeInfo is CppRuntime.CppTypeInfo)
                            {
                                typeInfos[typeInfo] = null;
                            }
                            else if (typeInfo != null)
                            {
                                System.Console.WriteLine($"    WARNING: Type {typeSymbol.Name} was created but is not CppTypeInfo (is {typeInfo.GetType().Name})");
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Console.WriteLine($"    Warning: Could not process type {typeSymbol.Name}: {ex.Message}");
                        }
                    }
                    
                    System.Console.WriteLine($"  Converted {typeInfos.Count} types to ITypeInfo");
                    
                    // Fill type info details (base types, interfaces, etc.)
                    foreach (var typeInfo in typeInfos.Keys)
                    {
                        if (typeInfo is Common.TypeInfo commonTypeInfo && commonTypeInfo.TypeSymbol != null)
                        {
                            commonTypeInfo.FillInfo(commonTypeInfo.TypeSymbol);
                        }
                        else if (typeInfo is CppRuntime.CppTypeInfo cppTypeInfo && cppTypeInfo.TypeSymbol != null)
                        {
                            // CppTypeInfo will fill info through its TypeSymbol property access
                            // The synthetic syntax node will be created on demand
                            var _ = cppTypeInfo.TypeDeclaration; // Force creation of synthetic syntax node
                        }
                    }
                    
                    // Detect dependencies
                    int dependencyErrors = 0;
                    foreach (var typeInfo in typeInfos.Keys)
                    {
                        try
                        {
                            typeInfo.DetectDependencies();
                            typeInfo.DependencyCleared = false;
                        }
                        catch (Exception depEx)
                        {
                            dependencyErrors++;
                            System.Console.WriteLine($"    Warning: Could not detect dependencies for {typeInfo?.FullName ?? "unknown"}: {depEx.Message}");
                            // Continue with next type - set DependencyCleared so it can be processed
                            if (typeInfo != null)
                            {
                                typeInfo.DependencyCleared = false;
                            }
                        }
                    }
                    
                    if (dependencyErrors > 0)
                    {
                        System.Console.WriteLine($"  Completed dependency detection with {dependencyErrors} errors (out of {typeInfos.Count} types)");
                    }
                    
                    // Generate code for types in dependency order
                    var remainingTypes = new Dictionary<ITypeInfo, object>(typeInfos);
                    bool firstTime = true;
                    System.Console.WriteLine($"  [DEPS] Starting code generation for {remainingTypes.Count} types");
                    
                    // For now, let's set all dependencies to 0 to force generation
                    // TODO: Fix dependency detection properly
                    foreach (var typeInfo in remainingTypes.Keys)
                    {
                        typeInfo.RemainingDependencies = 0;
                        System.Console.WriteLine($"  [DEPS] Type {typeInfo.FullName}: RemainingDependencies set to 0");
                    }
                    
                    while (remainingTypes.Count > 0)
                    {
                        bool stateChanged = false;
                        var readyTypes = new List<ITypeInfo>();
                        
                        if (firstTime)
                        {
                            // First time, process enums first
                            foreach (var typeInfo in remainingTypes.Keys)
                            {
                                if (typeInfo.Type == ObjectType.ENUM)
                                {
                                    typeInfo.RemainingDependencies = 0;
                                    readyTypes.Add(typeInfo);
                                    stateChanged = true;
                                }
                            }
                            firstTime = false;
                        }
                        else
                        {
                            // Process types with no remaining dependencies
                            foreach (var typeInfo in remainingTypes.Keys)
                            {
                                if (typeInfo.RemainingDependencies == 0)
                                {
                                    readyTypes.Add(typeInfo);
                                    stateChanged = true;
                                }
                            }
                        }
                        
                        System.Console.WriteLine($"  [DEPS] Found {readyTypes.Count} ready types out of {remainingTypes.Count} remaining");
                        
                        if (!stateChanged && remainingTypes.Count > 0)
                        {
                            // Circular dependency or missing dependency - generate remaining types anyway
                            foreach (var typeInfo in remainingTypes.Keys)
                            {
                                readyTypes.Add(typeInfo);
                            }
                        }
                        
                        // Generate code for ready types
                        foreach (var typeInfo in readyTypes)
                        {
                            try
                            {
                                System.Console.WriteLine($"    [GEN] Calling GenerateCode for: {typeInfo.FullName} (Type: {typeInfo.Type})");
                                cppGenerator.GenerateCode(typeInfo, NestedType.NOT_NESTED, assemblyData);
                                remainingTypes.Remove(typeInfo);
                                typeInfo.RemoveSolvedDependencies();
                                typeInfo.DependencyCleared = true;
                                System.Console.WriteLine($"    [GEN] Completed GenerateCode for: {typeInfo.FullName}");
                            }
                            catch (Exception ex)
                            {
                                System.Console.WriteLine($"    [ERROR] Error generating code for {typeInfo.FullName}: {ex.Message}");
                                System.Console.WriteLine($"    [ERROR] Stack trace: {ex.StackTrace}");
                                remainingTypes.Remove(typeInfo);
                            }
                        }
                        
                        // Clean dependencies
                        foreach (var typeInfo in remainingTypes.Keys)
                        {
                            typeInfo.RemoveSolvedDependencies();
                        }
                    }
                    
                    // Finalize generation
                    cppGenerator.FinalizeGeneration(safeAssemblyName, assemblyData, generatedData);
                    
                    // Update file paths with output directory
                    string outputDir = assemblyData.OutputFolderName;
                    if (string.IsNullOrEmpty(outputDir))
                    {
                        outputDir = System.IO.Path.GetDirectoryName(assemblyData.AssemblyFileName) ?? ".";
                    }
                    
                    var updatedFiles = new Dictionary<string, string>();
                    foreach (var file in generatedData.Files)
                    {
                        string fileName = System.IO.Path.GetFileName(file.Key);
                        string fullPath = System.IO.Path.Combine(outputDir, fileName);
                        updatedFiles[fullPath] = file.Value;
                    }
                    
                    // Clear old entries and add updated ones
                    foreach (var key in generatedData.Files.Keys.ToList())
                    {
                        generatedData.Files.Remove(key);
                    }
                    foreach (var kvp in updatedFiles)
                    {
                        generatedData.AddFile(kvp.Key, kvp.Value);
                    }
                    
                    System.Console.WriteLine($"  Generated {generatedData.Files.Count} files");
                }
                else if (mTypeGenerator is CSharpRuntime.CSharpTypeGenerator csharpGenerator)
                {
                    // For C# generation, similar approach
                    generatedData.AddFile($"{assemblyData.AssemblyName}.cs", $"// Generated from {assemblyData.AssemblyName}\n// {allTypes.Count} types found\n");
                }
                else
                {
                    System.Console.WriteLine($"  [DEBUG] TypeGenerator is not CppTypeGenerator, type: {mTypeGenerator?.GetType().Name ?? "null"}");
                }

                System.Console.WriteLine($"  [DEBUG] Returning GeneratedData with {generatedData?.Files?.Count ?? 0} files");
                return generatedData ?? new GeneratedData();
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"  [ERROR] Exception in GenerateCode: {ex.Message}");
                System.Console.WriteLine($"  [ERROR] Stack trace: {ex.StackTrace}");
                System.Console.WriteLine($"  [ERROR] Inner exception: {ex.InnerException?.Message ?? "none"}");
                return new GeneratedData();
            }
        }

        private static void CollectTypes(Microsoft.CodeAnalysis.INamespaceSymbol namespaceSymbol, List<Microsoft.CodeAnalysis.INamedTypeSymbol> types)
        {
            foreach (var type in namespaceSymbol.GetTypeMembers())
            {
                types.Add(type);
                // Recursively collect nested types
                foreach (var nestedType in type.GetTypeMembers())
                {
                    types.Add(nestedType);
                }
            }

            // Recursively process nested namespaces
            foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
            {
                CollectTypes(nestedNamespace, types);
            }
        }
    }
}
