using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.Common
{
    public class Util
    {
        public static void WriteFileIfChanged(string fileName, string content)
        {
            bool writeFile = false;
            if (File.Exists(fileName) == false)
            {
                // File doesn't exist, write it
                writeFile = true;
            }
            else
            {
                // File does exist, compare the content
                string oldContent = File.ReadAllText(fileName);
                if (oldContent != content)
                {
                    // Different content, write it...
                    writeFile = true;
                }
            }

            if (writeFile)
            {
                File.WriteAllText(fileName, content);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="collection1"></param>
        /// <param name="collection2"></param>
        /// <param name="nonExactComparison">If true, the test will compare that collection1 parameters can be base classes of collection2 parameters. The comparison doesn't have to be a 100% match.</param>
        /// <returns></returns>
        public static bool CompareParameterDeclaration(IParameterSymbol[] collection1, IParameterSymbol[] collection2, bool nonExactComparison)
        {
            // First handle the case where there is no parameters...
            if ((collection1 == null) || (collection1.Length == 0))
            {
                if ((collection2 == null) || (collection2.Length == 0))
                {
                    return (true);
                }
                return (false);
            }

            int count = collection1.Length;
            if (count != collection2.Length)
            {
                // Not same number of parameters
                return (false);
            }

            int i;
            for (i = 0; i < count; ++i)
            {
                IParameterSymbol parameter1 = collection1[i];
                IParameterSymbol parameter2 = collection2[i];

                // Compare parameter types using Roslyn's SymbolEqualityComparer
                if (!SymbolEqualityComparer.Default.Equals(parameter1.Type, parameter2.Type))
                {
                    // When translated to reference, they are not pointing to the same types...
                    if (nonExactComparison)
                    {
                        // In case the comparison is not exact, let's see if parameter1.Type is base type of parameter2.Type
                        ITypeInfo typeInfo1 = TypeInfoManager.GetTypeInfo(parameter1.Type);
                        ITypeInfo typeInfo2 = TypeInfoManager.GetTypeInfo(parameter2.Type);

                        if ((typeInfo1 != null) && (typeInfo2 != null))
                        {
                            if (typeInfo2.IsBaseType(typeInfo1))
                            {
                                continue;
                            }
                        }
                    }
                    return (false);
                }
            }
            return (true);
        }

        public static IParameterSymbol[] CreateParameterDeclaration(params LocalType[] localTypes)
        {
            if ((localTypes == null) || (localTypes.Length == 0))
            {
                return (null);
            }
            
            IParameterSymbol[] parameters = new IParameterSymbol[localTypes.Length];
            for (int i = 0; i < localTypes.Length; i++)
            {
                // This would require a more complex implementation to create actual IParameterSymbol instances
                // For now, we'll return null since this is a helper method
                // In practice, this would need to be implemented with proper Roslyn symbol creation
                return null;
            }
            return parameters;
        }

        /// <summary>
        /// Gets the corresponding type symbol, if possible.
        /// </summary>
        /// <param name="type">The type to parse.</param>
        /// <returns>The corresponding type symbol, otherwise null.</returns>
        /// <remarks>This function is mainly used in regard to generics as if possible, 
        /// it will resolve the type down to the type reference.
        /// This more reliable than just converting to an ITypeSymbol, as in some cases this is not enough.</remarks>
        public static ITypeSymbol GetCorrespondingTypeSymbol(ITypeSymbol type, out ITypeSymbol resolvedType)
        {
            resolvedType = type;
            
            // First check if it's already a TypeSymbol
            if (type != null)
            {
                return type;
            }

            // For Roslyn, we can directly return the type symbol
            return type;
        }

        public static bool CompareType(ITypeSymbol x, ITypeSymbol y)
        {
            // Use Roslyn's SymbolEqualityComparer for proper type comparison
            return SymbolEqualityComparer.Default.Equals(x, y);
        }

        public static bool CompareTypeSymbol(ITypeSymbol x, ITypeSymbol y)
        {
            // Use Roslyn's SymbolEqualityComparer for proper type comparison
            return SymbolEqualityComparer.Default.Equals(x, y);
        }

        public static StringData CombineStatements(StringData statement, ParsingInfo info)
        {
            if ((info.GetPreStatements() == null) && (info.GetPostStatements() == null))
            {
                // Most of the time, there is no pre and post-statements...
                return (statement);
            }

            if (info.CombineStatementEnabled == false)
            {
                // The combine has been disabled, this is a rare condition
                // So do the test _after_ pre and post statements have been tested
                return (statement);
            }

            // There is either some pre or pro statements
            StringData thisStatement = new StringData();

            if (info.GetPreStatements() != null)
            {
                // Add pre-statements
                foreach (StringData preStatement in info.GetPreStatements())
                {
                    thisStatement.Append(preStatement);
                    thisStatement.AppendSameLine(";\n");
                }
                info.ClearPreStatements();
            }

            // Add the current statement
            thisStatement.Append(statement);

            if (info.GetPostStatements() != null)
            {
                // Add the post-statements
                foreach (StringData postStatement in info.GetPostStatements())
                {
                    thisStatement.Append(postStatement);
                    thisStatement.AppendSameLine(";\n");
                }
                info.ClearPostStatements();
            }
            return (thisStatement);
        }

        public static StringData AppendStatements(StringData statement, StringData[] statements)
        {
            if (statements == null)
            {
                // Most of the time, there is no pre and pos statements...
                return (statement);
            }

            // Add statements
            foreach (StringData preStatement in statements)
            {
                statement.Append(preStatement);
                statement.AppendSameLine(";\n");
            }
            return (statement);
        }

        // Find the corresponding method...
        public static IMethodSymbol FindMethod(ITypeInfo type, string name, IParameterSymbol[] parameters, ITypeSymbol returnType, bool nonExactComparison)
        {
            if (type.GetTypeSymbol() is INamedTypeSymbol namedTypeSymbol)
            {
                foreach (ISymbol member in namedTypeSymbol.GetMembers())
                {
                    if (member is IMethodSymbol method && method.Name == name)
                    {
                        // Compare parameters
                        if (CompareParameterDeclaration(method.Parameters.ToArray(), parameters, nonExactComparison))
                        {
                            // Compare return type if specified
                            if (returnType != null)
                            {
                                if (!SymbolEqualityComparer.Default.Equals(method.ReturnType, returnType))
                                {
                                    continue;
                                }
                            }
                            return method;
                        }
                    }
                }
            }

            // Didn't find it, try the base implementations
            if (type.BaseType != null)
            {
                IMethodSymbol baseMethod = FindMethod(type.BaseType, name, parameters, returnType, nonExactComparison);
                if (baseMethod != null)
                {
                    return (baseMethod);
                }
            }

            // Still not, try now the interfaces
            foreach (ITypeInfo oneInterface in type.UnionOfInterfaces)
            {
                if (object.ReferenceEquals(type, oneInterface))
                {
                    // Don't search recursively for itself...
                    continue;
                }

                // Potentially here we might parse several time the same interfaces
                // if interfaces are deriving from other interfaces
                IMethodSymbol baseMethod = FindMethod(oneInterface, name, parameters, returnType, nonExactComparison);
                if (baseMethod != null)
                {
                    return (baseMethod);
                }
            }
            return (null);
        }

        public static ITypeInfo FindInterfaceDefiningMethod(ITypeInfo type, string name, IParameterSymbol[] parameters, ITypeSymbol returnValue)
        {
            // Search in the current type
            if (type.GetTypeSymbol() is INamedTypeSymbol namedTypeSymbol)
            {
                foreach (ISymbol member in namedTypeSymbol.GetMembers())
                {
                    if (member is IMethodSymbol method && method.Name == name)
                    {
                        // Compare parameters
                        if (CompareParameterDeclaration(method.Parameters.ToArray(), parameters, false))
                        {
                            // Compare return type if specified
                            if (returnValue != null)
                            {
                                if (!SymbolEqualityComparer.Default.Equals(method.ReturnType, returnValue))
                                {
                                    continue;
                                }
                            }
                            return (type);
                        }
                    }
                }
            }

            // Then each sub-interfaces
            foreach (ITypeInfo oneInterface in type.UnionOfInterfaces)
            {
                if (object.ReferenceEquals(type, oneInterface))
                {
                    // Already searched...
                    continue;
                }

                if (oneInterface.GetTypeSymbol() is INamedTypeSymbol interfaceTypeSymbol)
                {
                    foreach (ISymbol member in interfaceTypeSymbol.GetMembers())
                    {
                        if (member is IMethodSymbol method && method.Name == name)
                        {
                            // Compare parameters
                            if (CompareParameterDeclaration(method.Parameters.ToArray(), parameters, false))
                            {
                                // Compare return type if specified
                                if (returnValue != null)
                                {
                                    if (!SymbolEqualityComparer.Default.Equals(method.ReturnType, returnValue))
                                    {
                                        continue;
                                    }
                                }
                                return (oneInterface);
                            }
                        }
                    }
                }
            }
            return (null);
        }

        public static IPropertySymbol FindProperty(ITypeInfo type, string name, IParameterSymbol[] parameters)
        {
            if (type.GetTypeSymbol() is INamedTypeSymbol namedTypeSymbol)
            {
                foreach (ISymbol member in namedTypeSymbol.GetMembers())
                {
                    if (member is IPropertySymbol property && property.Name == name)
                    {
                        // Compare parameters
                        if (CompareParameterDeclaration(property.Parameters.ToArray(), parameters, false))
                        {
                            return property;
                        }
                    }
                }
            }

            // Didn't find it, try the base implementations
            if (type.BaseType != null)
            {
                IPropertySymbol baseProperty = FindProperty(type.BaseType, name, parameters);
                if (baseProperty != null)
                {
                    return (baseProperty);
                }
            }

            // Still not, try now the interfaces
            foreach (ITypeInfo oneInterface in type.UnionOfInterfaces)
            {
                if (object.ReferenceEquals(type, oneInterface))
                {
                    // Don't search recursively for itself
                    continue;
                }
                
                if (oneInterface.GetTypeSymbol() is INamedTypeSymbol interfaceTypeSymbol)
                {
                    foreach (ISymbol member in interfaceTypeSymbol.GetMembers())
                    {
                        if (member is IPropertySymbol property && property.Name == name)
                        {
                            // Compare parameters
                            if (CompareParameterDeclaration(property.Parameters.ToArray(), parameters, false))
                            {
                                return property;
                            }
                        }
                    }
                }
            }

            return (null);
        }

        public static ITypeInfo FindInterfaceDefiningProperty(ITypeInfo type, string name, IParameterSymbol[] parameters)
        {
            if (type.GetTypeSymbol() is INamedTypeSymbol namedTypeSymbol)
            {
                foreach (ISymbol member in namedTypeSymbol.GetMembers())
                {
                    if (member is IPropertySymbol property && property.Name == name)
                    {
                        // Compare parameters
                        if (CompareParameterDeclaration(property.Parameters.ToArray(), parameters, false))
                        {
                            return (type);
                        }
                    }
                }
            }

            // Then each sub-interfaces
            foreach (ITypeInfo oneInterface in type.UnionOfInterfaces)
            {
                if (object.ReferenceEquals(type, oneInterface))
                {
                    // Already searched...
                    continue;
                }
                
                if (oneInterface.GetTypeSymbol() is INamedTypeSymbol interfaceTypeSymbol)
                {
                    foreach (ISymbol member in interfaceTypeSymbol.GetMembers())
                    {
                        if (member is IPropertySymbol property && property.Name == name)
                        {
                            // Compare parameters
                            if (CompareParameterDeclaration(property.Parameters.ToArray(), parameters, false))
                            {
                                return (oneInterface);
                            }
                        }
                    }
                }
            }

            return (null);
        }

        public static bool CanImplicitCast(ITypeInfo srcType, ITypeInfo dstType)
        {
            if (srcType.IsBaseType(dstType))
            {
                return (true);
            }

            // Look for the interfaces...
            if (dstType.Type != ObjectType.INTERFACE)
            {
                // The destination is not an interface, no implicit cast possible
                return (false);
            }

            foreach (ITypeInfo oneInterface in srcType.UnionOfInterfaces)
            {
                if (oneInterface == dstType)
                {
                    // The destination is one of the base interface
                    return (true);
                }
            }
            // Not one of the base interface...
            return (false);
        }

        // It was using ITypeInfo before, now it is using LocalType...
        // The main reason is that the conversion table use all the predefined types that might not be resolved yet (EmbeddedType == null).
        // That happens for example if the assembly doesn't use the type Decimal for example.
        // So instead of having to handle unfinished type / structure (which is never good), we are using LocalType which is always defined
        // correctly.
        // The nice side effect is that LocalType can handle correctly pointers and reference with unsafe code, in case we need this later
        // ITypeInfo can just handle straight type (safe code).

        public static IMethodSymbol FindConversion(LocalType sourceTypeInfo, LocalType destinationTypeInfo)
        {
            if (destinationTypeInfo.IsPrimitiveType == false)
            {
                // The destination type is not even a predefined type, as such, there is no known conversion...
                return (FindNonStandardConversion(sourceTypeInfo, destinationTypeInfo));
            }

            // This logic needs to be reworked for Roslyn
            return (null);
        }

        private static IMethodSymbol FindNonStandardConversion(LocalType sourceType, LocalType destinationType)
        {
            // In Roslyn, we need to search for conversion operators in the type symbols
            ITypeInfo sourceTypeInfo = sourceType.GetTypeInfo();
            ITypeInfo destinationTypeInfo = destinationType.GetTypeInfo();

            // Parse each function for each possible conversion...
            if (sourceTypeInfo != null && sourceTypeInfo.GetTypeSymbol() is INamedTypeSymbol namedTypeSymbol)
            {
                foreach (ISymbol member in namedTypeSymbol.GetMembers())
                {
                    if (member is IMethodSymbol method && 
                        (method.Name == "op_Implicit" || method.Name == "op_Explicit"))
                    {
                        // That's an implicit or explicit conversion, see if it matches the return type...
                        if (destinationType.TypeSymbol != null && SymbolEqualityComparer.Default.Equals(method.ReturnType, destinationType.TypeSymbol))
                        {
                            return (method);
                        }
                    }
                }
            }

            if (destinationTypeInfo != null && destinationTypeInfo.GetTypeSymbol() is INamedTypeSymbol destNamedTypeSymbol)
            {
                foreach (ISymbol member in destNamedTypeSymbol.GetMembers())
                {
                    if (member is IMethodSymbol method && 
                        (method.Name == "op_Implicit" || method.Name == "op_Explicit"))
                    {
                        // That's an implicit or explicit conversion, see if it matches the return type...
                        if (destinationType.TypeSymbol != null && SymbolEqualityComparer.Default.Equals(method.ReturnType, destinationType.TypeSymbol))
                        {
                            return (method);
                        }
                    }
                }
            }

            // Didn't find it, try the base implementations
            if (sourceTypeInfo != null && sourceTypeInfo.BaseType != null)
            {
                IMethodSymbol baseMethod = FindConversion(sourceTypeInfo.BaseType.LocalType, destinationType);
                if (baseMethod != null)
                {
                    return (baseMethod);
                }
            }

            return (null);
        }

        private static IList<LocalType> GetConversionList(LocalType destinationType)
        {
            // In Roslyn, we don't need this conversion table approach
            // This would be better handled by the language-specific conversion logic
            return null;
        }

        private static IList<LocalType> AddToConversionTable(LocalType localType, params LocalType[] listOfConversions)
        {
            // This is not needed in Roslyn approach
            return null;
        }

        private static IDictionary<LocalType, IList<LocalType>> sConversionTable = null;
    }
}