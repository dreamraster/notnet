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
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Common;
using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.CSharpRuntime
{
    public class CSharpReferenceGenerator : IReferenceGenerator
    {
        public StringData GenerateCodeMethodReference(SyntaxNode methodReference, ParsingInfo info)
        {
            // TODO: Implement using Roslyn SyntaxNode and SemanticModel
            // For now, return a basic stub implementation
            if (methodReference is MemberAccessExpressionSyntax memberAccess)
            {
                string methodName = memberAccess.Name.ToString();
                methodName = LanguageManager.NameFixup.UnmangleMethodName(methodName, false);
                return new StringData(methodName);
            }
            // Fallback - try to get identifier
            var identifier = methodReference.ChildNodes().OfType<IdentifierNameSyntax>().FirstOrDefault();
            string name = identifier?.Identifier.Text ?? methodReference.ToString();
            return new StringData(LanguageManager.NameFixup.UnmangleMethodName(name, false));
        }

        public StringData GenerateCodeTypeReference(SyntaxNode typeReference, ParsingInfo info)
        {
            // TODO: Implement using Roslyn SyntaxNode and SemanticModel
            StringData data = new StringData();
            string typeName = typeReference.ToString();
            
            if (typeName == "System.Void")
            {
                data.Replace("void");
            }
            else
            {
                data.AppendSameLine(typeName);
            }
            
            // Get the type symbol from SemanticModel if available
            var semanticModel = info?.SemanticModel;
            if (semanticModel != null)
            {
                var typeSymbol = semanticModel.GetTypeInfo(typeReference).Type;
                if (typeSymbol != null)
                {
                    data.LocalType = LanguageManager.LocalTypeManager.GetLocalType(typeSymbol);
                }
            }
            return (data);
        }

        public String GenerateCodeTypeReferenceAsString(SyntaxNode typeReference, ParsingInfo info)
        {
            return (GenerateCodeTypeReference(typeReference, info).Text);
        }

        public StringData GenerateCodeType(SyntaxNode type, ParsingInfo info)
        {
            // TODO: Implement using Roslyn SyntaxNode and SemanticModel
            string typeName = type.ToString();
            StringData data = new StringData(typeName);
            
            var semanticModel = info?.SemanticModel;
            if (semanticModel != null)
            {
                var typeSymbol = semanticModel.GetTypeInfo(type).Type;
                if (typeSymbol != null)
                {
                    data.LocalType = LanguageManager.LocalTypeManager.GetLocalType(typeSymbol);
                }
            }
            return (data);
        }

        public String GenerateCodeTypeAsString(SyntaxNode type, ParsingInfo info)
        {
            return (type.ToString());
        }

        public StringData GenerateCodeTypeWithPostfix(SyntaxNode type, ParsingInfo info)
        {
            // No postfix in C# - regardless of the ObjectType...
            return (GenerateCodeType(type, info));
        }

        public StringData GenerateCodeVariableDeclaration(SyntaxNode variableDeclaration, ParsingInfo info)
        {
            // TODO: Implement using Roslyn VariableDeclarationSyntax
            if (variableDeclaration is VariableDeclarationSyntax varDecl)
            {
                StringData data = GenerateCodeType(varDecl.Type, info);
                if (varDecl.Variables.Count > 0)
                {
                    data.Append(" ");
                    data.Append(varDecl.Variables[0].Identifier.Text);
                }
                return data;
            }
            return new StringData(variableDeclaration.ToString());
        }

        public StringData GenerateCodeVariableReference(SyntaxNode variableReference)
        {
            // TODO: Implement using Roslyn IdentifierNameSyntax or MemberAccessExpressionSyntax
            if (variableReference is IdentifierNameSyntax identifier)
            {
                return new StringData(identifier.Identifier.Text);
            }
            return new StringData(variableReference.ToString());
        }

        public StringData GenerateCodeFieldReference(SyntaxNode fieldReference, ParsingInfo info)
        {
            // TODO: Implement using Roslyn MemberAccessExpressionSyntax
            string fieldName = fieldReference.ToString();
            if (fieldReference is MemberAccessExpressionSyntax memberAccess)
            {
                fieldName = memberAccess.Name.ToString();
            }
            fieldName = LanguageManager.NameFixup.UnmangleName(fieldName);
            StringData data = new StringData(fieldName);
            return (data);
        }

        public StringData GenerateCodeFieldDeclaration(SyntaxNode fieldDeclaration, ParsingInfo info)
        {
            // TODO: Implement using Roslyn FieldDeclarationSyntax
            if (fieldDeclaration is FieldDeclarationSyntax fieldDecl)
            {
                StringData data = GenerateCodeType(fieldDecl.Declaration.Type, info);
                if (fieldDecl.Declaration.Variables.Count > 0)
                {
                    data.AppendSameLine(" ");
                    string fieldName = LanguageManager.NameFixup.UnmangleName(fieldDecl.Declaration.Variables[0].Identifier.Text);
                    data.AppendSameLine(fieldName);
                    if (fieldDecl.Declaration.Variables[0].Initializer != null)
                    {
                        data.AppendSameLine(" = ");
                        data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(fieldDecl.Declaration.Variables[0].Initializer.Value, info));
                    }
                }
                return data;
            }
            return new StringData(fieldDeclaration.ToString());
        }

        public StringData GenerateCodeEnumDeclaration(SyntaxNode fieldDeclaration, ParsingInfo info)
        {
            // TODO: Implement using Roslyn EnumMemberDeclarationSyntax
            if (fieldDeclaration is EnumMemberDeclarationSyntax enumMember)
            {
                string fieldName = LanguageManager.NameFixup.UnmangleName(enumMember.Identifier.Text);
                StringData data = new StringData(fieldName);
                if (enumMember.EqualsValue != null)
                {
                    data.AppendSameLine(" = ");
                    data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(enumMember.EqualsValue.Value, info));
                }
                return data;
            }
            return new StringData(fieldDeclaration.ToString());
        }

        public StringData GenerateCodePropertyDeclaration(SyntaxNode propertyDeclaration, ParsingInfo info, out string returnValue)
        {
            // TODO: Implement using Roslyn PropertyDeclarationSyntax or IndexerDeclarationSyntax
            returnValue = "";
            if (propertyDeclaration is PropertyDeclarationSyntax propDecl)
            {
                StringData data = GenerateCodeType(propDecl.Type, info);
                returnValue = data.Text;
                data.AppendSameLine(" ");
                data.AppendSameLine(propDecl.Identifier.Text);
                return data;
            }
            else if (propertyDeclaration is IndexerDeclarationSyntax indexerDecl)
            {
                StringData data = GenerateCodeType(indexerDecl.Type, info);
                returnValue = data.Text;
                data.AppendSameLine(" this[");
                data.AppendSameLine(GenerateCodeParameterDeclarationCollection(indexerDecl.ParameterList, info));
                data.AppendSameLine("]");
                return data;
            }
            returnValue = "";
            return new StringData(propertyDeclaration.ToString());
        }

        public StringData GenerateCodePropertyDeclarationName(SyntaxNode propertyDeclaration, ParsingInfo info)
        {
            // TODO: Implement using Roslyn PropertyDeclarationSyntax
            if (propertyDeclaration is PropertyDeclarationSyntax propDecl)
            {
                return new StringData(propDecl.Identifier.Text);
            }
            return new StringData();
        }

        public StringData GenerateCodePropertyDeclarationParameters(SyntaxNode propertyDeclaration, ParsingInfo info)
        {
            // TODO: Implement using Roslyn IndexerDeclarationSyntax
            if (propertyDeclaration is IndexerDeclarationSyntax indexerDecl)
            {
                return GenerateCodeParameterDeclarationCollection(indexerDecl.ParameterList, info);
            }
            return new StringData();
        }

        public string GenerateCodeParameterDeclaration(SyntaxNode parameterDeclarations, ParsingInfo info)
        {
            // TODO: Implement using Roslyn ParameterSyntax
            if (parameterDeclarations is ParameterSyntax param)
            {
                string text = GenerateCodeType(param.Type, info).Text;
                if (param.Identifier != null && !param.Identifier.IsKind(SyntaxKind.None))
                {
                    text += " ";
                    text += LanguageManager.NameFixup.UnmangleName(param.Identifier.Text);
                }
                return text;
            }
            return parameterDeclarations.ToString();
        }

        public StringData GenerateCodeParameterDeclarationCollection(SyntaxNode parameterDeclarations, ParsingInfo info)
        {
            // TODO: Implement using Roslyn ParameterListSyntax or BaseParameterListSyntax
            string text = "";
            IEnumerable<ParameterSyntax> parameters = null;

            if (parameterDeclarations is ParameterListSyntax paramList)
            {
                parameters = paramList.Parameters;
            }
            else if (parameterDeclarations is BracketedParameterListSyntax bracketedParamList)
            {
                parameters = bracketedParamList.Parameters;
            }

            if (parameters != null)
            {
                bool prev = false;
                foreach (var parameter in parameters)
                {
                    if (prev) text += ", ";
                    text += GenerateCodeParameterDeclaration(parameter, info);
                    prev = true;
                }
            }
            return new StringData(text);
        }

        public StringData GenerateCodeParameterCollection(SyntaxNode parameterDeclarations, ParsingInfo info)
        {
            // TODO: Implement using Roslyn ParameterListSyntax
            string text = "";
            IEnumerable<ParameterSyntax> parameters = null;

            if (parameterDeclarations is ParameterListSyntax paramList)
            {
                parameters = paramList.Parameters;
            }
            else if (parameterDeclarations is BracketedParameterListSyntax bracketedParamList)
            {
                parameters = bracketedParamList.Parameters;
            }

            if (parameters != null)
            {
                bool prev = false;
                foreach (var parameter in parameters)
                {
                    if (prev) text += ", ";
                    if (parameter.Identifier != null && !parameter.Identifier.IsKind(SyntaxKind.None))
                    {
                        text += " ";
                        text += LanguageManager.NameFixup.UnmangleName(parameter.Identifier.Text);
                    }
                    else
                    {
                        Debug.Fail("With this function, we should not be here otherwise it is meaningless...");
                    }
                    prev = true;
                }
            }
            return new StringData(text);
        }

        public StringData GenerateCodeParameterReference(SyntaxNode parameterReference)
        {
            // TODO: Implement using Roslyn IdentifierNameSyntax
            if (parameterReference is IdentifierNameSyntax identifier)
            {
                string parameterName = LanguageManager.NameFixup.UnmangleName(identifier.Identifier.Text);
                return new StringData(parameterName);
            }
            return new StringData(parameterReference.ToString());
        }

        public StringData GenerateCodePropertyReference(SyntaxNode propertyReference)
        {
            // TODO: Implement using Roslyn MemberAccessExpressionSyntax
            if (propertyReference is MemberAccessExpressionSyntax memberAccess)
            {
                return new StringData(memberAccess.Name.ToString());
            }
            return new StringData(propertyReference.ToString());
        }

        public StringData GenerateCodeEventReference(SyntaxNode eventReference)
        {
            // TODO: Implement using Roslyn MemberAccessExpressionSyntax
            if (eventReference is MemberAccessExpressionSyntax memberAccess)
            {
                return new StringData(memberAccess.Name.ToString());
            }
            return new StringData(eventReference.ToString());
        }

        public StringData GenerateCodeEventDeclaration(SyntaxNode eventDeclaration, ParsingInfo info)
        {
            // TODO: Implement using Roslyn EventDeclarationSyntax
            if (eventDeclaration is EventDeclarationSyntax eventDecl)
            {
                StringData data = new StringData("event ");
                data.AppendSameLine(GenerateCodeTypeReference(eventDecl.Type, info));
                data.AppendSameLine(" ");
                data.AppendSameLine(eventDecl.Identifier.Text);
                return data;
            }
            return new StringData(eventDeclaration.ToString());
        }

        public StringData GenerateCodeMemberReference(SyntaxNode memberReference, ParsingInfo info)
        {
            // TODO: Implement using Roslyn MemberAccessExpressionSyntax
            if (memberReference is MemberAccessExpressionSyntax memberAccess)
            {
                return new StringData(memberAccess.Name.ToString());
            }
            else if (memberReference is IdentifierNameSyntax identifier)
            {
                return new StringData(identifier.Identifier.Text);
            }
            return new StringData(memberReference.ToString());
        }
    }
}