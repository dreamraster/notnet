using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;

namespace NotNet.CppRuntime
{
    public class CppTypeInfoFactory : ITypeInfoFactory
    {
        // Interface method - required by ITypeInfoFactory
        public ITypeInfo Create(SyntaxNode typeNode, string fullName)
        {
            return new CppTypeInfo(typeNode, fullName);
        }
        
        // Additional method to create from ITypeSymbol (for compiled assemblies)
        public ITypeInfo Create(ITypeSymbol typeSymbol, string fullName)
        {
            return new CppTypeInfo(typeSymbol, fullName);
        }

        // Old method signature - kept for backward compatibility during migration
        // NOTE: Commented out during Roslyn migration - ITypeReference doesn't exist in Roslyn
        /*
        public ITypeInfo Create(ITypeReference typeReference, string fullName)
        {
            return (new CppTypeInfo(typeReference, fullName));
        }
        */
    }
}