using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NotNet.Common
{
    public enum OutputMode
    {
        ThreeFilesPerAssembly,
        TwoFilesPerClass
    }

    public class AssemblyData
    {
        public AssemblyData(string assemblyFileName, string outputFolderName)
        {
            AssemblyFileName = assemblyFileName ?? "";
            OutputFolderName = outputFolderName ?? "";
            AssemblyName = string.IsNullOrEmpty(assemblyFileName) 
                ? "" 
                : Path.GetFileNameWithoutExtension(assemblyFileName).ToLower();
            GenerateImplementation = true; // Default to generating implementations
            Mode = OutputMode.ThreeFilesPerAssembly; // Default output mode
        }

        public string AssemblyFileName;
        public string OutputFolderName;
        public string OutputSourceFolder;
        public string OutputHeaderFolder;
        public bool GenerateImplementation;
        public OutputMode Mode;
        public string MainInclude;
        public string AssemblyName;
        
        // Store the compilation for accessing SemanticModels during code generation
        public object Compilation;
    }
}
