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
    public delegate StringData GenerateExpressionDelegate(SyntaxNode expression, ParsingInfo info);
    public delegate void ParseExpressionDelegate(SyntaxNode expression, ParsingInfo info);

    public interface IExpressionGenerator
    {
        StringData GenerateCode(SyntaxNode expression, ParsingInfo info);

        StringData GenerateCodeAddressDereference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeAddressOf(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeAddressOut(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeAddressReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeAnonymousMethod(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeArgumentList(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeArgumentReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeArrayCreate(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeArrayIndexer(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeAssign(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeBaseReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeBinary(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeCanCast(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeCast(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeCondition(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeDelegateCreate(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeDelegateInvoke(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeEventReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeFieldOf(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeFieldReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeGenericDefault(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeLiteral(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeMemberInitializer(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeMethodInvoke(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeMethodInvokeArguments(SyntaxNode arguments, ParsingInfo info);
        StringData GenerateCodeMethodOf(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeMethodReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeNullCoalescing(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeObjectCreate(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodePropertyIndexer(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodePropertyReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeSizeOf(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeSnippet(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeStackAllocate(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeThisReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeTryCast(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeTypedReferenceCreate(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeTypeOf(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeTypeOfTypedReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeTypeReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeUnary(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeValueOfTypedReference(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeVariableDeclaration(SyntaxNode passedExpression, ParsingInfo info);
        StringData GenerateCodeVariableReference(SyntaxNode passedExpression, ParsingInfo info);

        void ParseExpression(SyntaxNode passedExpression, ParsingInfo info);
        void ParseAddressDereference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseAddressOf(SyntaxNode passedExpression, ParsingInfo info);
        void ParseAddressOut(SyntaxNode passedExpression, ParsingInfo info);
        void ParseAddressReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseAnonymousMethod(SyntaxNode passedExpression, ParsingInfo info);
        void ParseArgumentList(SyntaxNode passedExpression, ParsingInfo info);
        void ParseArgumentReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseArrayCreate(SyntaxNode passedExpression, ParsingInfo info);
        void ParseArrayIndexer(SyntaxNode passedExpression, ParsingInfo info);
        void ParseAssign(SyntaxNode passedExpression, ParsingInfo info);
        void ParseBaseReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseBinary(SyntaxNode passedExpression, ParsingInfo info);
        void ParseBlock(SyntaxNode passedExpression, ParsingInfo info);
        void ParseCanCast(SyntaxNode passedExpression, ParsingInfo info);
        void ParseCast(SyntaxNode passedExpression, ParsingInfo info);
        void ParseCondition(SyntaxNode passedExpression, ParsingInfo info);
        void ParseDelegateCreate(SyntaxNode passedExpression, ParsingInfo info);
        void ParseDelegateInvoke(SyntaxNode passedExpression, ParsingInfo info);
        void ParseEventReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseFieldOf(SyntaxNode passedExpression, ParsingInfo info);
        void ParseFieldReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseGenericDefault(SyntaxNode passedExpression, ParsingInfo info);
        void ParseLiteral(SyntaxNode passedExpression, ParsingInfo info);
        void ParseMemberInitializer(SyntaxNode passedExpression, ParsingInfo info);
        void ParseMethodInvoke(SyntaxNode passedExpression, ParsingInfo info);
        void ParseMethodOf(SyntaxNode passedExpression, ParsingInfo info);
        void ParseMethodReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseNullCoalescing(SyntaxNode passedExpression, ParsingInfo info);
        void ParseObjectCreate(SyntaxNode passedExpression, ParsingInfo info);
        void ParsePropertyIndexer(SyntaxNode passedExpression, ParsingInfo info);
        void ParsePropertyReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseSizeOf(SyntaxNode passedExpression, ParsingInfo info);
        void ParseSnippet(SyntaxNode passedExpression, ParsingInfo info);
        void ParseStackAllocate(SyntaxNode passedExpression, ParsingInfo info);
        void ParseThisReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseTryCast(SyntaxNode passedExpression, ParsingInfo info);
        void ParseTypedReferenceCreate(SyntaxNode passedExpression, ParsingInfo info);
        void ParseTypeOf(SyntaxNode passedExpression, ParsingInfo info);
        void ParseTypeOfTypedReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseTypeReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseUnary(SyntaxNode passedExpression, ParsingInfo info);
        void ParseValueOfTypedReference(SyntaxNode passedExpression, ParsingInfo info);
        void ParseVariableDeclaration(SyntaxNode passedExpression, ParsingInfo info);
        void ParseVariableReference(SyntaxNode passedExpression, ParsingInfo info);
    }
}