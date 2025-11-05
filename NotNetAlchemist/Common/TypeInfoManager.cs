using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.Common
{
    static class TypeInfoManager
    {
        public static ITypeInfo FindTypeInfo(string fullName)
        {
            ITypeInfo value;
            bool found = sAllTypeInfosFullName.TryGetValue(fullName, out value);
            return (value);
        }

        public static ITypeInfo GetTypeInfo(LocalType localType)
        {
            // In Roslyn, we use ITypeSymbol directly
            if (localType.TypeSymbol != null)
            {
                return (GetTypeInfo(localType.TypeSymbol));
            }
            return (null);
        }

        public static ITypeInfo GetTypeInfo(ITypeSymbol typeSymbol)
        {
            if (typeSymbol == null)
            {
                return (null);
            }
            
            ITypeInfo value;
            bool found;

            ++sReentrantCounter;
            if (sReentrantCounter < NUM_MAX_RECURSION)
            {
                // Check if we already have this type symbol
                found = sAllTypeInfosSymbol.TryGetValue(typeSymbol, out value);
                if (found)
                {
                    --sReentrantCounter;
                    return (value);
                }
            }
            
            // Generate full name for the type
            string fullName = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace(".", "::");
            // Remove "global::" prefix if present
            if (fullName.StartsWith("global::"))
            {
                fullName = fullName.Substring(8); // Remove "global::"
            }
            // Ensure it starts with "::" for proper namespace qualification
            if (!fullName.StartsWith("::"))
            {
                fullName = "::" + fullName;
            }
            found = sAllTypeInfosFullName.TryGetValue(fullName, out value);
            if (found)
            {
                --sReentrantCounter;
                return (value);
            }

            --sReentrantCounter;

            // Create new TypeInfo
            TypeInfo typeInfo = new TypeInfo(typeSymbol.Name, fullName);
            typeInfo.TypeSymbol = typeSymbol;
            value = typeInfo;
            
            // Fill in the type info details
            typeInfo.FillInfo(typeSymbol);
            
            sAllTypeInfosFullName.Add(fullName, value);
            sAllTypeInfosSymbol.Add(typeSymbol, value);
            
            return value;
        }

        // Helper method to get ITypeInfo from SyntaxNode (e.g., TypeDeclarationSyntax)
        public static ITypeInfo GetTypeInfo(SyntaxNode typeNode)
        {
            if (typeNode == null)
            {
                return null;
            }

            // Try to get the type symbol from the syntax node
            // This requires a SemanticModel, which should be available through ParsingInfo
            // For now, we'll need to create a TypeInfo from the syntax node directly
            if (typeNode is TypeDeclarationSyntax typeDecl)
            {
                string name = typeDecl.Identifier.ValueText;
                // Build full name from namespace and type name
                var namespaceDecl = typeDecl.Parent as NamespaceDeclarationSyntax;
                string fullName = namespaceDecl != null 
                    ? namespaceDecl.Name.ToString().Replace(".", "::") + "::" + name
                    : name;
                
                // Check if we already have this type
                ITypeInfo existing = FindTypeInfo(fullName);
                if (existing != null)
                {
                    return existing;
                }

                // Create a basic TypeInfo from the syntax node
                TypeInfo typeInfo = new TypeInfo(name, fullName);
                // We'll need to fill in the TypeSymbol later when we have a SemanticModel
                return typeInfo;
            }

            return null;
        }

        public static bool HasImplicitOperator(LocalType localType)
        {
            // In Roslyn, we can check if it's a primitive type directly
            if (localType.TypeSymbol != null)
            {
                // Check if it's a primitive type or string
                if (localType.TypeSymbol is INamedTypeSymbol namedType && 
                    namedType.SpecialType != SpecialType.None &&
                    namedType.SpecialType != SpecialType.System_Object)
                {
                    return (true);
                }
                if (localType.TypeSymbol.ToString() == "System.String")
                {
                    return (true);
                }
            }
            return (false);
        }

        private static int sReentrantCounter = 0;

        #warning    Find a better solution for type comparison...
        private const int NUM_MAX_RECURSION = 4;

        private static IDictionary<ITypeSymbol, ITypeInfo> sAllTypeInfosSymbol = new Dictionary<ITypeSymbol, ITypeInfo>(SymbolEqualityComparer.Default);
        private static IDictionary<string, ITypeInfo> sAllTypeInfosFullName = new Dictionary<string, ITypeInfo>(1000);
        private static readonly ParsingInfo sFakeParsingInfo = new ParsingInfo(null);
    }
}