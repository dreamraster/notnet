/*
    NotNet - Copyright (c) 2007 Olivier Nallet & (c) 2010-2025 dreamraster

    Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"),
    to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense,
    and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

    The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
    DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE
    OR OTHER DEALINGS IN THE SOFTWARE.
*/

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Common;
using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.CSharpRuntime
{
    public class CSharpTypeGenerator : ITypeGenerator
    {
        public GeneratedData GenerateCode(SyntaxTree syntaxTree, AssemblyData assemblyData)
        {
            string outputAssemblyName = assemblyData.AssemblyName;

            GeneratedData outputFiles = new GeneratedData();
            mSourceData = new StringData();
            outputFiles.AddFile(assemblyData.AssemblyName + SOURCE_TYPE, mSourceData);

            // Process the syntax tree to generate code
            ProcessSyntaxTree(syntaxTree, assemblyData);
            return (outputFiles);
        }

        public void ProcessSyntaxTree(SyntaxTree syntaxTree, AssemblyData assemblyData)
        {
            // Process all top-level members in the syntax tree
            var root = syntaxTree.GetRoot() as CompilationUnitSyntax;
            if (root == null) return;
            foreach (var member in root.Members)
            {
                if (member is NamespaceDeclarationSyntax namespaceDecl)
                {
                    ProcessNamespace(namespaceDecl, assemblyData);
                }
                else if (member is ClassDeclarationSyntax classDecl)
                {
                    ProcessClass(classDecl, NestedType.NOT_NESTED, assemblyData);
                }
                else if (member is StructDeclarationSyntax structDecl)
                {
                    ProcessStruct(structDecl, NestedType.NOT_NESTED, assemblyData);
                }
                else if (member is InterfaceDeclarationSyntax interfaceDecl)
                {
                    ProcessInterface(interfaceDecl, NestedType.NOT_NESTED, assemblyData);
                }
                else if (member is EnumDeclarationSyntax enumDecl)
                {
                    ProcessEnum(enumDecl, NestedType.NOT_NESTED, assemblyData);
                }
            }
        }

        public void ProcessNamespace(NamespaceDeclarationSyntax namespaceDecl, AssemblyData assemblyData)
        {
            string nameSpace = "namespace " + namespaceDecl.Name.ToString() + "\n";
            mSourceData.Append(nameSpace);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            foreach (var member in namespaceDecl.Members)
            {
                if (member is ClassDeclarationSyntax classDecl)
                {
                    ProcessClass(classDecl, NestedType.NOT_NESTED, assemblyData);
                }
                else if (member is StructDeclarationSyntax structDecl)
                {
                    ProcessStruct(structDecl, NestedType.NOT_NESTED, assemblyData);
                }
                else if (member is InterfaceDeclarationSyntax interfaceDecl)
                {
                    ProcessInterface(interfaceDecl, NestedType.NOT_NESTED, assemblyData);
                }
                else if (member is EnumDeclarationSyntax enumDecl)
                {
                    ProcessEnum(enumDecl, NestedType.NOT_NESTED, assemblyData);
                }
                else if (member is NamespaceDeclarationSyntax nestedNamespace)
                {
                    ProcessNamespace(nestedNamespace, assemblyData);
                }
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessClass(ClassDeclarationSyntax classDecl, NestedType nested, AssemblyData assemblyData)
        {
            string text = "";
            
            // Handle visibility
            if (classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            // Handle abstract, sealed, static
            if (classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.AbstractKeyword)))
                text += "abstract ";
            if (classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.SealedKeyword)))
                text += "sealed ";
            if (classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)))
                text += "static ";

            text += "class " + classDecl.Identifier.ToString();

            // Handle base class and interfaces
            if (classDecl.BaseList != null)
            {
                text += " : ";
                bool first = true;
                foreach (var baseType in classDecl.BaseList.Types)
                {
                    if (!first)
                        text += ", ";
                    first = false;
                    text += baseType.Type.ToString();
                }
            }

            text += "\n";
            mSourceData.Append(text);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            // Process members
            foreach (var member in classDecl.Members)
            {
                ProcessMember(member, assemblyData);
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessStruct(StructDeclarationSyntax structDecl, NestedType nested, AssemblyData assemblyData)
        {
            string text = "";
            
            // Handle visibility
            if (structDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (structDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (structDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (structDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            text += "struct " + structDecl.Identifier.ToString();

            // Handle interfaces
            if (structDecl.BaseList != null)
            {
                text += " : ";
                bool first = true;
                foreach (var baseType in structDecl.BaseList.Types)
                {
                    if (!first)
                        text += ", ";
                    first = false;
                    text += baseType.Type.ToString();
                }
            }

            text += "\n";
            mSourceData.Append(text);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            // Process members
            foreach (var member in structDecl.Members)
            {
                ProcessMember(member, assemblyData);
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessInterface(InterfaceDeclarationSyntax interfaceDecl, NestedType nested, AssemblyData assemblyData)
        {
            string text = "";
            
            // Handle visibility
            if (interfaceDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (interfaceDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (interfaceDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (interfaceDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            text += "interface " + interfaceDecl.Identifier.ToString();

            // Handle interfaces
            if (interfaceDecl.BaseList != null)
            {
                text += " : ";
                bool first = true;
                foreach (var baseType in interfaceDecl.BaseList.Types)
                {
                    if (!first)
                        text += ", ";
                    first = false;
                    text += baseType.Type.ToString();
                }
            }

            text += "\n";
            mSourceData.Append(text);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            // Process members
            foreach (var member in interfaceDecl.Members)
            {
                ProcessMember(member, assemblyData);
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessEnum(EnumDeclarationSyntax enumDecl, NestedType nested, AssemblyData assemblyData)
        {
            string text = "";
            
            // Handle visibility
            if (enumDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (enumDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (enumDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (enumDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            text += "enum " + enumDecl.Identifier.ToString();

            // Handle underlying type
            if (enumDecl.BaseList != null && enumDecl.BaseList.Types.Count > 0)
            {
                text += " : " + enumDecl.BaseList.Types[0].Type.ToString();
            }

            text += "\n";
            mSourceData.Append(text);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            // Process enum members
            foreach (var member in enumDecl.Members)
            {
                mSourceData.Append(member.Identifier.ToString());
                if (member.EqualsValue != null)
                {
                    mSourceData.Append(" = " + member.EqualsValue.Value.ToString());
                }
                mSourceData.Append(",\n");
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessMember(MemberDeclarationSyntax member, AssemblyData assemblyData)
        {
            if (member is FieldDeclarationSyntax fieldDecl)
            {
                ProcessField(fieldDecl);
            }
            else if (member is PropertyDeclarationSyntax propDecl)
            {
                ProcessProperty(propDecl);
            }
            else if (member is MethodDeclarationSyntax methodDecl)
            {
                ProcessMethod(methodDecl);
            }
            else if (member is ConstructorDeclarationSyntax ctorDecl)
            {
                ProcessConstructor(ctorDecl);
            }
            else if (member is EventDeclarationSyntax eventDecl)
            {
                ProcessEvent(eventDecl);
            }
            else if (member is ClassDeclarationSyntax nestedClass)
            {
                ProcessClass(nestedClass, NestedType.NESTED_STANDARD, assemblyData);
            }
            else if (member is StructDeclarationSyntax nestedStruct)
            {
                ProcessStruct(nestedStruct, NestedType.NESTED_STANDARD, assemblyData);
            }
        }

        public void ProcessField(FieldDeclarationSyntax fieldDecl)
        {
            string text = "";
            
            // Handle visibility
            if (fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "private "; // Default visibility

            // Handle static, readonly
            if (fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)))
                text += "static ";
            if (fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ReadOnlyKeyword)))
                text += "readonly ";

            // Handle const
            if (fieldDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ConstKeyword)))
                text += "const ";

            // Add field type and name
            text += fieldDecl.Declaration.Type.ToString() + " ";
            
            // Add variable names
            bool first = true;
            foreach (var variable in fieldDecl.Declaration.Variables)
            {
                if (!first)
                    text += ", ";
                first = false;
                text += variable.Identifier.ToString();
                if (variable.Initializer != null)
                {
                    text += " = " + variable.Initializer.Value.ToString();
                }
            }
            
            text += ";\n";
            mSourceData.Append(text);
        }

        public void ProcessProperty(PropertyDeclarationSyntax propDecl)
        {
            string text = "";
            
            // Handle visibility
            if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            // Handle static, virtual, abstract, override
            if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)))
                text += "static ";
            if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.VirtualKeyword)))
                text += "virtual ";
            if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.AbstractKeyword)))
                text += "abstract ";
            if (propDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.OverrideKeyword)))
                text += "override ";

            // Add property type and name
            text += propDecl.Type.ToString() + " " + propDecl.Identifier.ToString();
            
            text += "\n";
            mSourceData.Append(text);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            // Process accessors
            foreach (var accessor in propDecl.AccessorList.Accessors)
            {
                if (accessor.Kind() == SyntaxKind.GetAccessorDeclaration)
                {
                    mSourceData.Append("get;\n");
                }
                else if (accessor.Kind() == SyntaxKind.SetAccessorDeclaration)
                {
                    mSourceData.Append("set;\n");
                }
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessMethod(MethodDeclarationSyntax methodDecl)
        {
            string text = "";
            
            // Handle visibility
            if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            // Handle static, virtual, abstract, override, unsafe
            if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)))
                text += "static ";
            if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.VirtualKeyword)))
                text += "virtual ";
            if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.AbstractKeyword)))
                text += "abstract ";
            if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.OverrideKeyword)))
                text += "override ";
            if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.UnsafeKeyword)))
                text += "unsafe ";

            // Add return type and method name
            text += methodDecl.ReturnType.ToString() + " " + methodDecl.Identifier.ToString();
            
            // Add parameters
            text += "(";
            bool first = true;
            foreach (var param in methodDecl.ParameterList.Parameters)
            {
                if (!first)
                    text += ", ";
                first = false;
                text += param.ToString();
            }
            text += ")";
            
            // Add generic constraints if any
            if (methodDecl.TypeParameterList != null)
            {
                text += " where " + methodDecl.TypeParameterList.ToString();
            }

            text += "\n";
            mSourceData.Append(text);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            // Process method body if it exists
            if (methodDecl.Body != null)
            {
                mSourceData.Append(methodDecl.Body.ToString());
            }
            else if (methodDecl.ExpressionBody != null)
            {
                mSourceData.Append(" => " + methodDecl.ExpressionBody.ToString());
            }
            else
            {
                mSourceData.Append(";\n");
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessConstructor(ConstructorDeclarationSyntax ctorDecl)
        {
            string text = "";
            
            // Handle visibility
            if (ctorDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (ctorDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (ctorDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (ctorDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            // Add constructor name (same as class name)
            text += ctorDecl.Identifier.ToString();
            
            // Add parameters
            text += "(";
            bool first = true;
            foreach (var param in ctorDecl.ParameterList.Parameters)
            {
                if (!first)
                    text += ", ";
                first = false;
                text += param.ToString();
            }
            text += ")";
            
            text += "\n";
            mSourceData.Append(text);
            mSourceData.Append("{\n");
            ++mSourceData.Indentation;

            // Process constructor body if it exists
            if (ctorDecl.Body != null)
            {
                mSourceData.Append(ctorDecl.Body.ToString());
            }

            --mSourceData.Indentation;
            mSourceData.Append("}\n");
        }

        public void ProcessEvent(EventDeclarationSyntax eventDecl)
        {
            string text = "";
            
            // Handle visibility
            if (eventDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                text += "public ";
            else if (eventDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                text += "private ";
            else if (eventDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                text += "protected ";
            else if (eventDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                text += "internal ";
            else
                text += "public "; // Default visibility

            text += "event " + eventDecl.Type.ToString() + " " + eventDecl.Identifier.ToString();
            text += ";\n";
            mSourceData.Append(text);
        }

        // Interface requires both GenerateCode overloads
        public void GenerateCode(SyntaxNode typeNode, NestedType nested, AssemblyData data)
        {
            // TODO: Implement type node code generation
            // For now, delegate to existing Process methods based on type
            if (typeNode is ClassDeclarationSyntax classDecl)
            {
                ProcessClass(classDecl, nested, data);
            }
            else if (typeNode is StructDeclarationSyntax structDecl)
            {
                ProcessStruct(structDecl, nested, data);
            }
            else if (typeNode is InterfaceDeclarationSyntax interfaceDecl)
            {
                ProcessInterface(interfaceDecl, nested, data);
            }
            else if (typeNode is EnumDeclarationSyntax enumDecl)
            {
                ProcessEnum(enumDecl, nested, data);
            }
        }

        public string GenerateCodeGenericArguments(SyntaxNode genericArguments, NestedType nested)
        {
            // TODO: Handle different generic argument syntax node types
            if (genericArguments is TypeParameterListSyntax typeParams)
            {
                if (typeParams.Parameters.Count == 0)
                {
                    return "";
                }
                string text = "<";
                bool prev = false;
                foreach (var param in typeParams.Parameters)
                {
                    if (prev) text += ", ";
                    text += param.Identifier.Text;
                    prev = true;
                }
                text += ">";
                return text;
            }
            return "";
        }

        public string GenerateCodeGenericArgumentsOld(TypeParameterListSyntax genericArguments, NestedType nested)
        {
            if (genericArguments == null || genericArguments.Parameters.Count == 0)
            {
                return ("");
            }

            // There are some generic parameters... list them
            if (nested == NestedType.NESTED_GENERIC)
            {
                return ("");
            }

            // Add them only if not nested (as the child reproduces parent parameters)
            string text = "<";
            bool firstGeneric = true;
            foreach (var param in genericArguments.Parameters)
            {
                if (firstGeneric == false)
                {
                    text += ", ";
                }
                firstGeneric = false;
                text += param.ToString();
            }
            text += ">";
            return (text);
        }

        public string GenerateCodeGenericConstraints(SyntaxNode genericArguments, NestedType nested)
        {
            // In Roslyn, constraints are on the parent declaration, not on TypeParameterSyntax
            // This method would need the parent TypeDeclarationSyntax to access ConstraintClauses
            // For now, return empty string - constraints should be handled at the declaration level
            if (genericArguments is TypeParameterListSyntax typeParams)
            {
                // TypeParameterSyntax doesn't have ConstraintClauses property in Roslyn
                // Constraints are in the parent TypeDeclarationSyntax.ConstraintClauses
                return "";
            }
            return "";
        }

        public string GenerateCodeGenericConstraintsOld(TypeParameterListSyntax genericArguments, NestedType nested)
        {
            if (genericArguments == null || genericArguments.Parameters.Count == 0)
            {
                return ("");
            }

            // There are some generic parameters... list them
            if (nested == NestedType.NESTED_GENERIC)
            {
                return ("");
            }

            // In Roslyn, TypeParameterSyntax doesn't have ConstraintClauses
            // Constraints are in the parent declaration's ConstraintClauses property
            // This method signature doesn't provide access to the parent declaration
            return "";
        }

        public void GenerateProperty(bool isInterface, SyntaxNode typeInfo, SyntaxNode propertyDeclaration, ObjectType objectType, IDictionary removeMethods, bool wrapper)
        {
            // Implementation would depend on specific property syntax
            // This is a simplified version for Roslyn-based approach
        }

        public string GetMethodModifiers(SyntaxNode typeInfo, SyntaxNode methodDeclaration, ObjectType objectType, out bool abstractMethod)
        {
            abstractMethod = false;
            string text = "";
            
            // Handle visibility
            if (methodDeclaration is MethodDeclarationSyntax methodDecl)
            {
                if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
                    text += "public ";
                else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.PrivateKeyword)))
                    text += "private ";
                else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.ProtectedKeyword)))
                    text += "protected ";
                else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.InternalKeyword)))
                    text += "internal ";
                else
                    text += "public "; // Default visibility

                // Handle abstract, virtual, override, static
                if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.AbstractKeyword)))
                {
                    text += "abstract ";
                    abstractMethod = true;
                }
                else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.VirtualKeyword)))
                {
                    text += "virtual ";
                }
                else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.OverrideKeyword)))
                {
                    text += "override ";
                }
                else if (methodDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)))
                {
                    text += "static ";
                }
            }
            
            return (text);
        }

        public void GenerateCodeMethod(SyntaxNode methodDeclaration, ObjectType objectType, ParsingInfo info)
        {
            // Implementation would depend on specific method syntax
            // This is a simplified version for Roslyn-based approach
        }

        private void FixReflectorBug(SyntaxNode blockStatement, string bodyText, string returnValue)
        {
            // Fixup incorrect reflector behavior...
            // In Roslyn, this would be handled differently
        }

        private static void FixReflectorBug(SyntaxNode blockStatement, string bodyText, string returnValue, StringData data)
        {
            // Fixup incorrect reflector behavior...
            // In Roslyn, this would be handled differently
        }

        public void GenerateCodeEnum(string passedText, SyntaxNode typeInfo)
        {
            // Implementation for enum generation
        }

        public string CreateAnonymousClass(SyntaxNode declaringType)
        {
            Debug.Fail("Not implemented!");
            return (null);
        }
        
        public string AddAnonymousMethod(string className, SyntaxNode returnType, SyntaxNode parameters, StringData methodBody, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
            return (null);
        }
        
        public void AddFieldForAnonymousMethod(string className, string fieldName, string fieldDeclaration)
        {
            Debug.Fail("Not implemented!");
        }
        
        public void GenerateAnonymousClasses()
        {
            Debug.Fail("Not implemented!");
        }

        private const string ATTRIBUTE = "Attribute";
        private const string SOURCE_TYPE = ".cs";

        private StringData mSourceData;
    }
}