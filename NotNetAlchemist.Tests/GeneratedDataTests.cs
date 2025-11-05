using System.Collections.Generic;
using Xunit;
using NotNet.Common;

namespace NotNetAlchemist.Tests
{
    /// <summary>
    /// Tests for GeneratedData functionality
    /// </summary>
    public class GeneratedDataTests
    {
        [Fact]
        public void Constructor_ShouldInitializeEmptyFileDictionary()
        {
            // Act
            var generatedData = new GeneratedData();
            
            // Assert
            Assert.NotNull(generatedData.Files);
            Assert.Empty(generatedData.Files);
        }

        [Fact]
        public void Indexer_SetAndGet_ShouldWork()
        {
            // Arrange
            var generatedData = new GeneratedData();
            
            // Act
            generatedData["header.h"] = "// Header content";
            string result = generatedData["header.h"];
            
            // Assert
            Assert.Equal("// Header content", result);
        }

        [Fact]
        public void Indexer_GetNonExistentKey_ShouldReturnEmptyString()
        {
            // Arrange
            var generatedData = new GeneratedData();
            
            // Act
            string result = generatedData["nonexistent.h"];
            
            // Assert
            Assert.Equal(string.Empty, result);
        }

        [Fact]
        public void AddFile_ShouldAddFileToDictionary()
        {
            // Arrange
            var generatedData = new GeneratedData();
            
            // Act
            generatedData.AddFile("source.cpp", "void test() {}");
            
            // Assert
            Assert.True(generatedData.Files.ContainsKey("source.cpp"));
            Assert.Equal("void test() {}", generatedData.Files["source.cpp"]);
        }

        [Fact]
        public void Append_WithNewKey_ShouldCreateNewEntry()
        {
            // Arrange
            var generatedData = new GeneratedData();
            
            // Act
            generatedData.Append("new.h", "// New file");
            
            // Assert
            Assert.Equal("// New file", generatedData["new.h"]);
        }

        [Fact]
        public void Append_WithExistingKey_ShouldAppendContent()
        {
            // Arrange
            var generatedData = new GeneratedData();
            generatedData.AddFile("file.h", "First");
            
            // Act
            generatedData.Append("file.h", "Second");
            
            // Assert
            Assert.Equal("FirstSecond", generatedData["file.h"]);
        }

        [Fact]
        public void Append_WithGeneratedData_ShouldMergeFiles()
        {
            // Arrange
            var data1 = new GeneratedData();
            data1.AddFile("file1.h", "Content1");
            
            var data2 = new GeneratedData();
            data2.AddFile("file2.h", "Content2");
            
            // Act
            data1.Append(data2);
            
            // Assert
            Assert.Equal("Content1", data1["file1.h"]);
            Assert.Equal("Content2", data1["file2.h"]);
        }

        [Fact]
        public void Append_WithOverlappingKeys_ShouldAppendToExisting()
        {
            // Arrange
            var data1 = new GeneratedData();
            data1.AddFile("common.h", "First");
            
            var data2 = new GeneratedData();
            data2.AddFile("common.h", "Second");
            
            // Act
            data1.Append(data2);
            
            // Assert
            Assert.Equal("FirstSecond", data1["common.h"]);
        }
    }
}
