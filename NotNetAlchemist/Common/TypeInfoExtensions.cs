using System;
using Microsoft.CodeAnalysis;
using NotNet.Interfaces;

namespace NotNet.Common
{
    /// <summary>
    /// Extension methods to help access TypeSymbol from ITypeInfo
    /// </summary>
    public static class TypeInfoExtensions
    {
        /// <summary>
        /// Gets the ITypeSymbol from an ITypeInfo if available
        /// </summary>
        public static ITypeSymbol? GetTypeSymbol(this ITypeInfo typeInfo)
        {
            if (typeInfo is TypeInfo ti)
            {
                return ti.TypeSymbol;
            }
            if (typeInfo is CppRuntime.CppTypeInfo cppTi)
            {
                return cppTi.LocalType?.TypeSymbol;
            }
            if (typeInfo is CSharpRuntime.CSharpTypeInfo csTi)
            {
                return csTi.LocalType?.TypeSymbol;
            }
            // Try through LocalType
            return typeInfo.LocalType?.TypeSymbol;
        }
    }
}

