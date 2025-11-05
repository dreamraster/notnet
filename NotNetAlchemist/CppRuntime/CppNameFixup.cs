using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Common;
using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.CppRuntime
{
    public class CppNameFixup : INameFixup
    {

        public CppNameFixup(params string[] keywords)
        {
            // By convention, the user code should not use "__" in the name. (This is being asked by NotNet to avoid any possible conflict)
            // There is no need to add them to the list (there might be some excpetion though, like with macros...)

            // Remember that in C#, the user can prefix a variable with @ and use any C# keyword, so no keyword is "safe"

            // Add the standard 
            AddKeyword("break", "case", "catch", "class", "const", "const_cast", "continue", "default", "delete", "do", "dynamic_cast", "else", "enum", "explicit");
            AddKeyword("extern", "for", "friend", "goto", "if", "inline", "mutable", "namespace", "new", "NULL", "operator");
            AddKeyword("private", "protected", "public", "register", "reinterpret_cast", "return", "signed", "sizeof", "static");
            AddKeyword("static_cast", "struct", "switch", "template", "this", "throw", "try", "typedef", "typename", "union", "unsigned", "using");
            AddKeyword("virtual", "volatile", "while");

            // Also add all the base types (and related)
            // Also note that all the types returned by NotNet are all fully qualified
            // i.e. even void is actually manipulated as ::System::Void
            // This way, if we have a void (either as name or as type), it actually meant @void
            AddKeyword("bool", "char", "double", "false", "float", "int", "long", "short", "true", "void");

            // Add some Microst specific keywords (in reality the list is much longer than that...)
            // We'll have to add some macros as well
            AddKeyword("finally", "asm", "naked");

            // Add some standard macros...
            AddKeyword("stdin", "stdout", "stderr", "__FILE__", "__LINE__", "EOF", "OVERFLOW", "_OVERFLOW");

            // Add som global functions that could be misinterpreted with namespace
            // Currently this is fir example used by Rotor's unit-tests
            AddKeyword("pow");

            AddKeyword(keywords);
        }

        // Interface method - takes SyntaxNode
        public string ConvertMethodName(string methodName, SyntaxNode method, out MethodType methodType)
        {
            // Extract IMethodSymbol from SyntaxNode if possible
            IMethodSymbol methodSymbol = null;
            if (method is MethodDeclarationSyntax methodDecl)
            {
                // Try to get symbol from semantic model if available
                // This will need to be done via ParsingInfo in practice
            }
            else if (method is MemberAccessExpressionSyntax memberAccess)
            {
                // Could be a method access
            }

            // For now, use the method name directly
            return ConvertMethodName(methodName, methodSymbol, out methodType);
        }

        // Internal helper that takes IMethodSymbol
        private string ConvertMethodName(string methodName, IMethodSymbol method, out MethodType methodType)
        {
            if (methodName.StartsWith("op_") == false)
            {
                methodType = MethodType.NORMAL;
                return (GetSafeName(methodName));
            }
            string op = methodName;
            switch (methodName)
            {
                case "op_UnaryPlus":
                case "op_UnaryNegation":
                case "op_LogicalNot":
                case "op_OnesComplement":
                case "op_Increment":
                case "op_Decrement":
                case "op_Addition":
                case "op_Subtraction":
                case "op_Multiply":
                case "op_Division":
                case "op_Modulus":
                case "op_BitwiseAnd":
                case "op_BitwiseOr":
                case "op_ExclusiveOr":
                case "op_LeftShift":
                case "op_RightShift":
                case "op_Equality":
                case "op_Inequality":
                case "op_LessThan":
                case "op_GreaterThan":
                case "op_LessThanOrEqual":
                case "op_GreaterThanOrEqual":
                    methodType = MethodType.OPERATOR;
                    return (op);

                case "op_True":
                    methodType = MethodType.OPERATOR_TRUE;
                    return (op);

                case "op_False":
                    methodType = MethodType.OPERATOR_FALSE;
                    return (op);

                case "op_Explicit":
                    if (method != null)
                    {
                        op = GetConversionMethodName(method);
                    }
                    else
                    {
                        op = GetSafeName(methodName);
                    }
                    methodType = MethodType.OPERATOR_EXPLICIT;
                    return (op);

                case "op_Implicit":
                    if (method != null)
                    {
                        op = GetConversionMethodName(method);
                    }
                    else
                    {
                        op = GetSafeName(methodName);
                    }
                    methodType = MethodType.OPERATOR_IMPLICIT;
                    return (op);
            }

            // If unrecognized operator, use the passed one
            methodType = MethodType.NORMAL;
            return (op);
        }

        // Interface method - takes SyntaxNode
        public string GetConversionMethodName(SyntaxNode method)
        {
            // Try to extract IMethodSymbol from SyntaxNode
            IMethodSymbol methodSymbol = null;
            if (method is MethodDeclarationSyntax methodDecl)
            {
                // In practice, this would need a SemanticModel to resolve the symbol
                // For now, return a basic conversion name
                string methodName = methodDecl.Identifier.Text;
                return GetConversionMethodNameFromName(methodName);
            }
            else if (method is MemberAccessExpressionSyntax memberAccess)
            {
                string methodName = memberAccess.Name?.ToString() ?? "op_Implicit";
                return GetConversionMethodNameFromName(methodName);
            }

            // Fallback
            return GetConversionMethodNameFromName("op_Implicit");
        }

        // Internal helper that takes IMethodSymbol
        private string GetConversionMethodName(IMethodSymbol method)
        {
            if (method == null)
            {
                return GetConversionMethodNameFromName("op_Implicit");
            }

            LocalType type = LanguageManager.LocalTypeManager.GetLocalType(method.ReturnType);
            // Transform the return type in something that can be used in the method name
            // so the implicit operators are differents between return type
            // The return type can potentially return an unsafe pointer / reference, so take care of that as well

            string mangleTypeName;
            ITypeInfo typeInfo = type.GetTypeInfo();
            if (typeInfo != null)
            {
                mangleTypeName = typeInfo.FullNameWithoutGeneric.Replace("::", "__");
            }
            else
            {
                mangleTypeName = type.FullName;
            }
            mangleTypeName = mangleTypeName.Replace("::", "__");
            mangleTypeName = mangleTypeName.Replace(" *", "__P__");
            mangleTypeName = mangleTypeName.Replace("&", "__R__");
            return (GetSafeName(method.Name + mangleTypeName));
        }

        private string GetConversionMethodNameFromName(string methodName)
        {
            // Basic implementation when we don't have the method symbol
            return GetSafeName(methodName + "__CONVERSION__");
        }

        public string UnmangleName(string text)
        {
            return (UnmangleNameEx(text, INVALID_CHAR_FOR_NAME));
        }

        public string UnmangleMethodName(string text, bool extended)
        {
            if (text.StartsWith("<"))
            {
                int index = text.IndexOf('>');
                if (index != -1)
                {
                    string newText = text.Substring(0, index + 1);
                    newText = UnmangleNameEx(newText, EXT_INVALID_CHAR_FOR_NAME);
                    newText += UnmangleNameEx(text.Substring(index + 1), EXT_INVALID_CHAR_FOR_NAME);
                    return (GetSafeName(newText));
                }
                else
                {
                    if (extended)
                    {
                        return (UnmangleNameEx(text, EXT_INVALID_CHAR_FOR_NAME));
                    }
                    else
                    {
                        return (UnmangleName(text));
                    }
                }
            }
            if (extended)
            {
                return (UnmangleNameEx(text, EXT_INVALID_CHAR_FOR_NAME));
            }
            else
            {
                return (GetSafeName(text));
            }
        }

        public string GetSafeName(string name)
        {
            if (mAllKeywords.ContainsKey(name) == false)
            {
                return (name);
            }

            // There is a collision with a keyword, change the name
            // By convention, user should not use name with "__", so this should reduce any possible collision.
            return ("__" + name + "__");
        }

        public string GetSafeFullName(string fullName)
        {
            // Remove "global::" prefix if present
            if (fullName.StartsWith("global::"))
            {
                fullName = fullName.Substring(8);
            }
            // Ensure it starts with "::" for proper namespace qualification
            if (!fullName.StartsWith("::") && !string.IsNullOrEmpty(fullName))
            {
                fullName = "::" + fullName;
            }
            
            string[] split = fullName.Split(sSplitPattern, StringSplitOptions.None);
            int length = split.Length;
            StringBuilder builder = new StringBuilder(fullName.Length);
            for (int i = 0; i < length; ++i)
            {
                if (string.IsNullOrEmpty(split[i]))
                {
                    continue; // Skip empty parts (e.g., from leading "::")
                }
                string subString = GetSafeName(split[i]);
                if (builder.Length > 0)
                {
                    builder.Append("::");
                }
                builder.Append(subString);
            }
            // Ensure result starts with ::
            string result = builder.ToString();
            if (!result.StartsWith("::") && !string.IsNullOrEmpty(result))
            {
                result = "::" + result;
            }
            return (result);
        }

        private string UnmangleNameEx(string text, char[] invalidChars)
        {
            int index = text.IndexOfAny(invalidChars);
            if (index == -1)
            {
                return (GetSafeName(text));
            }

            // We replace only if we found at least one invalid character
            foreach (char invalidCharacter in invalidChars)
            {
                text = text.Replace(invalidCharacter, VALID_CHARACTER);
            }
            return (GetSafeName(text));
        }

        protected void AddKeyword(params string[] keywords)
        {
            foreach (string oneKeyword in keywords)
            {
                mAllKeywords.Add(oneKeyword, null);
            }
        }

        private static char[] INVALID_CHAR_FOR_NAME = new char[] { '<', '>', '{', '}', '-', '$', '=', '.', ' ' };
        private static char[] EXT_INVALID_CHAR_FOR_NAME = new char[] { '<', '>', '{', '}', '-', '$', '.', '=', ',', ' ' };
        private static char VALID_CHARACTER = '_';
        private static string[] sSplitPattern = new string[] { "::" };
        protected IDictionary<string, object> mAllKeywords = new Dictionary<string, object>();
    }
}