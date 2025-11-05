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
    public delegate StringData  GenerateStatementDelegate(SyntaxNode statement, ParsingInfo info);
    public delegate void        ParseStatementDelegate(SyntaxNode statement, ParsingInfo info);

    public interface IStatementGenerator
    {
        StringData GenerateCodeForMethod(SyntaxNode statement, ParsingInfo info);

        StringData GenerateCode(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeBlock(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeAttachEvent(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeBreak(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeComment(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeCondition(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeContinue(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeDo(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeExpression(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeFixed(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeForEach(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeFor(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeGoto(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeLabeled(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeLock(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeMemoryCopy(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeMemoryInitialize(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeMethodReturn(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeRemoveEvent(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeSwitch(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeThrowException(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeTryCatchFinally(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeUsing(SyntaxNode statement, ParsingInfo info);
        StringData GenerateCodeWhile(SyntaxNode statement, ParsingInfo info);

        // Parse the statements before any generation...
        // This is used to detect bogus info from Reflector so we can patch them...
        // An example being some goto label with the corresponding label missing.
        // The only known occurence so far corresponds actually to a "continue" in a foreach statement in some particular conditions...
        // Going forward, we might have other issues like this...

        void ParseStatement(SyntaxNode statement, ParsingInfo info);
        void ParseBlock(SyntaxNode statement, ParsingInfo info);
        void ParseAttachEvent(SyntaxNode statement, ParsingInfo info);
        void ParseBreak(SyntaxNode statement, ParsingInfo info);
        void ParseComment(SyntaxNode statement, ParsingInfo info);
        void ParseCondition(SyntaxNode statement, ParsingInfo info);
        void ParseContinue(SyntaxNode statement, ParsingInfo info);
        void ParseDo(SyntaxNode statement, ParsingInfo info);
        void ParseExpression(SyntaxNode statement, ParsingInfo info);
        void ParseFixed(SyntaxNode statement, ParsingInfo info);
        void ParseForEach(SyntaxNode statement, ParsingInfo info);
        void ParseFor(SyntaxNode statement, ParsingInfo info);
        void ParseGoto(SyntaxNode statement, ParsingInfo info);
        void ParseLabeled(SyntaxNode statement, ParsingInfo info);
        void ParseLock(SyntaxNode statement, ParsingInfo info);
        void ParseMemoryCopy(SyntaxNode statement, ParsingInfo info);
        void ParseMemoryInitialize(SyntaxNode statement, ParsingInfo info);
        void ParseMethodReturn(SyntaxNode statement, ParsingInfo info);
        void ParseRemoveEvent(SyntaxNode statement, ParsingInfo info);
        void ParseSwitch(SyntaxNode statement, ParsingInfo info);
        void ParseThrowException(SyntaxNode statement, ParsingInfo info);
        void ParseTryCatchFinally(SyntaxNode statement, ParsingInfo info);
        void ParseUsing(SyntaxNode statement, ParsingInfo info);
        void ParseWhile(SyntaxNode statement, ParsingInfo info);
    }
}