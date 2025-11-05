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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Common;

namespace NotNet.Interfaces
{
    public interface IReferenceGenerator
    {
        StringData GenerateCodeMethodReference(SyntaxNode methodReference, ParsingInfo info);
        StringData GenerateCodeTypeReference(SyntaxNode typeReference, ParsingInfo info);
        String     GenerateCodeTypeReferenceAsString(SyntaxNode typeReference, ParsingInfo info);
        StringData GenerateCodeType(SyntaxNode type, ParsingInfo info);
        String     GenerateCodeTypeAsString(SyntaxNode type, ParsingInfo info);
        StringData GenerateCodeTypeWithPostfix(SyntaxNode type, ParsingInfo info);
        StringData GenerateCodeVariableDeclaration(SyntaxNode variableDeclaration, ParsingInfo info);
        StringData GenerateCodeVariableReference(SyntaxNode variableReference);
        StringData GenerateCodeFieldReference(SyntaxNode fieldReference, ParsingInfo info);
        StringData GenerateCodeFieldDeclaration(SyntaxNode fieldDeclaration, ParsingInfo info);
        StringData GenerateCodeEnumDeclaration(SyntaxNode fieldDeclaration, ParsingInfo info);
        StringData GenerateCodePropertyDeclaration(SyntaxNode propertyDeclaration, ParsingInfo info, out string returnValue);
        StringData GenerateCodePropertyDeclarationName(SyntaxNode propertyDeclaration, ParsingInfo info);
        StringData GenerateCodePropertyDeclarationParameters(SyntaxNode propertyDeclaration, ParsingInfo info);
        string GenerateCodeParameterDeclaration(SyntaxNode parameterDeclarations, ParsingInfo info);
        StringData GenerateCodeParameterDeclarationCollection(SyntaxNode parameterDeclarations, ParsingInfo info);
        StringData GenerateCodeParameterCollection(SyntaxNode parameterDeclarations, ParsingInfo info);
        StringData GenerateCodeParameterReference(SyntaxNode parameterReference);
        StringData GenerateCodePropertyReference(SyntaxNode propertyReference);
        StringData GenerateCodeEventReference(SyntaxNode eventReference);
        StringData GenerateCodeEventDeclaration(SyntaxNode eventDeclaration, ParsingInfo info);
        StringData GenerateCodeMemberReference(SyntaxNode memberReference, ParsingInfo info);
//        string GetInstancePostfix();
    }
}