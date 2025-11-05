using System;
using System.IO;
using Xunit;
using NotNet.Common;

namespace NotNetAlchemist.Tests
{
    /// <summary>
    /// Tests for AssemblyData functionality
    /// </summary>
    public class AssemblyDataTests
    {
        [Fact]
        public void Constructor_WithValidParameters_ShouldInitializeProperties()
        {
            // Arrange
            string assemblyFileName = "test.dll";
            string outputFolder = "output";
            
            // Act
            var assemblyData = new AssemblyData(assemblyFileName, outputFolder);
            
            // Assert
            Assert.Equal(assemblyFileName, assemblyData.AssemblyFileName);
            Assert.Equal(outputFolder, assemblyData.OutputFolderName);
            Assert.Equal("test", assemblyData.AssemblyName.ToLower());
        }

        [Fact]
        public void Constructor_ShouldSetAssemblyNameFromFileName()
        {
            // Arrange
            string assemblyFileName = "MyAssembly.dll";
            
            // Act
            var assemblyData = new AssemblyData(assemblyFileName, "output");
            
            // Assert
            Assert.Equal("myassembly", assemblyData.AssemblyName.ToLower());
        }

        [Fact]
        public void AssemblyData_Properties_ShouldBeAssignable()
        {
            // Arrange
            var assemblyData = new AssemblyData("test.dll", "output");
            
            // Act
            assemblyData.OutputSourceFolder = "source";
            assemblyData.OutputHeaderFolder = "header";
            assemblyData.GenerateImplementation = true;
            assemblyData.Mode = OutputMode.ThreeFilesPerAssembly;
            assemblyData.MainInclude = "main.h";
            
            // Assert
            Assert.Equal("source", assemblyData.OutputSourceFolder);
            Assert.Equal("header", assemblyData.OutputHeaderFolder);
            Assert.True(assemblyData.GenerateImplementation);
            Assert.Equal(OutputMode.ThreeFilesPerAssembly, assemblyData.Mode);
            Assert.Equal("main.h", assemblyData.MainInclude);
        }
    }
}
