using System;
using System.IO;
using System.Linq;
using Xunit;
using NotNet.Net;

namespace NotNetAlchemist.Tests
{
    /// <summary>
    /// Tests for RoslynAssemblyParser functionality
    /// </summary>
    public class RoslynAssemblyParserTests
    {
        [Fact]
        public void ParseAssembly_WithInvalidPath_ShouldReturnNull()
        {
            // Arrange
            string invalidPath = Path.Combine(Path.GetTempPath(), "nonexistent_assembly_12345.dll");
            
            // Act
            var result = RoslynAssemblyParser.ParseAssembly(invalidPath);
            
            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void ParseAssembly_WithNullPath_ShouldHandleGracefully()
        {
            // Arrange & Act
            // Now that we've fixed null handling in ParseAssembly, it should return null
            var result = RoslynAssemblyParser.ParseAssembly(null!);
            
            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void ParseAssembly_WithValidSystemAssembly_ShouldReturnAssemblyData()
        {
            // Arrange - Use a system assembly that should exist
            string systemAssembly = typeof(object).Assembly.Location;
            
            if (!string.IsNullOrEmpty(systemAssembly) && File.Exists(systemAssembly))
            {
                // Act
                var result = RoslynAssemblyParser.ParseAssembly(systemAssembly);
                
                // Assert
                Assert.NotNull(result);
                Assert.Equal(Path.GetFileNameWithoutExtension(systemAssembly).ToLower(), result.AssemblyName.ToLower());
            }
        }

        [Fact]
        public void CreateCompilationFromSources_WithEmptySources_ShouldReturnCompilation()
        {
            // Arrange
            var sourceFiles = Enumerable.Empty<string>();
            var references = Enumerable.Empty<Microsoft.CodeAnalysis.MetadataReference>();
            
            // Act
            var result = RoslynAssemblyParser.CreateCompilationFromSources(sourceFiles, references);
            
            // Assert
            Assert.NotNull(result);
        }

        [Fact]
        public void CreateCompilationFromSources_WithValidSourceFile_ShouldReturnCompilation()
        {
            // Arrange
            string tempSourceFile = Path.GetTempFileName() + ".cs";
            try
            {
                File.WriteAllText(tempSourceFile, "public class TestClass { }");
                var sourceFiles = new[] { tempSourceFile };
                var references = Enumerable.Empty<Microsoft.CodeAnalysis.MetadataReference>();
                
                // Act
                var result = RoslynAssemblyParser.CreateCompilationFromSources(sourceFiles, references);
                
                // Assert
                Assert.NotNull(result);
            }
            finally
            {
                if (File.Exists(tempSourceFile))
                {
                    File.Delete(tempSourceFile);
                }
            }
        }

        [Fact]
        public void CreateCompilationFromSources_WithInvalidSourceFile_ShouldReturnCompilation()
        {
            // Arrange
            string invalidSourceFile = Path.Combine(Path.GetTempPath(), "nonexistent_file_12345.cs");
            var sourceFiles = new[] { invalidSourceFile };
            var references = Enumerable.Empty<Microsoft.CodeAnalysis.MetadataReference>();
            
            // Act
            var result = RoslynAssemblyParser.CreateCompilationFromSources(sourceFiles, references);
            
            // Assert - Should still return a compilation, just without that file
            Assert.NotNull(result);
        }
    }
}
