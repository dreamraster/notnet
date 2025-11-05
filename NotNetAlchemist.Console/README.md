# NotNetAlchemist.Console - Command-Line Assembly Converter

Command-line tool to convert .NET assemblies to C++ or C# code using NotNetAlchemist.

## Building

```bash
dotnet build NotNetAlchemist.Console/NotNetAlchemist.Console.csproj -c Release
```

The executable will be created at:
- Debug: `NotNetAlchemist.Console/bin/Debug/net8.0/NotNetAlchemist.Console.exe`
- Release: `NotNetAlchemist.Console/bin/Release/net8.0/NotNetAlchemist.Console.exe`

## Usage

### Convert a single assembly

```bash
NotNetAlchemist.Console convert <assembly.dll|assembly.exe> [output_folder]
```

**Examples:**
```bash
# Convert an assembly (output will go to current directory)
NotNetAlchemist.Console convert MyAssembly.dll

# Convert an assembly to a specific output folder
NotNetAlchemist.Console convert MyAssembly.dll output
```

### Convert using a configuration file

```bash
NotNetAlchemist.Console config <config.xml>
```

**Example:**
```bash
NotNetAlchemist.Console config decompile.xml
```

### Auto-detect file type

You can also pass the file directly and the tool will auto-detect:
```bash
NotNetAlchemist.Console MyAssembly.dll
NotNetAlchemist.Console decompile.xml
```

## Configuration File Format

Create an XML configuration file (like `decompile.xml`) with the following structure:

```xml
<TopItem>
  <!-- Standard .NET dependencies -->
  <dependency>C:\WINDOWS\Microsoft.NET\Framework\v2.0.50727\mscorlib.dll</dependency>
  <dependency>C:\WINDOWS\Microsoft.NET\Framework\v2.0.50727\System.dll</dependency>
  
  <!-- Output language: C++ or C# -->
  <Language>C++</Language>
  
  <!-- Output folder -->
  <OutputFolder>bin</OutputFolder>
  
  <!-- Assembly to parse -->
  <AssemblyToParse>path\to\your\assembly.dll</AssemblyToParse>
  
  <!-- Exclude default types (recommended) -->
  <ExcludeDefaultTypes>True</ExcludeDefaultTypes>
  
  <!-- Optionally exclude specific types -->
  <ExcludeType>System.Object</ExcludeType>
  <ExcludeType>System.String</ExcludeType>
</TopItem>
```

### Configuration Options

- **`<dependency>`**: Path to a dependency assembly (can be specified multiple times)
- **`<Language>`**: Output language - `C++` or `C#` (default: `C++`)
- **`<OutputFolder>`**: Folder where generated files will be saved
- **`<AssemblyToParse>`**: Path to the .NET assembly to convert (can be specified multiple times)
- **`<ExcludeDefaultTypes>`**: `True` to exclude built-in .NET types, `False` to include them (default: `True`)
- **`<ExcludeType>`**: Full name of a type to exclude from generation (can be specified multiple times)
- **`<OutputMode>`**: `ThreeFilesPerAssembly` or `TwoFilesPerClass` (optional)
- **`<OutputSourceFolder>`**: Separate folder for source files (optional)
- **`<OutputHeaderFolder>`**: Separate folder for header files (optional, C++ only)
- **`<GenerateImplementation>`**: `True` or `False` (optional, default: `True`)
- **`<MainInclude>`**: Path to main include file (optional, C++ only)

## Examples

### Example 1: Convert a simple assembly

```bash
NotNetAlchemist.Console convert MyApp.dll
```

### Example 2: Convert with configuration file

Create `decompile.xml`:
```xml
<TopItem>
  <Language>C++</Language>
  <OutputFolder>output</OutputFolder>
  <AssemblyToParse>C:\MyApp\MyApp.dll</AssemblyToParse>
  <ExcludeDefaultTypes>True</ExcludeDefaultTypes>
</TopItem>
```

Then run:
```bash
NotNetAlchemist.Console config decompile.xml
```

### Example 3: Convert to C#

```xml
<TopItem>
  <Language>C#</Language>
  <OutputFolder>output</OutputFolder>
  <AssemblyToParse>MyApp.dll</AssemblyToParse>
  <ExcludeDefaultTypes>True</ExcludeDefaultTypes>
</TopItem>
```

## Output

The tool will generate code files in the specified output folder. For C++:
- Header files (`.h`)
- Implementation files (`.cpp`)

For C#:
- Source files (`.cs`)

## Troubleshooting

1. **Error: LanguageManager not initialized**
   - This indicates the parser needs proper initialization. Ensure you're using a valid configuration file or that the assembly conversion API is fully implemented.

2. **Error: Assembly file not found**
   - Check that the assembly path is correct and the file exists.

3. **Error: Config file not found**
   - Verify the path to your configuration XML file is correct.

## Notes

- The tool uses the RoslynProvider API for assembly parsing
- Some features may still be under development
- Make sure all dependencies are accessible when parsing assemblies
