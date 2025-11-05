using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;

namespace NotNet.CppRuntime
{
    public static class CppError
    {
        public static void DisplayAbstractGenericMethod(INamedTypeSymbol typeInfo, IMethodSymbol method)
        {
            string errorText = "ERROR CN0100: " + typeInfo.ToDisplayString() + "." + method.Name + " is generic and abstract.\n";
            errorText += "This is incompatible with C++ and we cannot recover.";
            Console.Error.WriteLine(errorText);
        }

        public static void DisplayVirtualGenericMethod(INamedTypeSymbol typeInfo, IMethodSymbol method)
        {
            string warningText = "WARNING CN0101: " + typeInfo.ToDisplayString() + "." + method.Name + " is generic and virtual.\n";
            warningText += "This is incompatible with C++, but we can recover by not marking it virtual. The application's behavior will not be the same as .NET.";
            Console.Out.WriteLine(warningText);
        }
    }
}