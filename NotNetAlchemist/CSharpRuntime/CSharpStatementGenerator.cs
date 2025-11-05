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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Common;
using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.CSharpRuntime
{
    public class CSharpStatementGenerator : IStatementGenerator
    {
        public StringData GenerateCodeForMethod(SyntaxNode statement, ParsingInfo info)
        {
            if (info.Labels != null)
            {
                // Delete previous labels from a previous method
                info.Labels.Clear();
            }
            // First do a pre-parsing...
            ParseStatement(statement, info);
            // Then do the code generation...
            return (GenerateCode(statement, info));
        }

        public StringData GenerateCode(SyntaxNode statement, ParsingInfo info)
        {
            info.ResetBetweenStatements();

            if (statement == null)
            {
                return (new StringData());
            }

            // Try to use the cache first
            // Get the type of the statement (i.e. the implementation)
            Type statementType = statement.GetType();
            // See if there is a corresponding delegate for this type...
            GenerateStatementDelegate del;
            bool foundIt = sDelegates.TryGetValue(statementType, out del);
            if (foundIt)
            {
                // Yes, invoke it
                return (del(statement, info));
            }

            // There was no corresponding delegate, do the slow comparison
            // At the same time, it will populate the hashtable for the next time...

            del = null;

            // Handle Roslyn syntax nodes
            if (statement is BlockSyntax)
            {
                del = GenerateCodeBlock;
            }
            else if (statement is BreakStatementSyntax)
            {
                del = GenerateCodeBreak;
            }
            // CommentSyntax doesn't exist in Roslyn - comments are SyntaxTrivia, not statements
            // else if (statement is CommentSyntax)
            // {
            //     del = GenerateCodeComment;
            // }
            else if (statement is IfStatementSyntax)
            {
                del = GenerateCodeCondition;
            }
            else if (statement is ContinueStatementSyntax)
            {
                del = GenerateCodeContinue;
            }
            else if (statement is DoStatementSyntax)
            {
                del = GenerateCodeDo;
            }
            else if (statement is ExpressionStatementSyntax)
            {
                del = GenerateCodeExpression;
            }
            else if (statement is FixedStatementSyntax)
            {
                del = GenerateCodeFixed;
            }
            else if (statement is ForEachStatementSyntax)
            {
                del = GenerateCodeForEach;
            }
            else if (statement is ForStatementSyntax)
            {
                del = GenerateCodeFor;
            }
            else if (statement is GotoStatementSyntax)
            {
                del = GenerateCodeGoto;
            }
            else if (statement is LabeledStatementSyntax)
            {
                del = GenerateCodeLabeled;
            }
            else if (statement is LockStatementSyntax)
            {
                del = GenerateCodeLock;
            }
            else if (statement is ReturnStatementSyntax)
            {
                del = GenerateCodeMethodReturn;
            }
            else if (statement is SwitchStatementSyntax)
            {
                del = GenerateCodeSwitch;
            }
            else if (statement is ThrowStatementSyntax)
            {
                del = GenerateCodeThrowException;
            }
            else if (statement is TryStatementSyntax)
            {
                del = GenerateCodeTryCatchFinally;
            }
            else if (statement is UsingStatementSyntax)
            {
                del = GenerateCodeUsing;
            }
            else if (statement is WhileStatementSyntax)
            {
                del = GenerateCodeWhile;
            }

            Debug.Assert(del != null, "The delegate should be set!");
            // Add the delegate on the hashtable to optimize the next time
            sDelegates[statementType] = del;
            return (del(statement, info));
        }


        public StringData GenerateCodeBlock(SyntaxNode statement, ParsingInfo info)
        {
            BlockSyntax blockStatement = (BlockSyntax)statement;
            StringData data = new StringData();
            data.Append("{\n");
            ++data.Indentation;
            foreach (StatementSyntax childStatement in blockStatement.Statements)
            {
                data.Append(GenerateCode(childStatement, info));
            }
            --data.Indentation;
            data.Append("}\n");
            return (data);
        }

        public StringData GenerateCodeAttachEvent(SyntaxNode statement, ParsingInfo info)
        {
            // Not implemented in Roslyn version - would require semantic analysis
            Debug.Fail("Not implemented!");
            return (null);
        }

        public StringData GenerateCodeBreak(SyntaxNode statement, ParsingInfo info)
        {
            BreakStatementSyntax breakStatement = (BreakStatementSyntax)statement;
            StringData data = new StringData("break;\n");
            return (data);
        }

        public StringData GenerateCodeComment(SyntaxNode statement, ParsingInfo info)
        {
            // CommentSyntax doesn't exist in Roslyn - comments are SyntaxTrivia, not statements
            // This method may not be called if CommentSyntax check is removed
            StringData data = new StringData("// ");
            data.AppendSameLine(statement.ToString());
            data.AppendSameLine("\n");
            return (data);
        }

        public StringData GenerateCodeCondition(SyntaxNode statement, ParsingInfo info)
        {
            IfStatementSyntax conditionStatement = (IfStatementSyntax)statement;
            StringData data = new StringData("if (");
            data.Append(LanguageManager.ExpressionGenerator.GenerateCode(conditionStatement.Condition, info));
            data.Append(")\n");
            data.Append(GenerateCode(conditionStatement.Statement, info));

            if (conditionStatement.Else != null)
            {
                data.Append("else\n");
                data.Append(GenerateCode(conditionStatement.Else.Statement, info));
            }
            return (data);
        }

        public StringData GenerateCodeContinue(SyntaxNode statement, ParsingInfo info)
        {
            ContinueStatementSyntax continueStatement = (ContinueStatementSyntax)statement;
            StringData data = new StringData("continue;\n");
            return (data);
        }

        public StringData GenerateCodeDo(SyntaxNode statement, ParsingInfo info)
        {
            DoStatementSyntax doStatement = (DoStatementSyntax)statement;
            StringData data = new StringData("do\n");
            data.Append(GenerateCode(doStatement.Statement, info));
            data.Append("while (");
            data.Append(LanguageManager.ExpressionGenerator.GenerateCode(doStatement.Condition, info));
            data.Append(");\n");
            return (data);
        }

        public StringData GenerateCodeExpression(SyntaxNode statement, ParsingInfo info)
        {
            ExpressionStatementSyntax expressionStatement = (ExpressionStatementSyntax)statement;
            StringData data = LanguageManager.ExpressionGenerator.GenerateCode(expressionStatement.Expression, info);
            data.Append(";\n");
            return (data);
        }

        public StringData GenerateCodeFixed(SyntaxNode statement, ParsingInfo info)
        {
            FixedStatementSyntax fixedStatement = (FixedStatementSyntax)statement;
            StringData data = new StringData("fixed (");
            // FixedStatementSyntax has Declaration, not Expression in Roslyn
            data.AppendSameLine(fixedStatement.Declaration.ToString());
            // The expression/initializer is in the VariableDeclarator's initializer
            if (fixedStatement.Declaration.Variables.Count > 0 && fixedStatement.Declaration.Variables[0].Initializer != null)
            {
                data.AppendSameLine(" = ");
                data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(fixedStatement.Declaration.Variables[0].Initializer.Value, info).Text);
            }
            data.AppendSameLine(")\n");
            data.Append(GenerateCode(fixedStatement.Statement, info));
            info.UnsafeMethod = true; // Fixed implies unsafe code...
            return (data);
        }

        public StringData GenerateCodeForEach(SyntaxNode statement, ParsingInfo info)
        {
            ForEachStatementSyntax forEachStatement = (ForEachStatementSyntax)statement;
            StringData data = new StringData("foreach (");
            data.AppendSameLine(forEachStatement.Type.ToString());
            data.AppendSameLine(" ");
            data.AppendSameLine(forEachStatement.Identifier.ToString());
            data.AppendSameLine(" in ");
            data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(forEachStatement.Expression, info).Text);
            data.AppendSameLine(")\n");
            data.Append(GenerateCode(forEachStatement.Statement, info));
            return (data);
        }

        public StringData GenerateCodeFor(SyntaxNode statement, ParsingInfo info)
        {
            ForStatementSyntax forStatement = (ForStatementSyntax)statement;
            StringData data = new StringData("for (");
            
            // Handle initializer
            if (forStatement.Declaration != null)
            {
                data.AppendSameLine(forStatement.Declaration.ToString());
                data.AppendSameLine(" ; ");
            }
            else if (forStatement.Initializers.Count > 0)
            {
                bool first = true;
                foreach (var init in forStatement.Initializers)
                {
                    if (!first)
                        data.AppendSameLine(", ");
                    first = false;
                    data.AppendSameLine(init.ToString());
                }
                data.AppendSameLine(" ; ");
            }
            else
            {
                data.AppendSameLine(" ; ");
            }
            
            // Condition
            if (forStatement.Condition != null)
            {
                data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(forStatement.Condition, info).Text);
            }
            data.AppendSameLine(" ; ");

            // Incrementors
            if (forStatement.Incrementors.Count > 0)
            {
                bool first = true;
                foreach (var inc in forStatement.Incrementors)
                {
                    if (!first)
                        data.AppendSameLine(", ");
                    first = false;
                    data.AppendSameLine(inc.ToString());
                }
            }
            
            data.AppendSameLine(")\n");
            data.Append(GenerateCode(forStatement.Statement, info));
            return (data);
        }

        public StringData GenerateCodeGoto(SyntaxNode statement, ParsingInfo info)
        {
            GotoStatementSyntax gotoStatement = (GotoStatementSyntax)statement;
            StringData data;
            if ((info.Labels == null) || (info.Labels.ContainsKey(gotoStatement.ToString()) == false))
            {
                // This is a reflector bug here...
                // It gives a goto statement to a a label that doesn't exist...
                // For the moment, the only known case is a "continue" in some foreach construction
                // Assume this the occurence that we are solving...
                data = new StringData("continue;\n");
            }
            else
            {
                data = new StringData("goto ");
                data.Append(gotoStatement.ToString());
                data.Append(";\n");
            }
            return (data);
        }

        public StringData GenerateCodeLabeled(SyntaxNode statement, ParsingInfo info)
        {
            LabeledStatementSyntax labeledStatement = (LabeledStatementSyntax)statement;
            StringData data = new StringData(labeledStatement.Identifier.ToString());
            if (labeledStatement.Statement != null)
            {
                data.Append(":\n");
                data.Append(GenerateCode(labeledStatement.Statement, info));
            }
            else
            {
                // No statement, make sure we have a fake statement otherwise it is considered as incorrect syntax
                // Comment in C#, we should not be able to have this case but because of the Reflector decompilation
                // This case can happen...
                data.Append(":;\n");
            }
            return (data);
        }

        public StringData GenerateCodeLock(SyntaxNode statement, ParsingInfo info)
        {
            LockStatementSyntax lockStatement = (LockStatementSyntax)statement;
            StringData data = new StringData("lock (");
            data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(lockStatement.Expression, info).Text);
            data.AppendSameLine(")\n");
            data.Append(GenerateCode(lockStatement.Statement, info));
            return (data);
        }

        public StringData GenerateCodeMemoryCopy(SyntaxNode statement, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
            return (null);
        }

        public StringData GenerateCodeMemoryInitialize(SyntaxNode statement, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
            return (null);
        }

        public StringData GenerateCodeMethodReturn(SyntaxNode statement, ParsingInfo info)
        {
            ReturnStatementSyntax methodReturn = (ReturnStatementSyntax)statement;
            StringData data;
            if (methodReturn.Expression != null)
            {
                data = new StringData("return (");
                StringData returnedValue = LanguageManager.ExpressionGenerator.GenerateCode(methodReturn.Expression, info);
                // In Roslyn, we don't have the same casting logic as Reflector
                data.AppendSameLine(returnedValue);
                data.AppendSameLine(");\n");
            }
            else
            {
                data = new StringData("return;\n");
            }
            return (data);
        }

        public StringData GenerateCodeRemoveEvent(SyntaxNode statement, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
            return (null);
        }

        public StringData GenerateCodeSwitch(SyntaxNode statement, ParsingInfo info)
        {
            SwitchStatementSyntax switchStatement = (SwitchStatementSyntax)statement;
            StringData data = new StringData("switch (");
            data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(switchStatement.Expression, info).Text);
            data.Append(")\n");
            data.Append("{\n");
            ++data.Indentation;
            
            foreach (SwitchSectionSyntax section in switchStatement.Sections)
            {
                foreach (SwitchLabelSyntax label in section.Labels)
                {
                    if (label is CaseSwitchLabelSyntax caseLabel)
                    {
                        data.Append("case ");
                        data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(caseLabel.Value, info).Text);
                        data.Append(":\n");
                    }
                    else if (label is DefaultSwitchLabelSyntax)
                    {
                        data.Append("default:\n");
                    }
                }
                
                foreach (StatementSyntax stmt in section.Statements)
                {
                    data.Append(GenerateCode(stmt, info));
                }
            }
            
            --data.Indentation;
            data.Append("}\n");
            return (data);
        }

        public StringData GenerateCodeThrowException(SyntaxNode statement, ParsingInfo info)
        {
            ThrowStatementSyntax throwStatement = (ThrowStatementSyntax)statement;
            StringData data = new StringData("throw ");
            if (throwStatement.Expression != null)
            {
                data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(throwStatement.Expression, info).Text);
            }
            data.AppendSameLine(";\n");
            return (data);
        }

        public StringData GenerateCodeTryCatchFinally(SyntaxNode statement, ParsingInfo info)
        {
            TryStatementSyntax tryStatement = (TryStatementSyntax)statement;
            StringData data = new StringData("try\n");
            data.Append(GenerateCode(tryStatement.Block, info));
            
            foreach (CatchClauseSyntax catchClause in tryStatement.Catches)
            {
                data.Append("catch");
                if (catchClause.Declaration != null)
                {
                    data.AppendSameLine(" (");
                    data.AppendSameLine(catchClause.Declaration.ToString());
                    data.AppendSameLine(")");
                }
                data.AppendSameLine("\n");
                data.Append(GenerateCode(catchClause.Block, info));
            }

            if (tryStatement.Finally != null)
            {
                data.Append("finally\n");
                data.Append(GenerateCode(tryStatement.Finally.Block, info));
            }
            
            return (data);
        }

        public StringData GenerateCodeUsing(SyntaxNode statement, ParsingInfo info)
        {
            UsingStatementSyntax usingStatement = (UsingStatementSyntax)statement;
            StringData data = new StringData("using (");
            if (usingStatement.Declaration != null)
            {
                data.AppendSameLine(usingStatement.Declaration.ToString());
            }
            else if (usingStatement.Expression != null)
            {
                data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(usingStatement.Expression, info).Text);
            }
            data.AppendSameLine(")\n");
            data.Append(GenerateCode(usingStatement.Statement, info));
            return (data);
        }

        public StringData GenerateCodeWhile(SyntaxNode statement, ParsingInfo info)
        {
            WhileStatementSyntax whileStatement = (WhileStatementSyntax)statement;
            StringData data = new StringData("while (");
            data.AppendSameLine(LanguageManager.ExpressionGenerator.GenerateCode(whileStatement.Condition, info).Text);
            data.Append(")\n");
            data.Append(GenerateCode(whileStatement.Statement, info));
            return (data);
        }

        public bool IsBlockStatementEmpty(BlockSyntax statement)
        {
            if (statement == null)
            {
                return (true);
            }
            if (statement.Statements == null)
            {
                return (true);
            }
            if (statement.Statements.Count == 0)
            {
                return (true);
            }
            return (false);
        }

        public void ParseStatement(SyntaxNode statement, ParsingInfo info)
        {
            if (statement == null)
            {
                return;
            }

            // Try to use the cache first
            // Get the type of the statement (i.e. the implementation)
            Type statementType = statement.GetType();
            // See if there is a corresponding delegate for this type...
            ParseStatementDelegate del;
            bool foundIt = sParseDelegates.TryGetValue(statementType, out del);
            if (foundIt)
            {
                // Yes, there is one delegate
                if (del != null)
                {
                    // And it is not null, so it means that the statement has to be parsed...
                    del(statement, info);
                }
                return;
            }

            // There was no corresponding delegate, do the slow comparison
            // At the same time, it will populate the hashtable for the next time...

            del = null;

            // Handle Roslyn syntax nodes for parsing
            if (statement is BlockSyntax)
            {
                del = ParseBlock;
            }
            else if (statement is BreakStatementSyntax)
            {
                del = ParseBreak;
            }
            // CommentSyntax doesn't exist in Roslyn - comments are SyntaxTrivia, not statements
            // else if (statement is CommentSyntax)
            // {
            //     del = ParseComment;
            // }
            else if (statement is IfStatementSyntax)
            {
                del = ParseCondition;
            }
            else if (statement is ContinueStatementSyntax)
            {
                del = ParseContinue;
            }
            else if (statement is DoStatementSyntax)
            {
                del = ParseDo;
            }
            else if (statement is ExpressionStatementSyntax)
            {
                del = ParseExpression;
            }
            else if (statement is FixedStatementSyntax)
            {
                del = ParseFixed;
            }
            else if (statement is ForEachStatementSyntax)
            {
                del = ParseForEach;
            }
            else if (statement is ForStatementSyntax)
            {
                del = ParseFor;
            }
            else if (statement is GotoStatementSyntax)
            {
                del = ParseGoto;
            }
            else if (statement is LabeledStatementSyntax)
            {
                // That's the real one we care about...
                del = ParseLabeled;
            }
            else if (statement is LockStatementSyntax)
            {
                del = ParseLock;
            }
            else if (statement is ReturnStatementSyntax)
            {
                del = ParseMethodReturn;
            }
            else if (statement is SwitchStatementSyntax)
            {
                del = ParseSwitch;
            }
            else if (statement is ThrowStatementSyntax)
            {
                del = ParseThrowException;
            }
            else if (statement is TryStatementSyntax)
            {
                del = ParseTryCatchFinally;
            }
            else if (statement is UsingStatementSyntax)
            {
                del = ParseUsing;
            }
            else if (statement is WhileStatementSyntax)
            {
                del = ParseWhile;
            }
            else
            {
                // Set the delegate to null for statements that are not doing anything!
                del = null;
            }

            // Add the delegate on the hashtable to optimize the next time
            sParseDelegates[statementType] = del;
            if (del != null)
            {
                // The statement can be parsed, invoke it... 
                del(statement, info);
            }
        }

        public void ParseBlock(SyntaxNode statement, ParsingInfo info)
        {
            BlockSyntax blockStatement = (BlockSyntax)statement;
            foreach (StatementSyntax subStatement in blockStatement.Statements)
            {
                ParseStatement(subStatement, info);
            }
        }

        public void ParseAttachEvent(SyntaxNode statement, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
        }

        public void ParseBreak(SyntaxNode statement, ParsingInfo info)
        {
            BreakStatementSyntax breakStatement = (BreakStatementSyntax)statement;
        }

        public void ParseComment(SyntaxNode statement, ParsingInfo info)
        {
            // CommentSyntax doesn't exist in Roslyn - comments are SyntaxTrivia, not statements
            // Nothing to parse for comments
        }

        public void ParseCondition(SyntaxNode statement, ParsingInfo info)
        {
            IfStatementSyntax conditionStatement = (IfStatementSyntax)statement;
            LanguageManager.ExpressionGenerator.ParseExpression(conditionStatement.Condition, info);
            ParseStatement(conditionStatement.Statement, info);
            if (conditionStatement.Else != null)
            {
                ParseStatement(conditionStatement.Else.Statement, info);
            }
        }

        public void ParseContinue(SyntaxNode statement, ParsingInfo info)
        {
            ContinueStatementSyntax continueStatement = (ContinueStatementSyntax)statement;
        }

        public void ParseDo(SyntaxNode statement, ParsingInfo info)
        {
            DoStatementSyntax doStatement = (DoStatementSyntax)statement;
            LanguageManager.ExpressionGenerator.ParseExpression(doStatement.Condition, info);
            ParseStatement(doStatement.Statement, info);
        }

        public void ParseExpression(SyntaxNode statement, ParsingInfo info)
        {
            ExpressionStatementSyntax expressionStatement = (ExpressionStatementSyntax)statement;
            LanguageManager.ExpressionGenerator.ParseExpression(expressionStatement.Expression, info);
        }

        public void ParseFixed(SyntaxNode statement, ParsingInfo info)
        {
            FixedStatementSyntax fixedStatement = (FixedStatementSyntax)statement;
            // FixedStatementSyntax has Declaration, not Expression in Roslyn
            // The expression/initializer is in the VariableDeclarator's initializer
            foreach (var variable in fixedStatement.Declaration.Variables)
            {
                if (variable.Initializer != null)
                {
                    LanguageManager.ExpressionGenerator.ParseExpression(variable.Initializer.Value, info);
                }
            }
            ParseStatement(fixedStatement.Statement, info);
        }

        public void ParseForEach(SyntaxNode statement, ParsingInfo info)
        {
            ForEachStatementSyntax forEachStatement = (ForEachStatementSyntax)statement;
            LanguageManager.ExpressionGenerator.ParseExpression(forEachStatement.Expression, info);
            ParseStatement(forEachStatement.Statement, info);
        }

        public void ParseFor(SyntaxNode statement, ParsingInfo info)
        {
            ForStatementSyntax forStatement = (ForStatementSyntax)statement;
            if (forStatement.Condition != null)
            {
                LanguageManager.ExpressionGenerator.ParseExpression(forStatement.Condition, info);
            }
            if (forStatement.Declaration != null)
            {
                // Parse declaration if needed
            }
            foreach (var init in forStatement.Initializers)
            {
                LanguageManager.ExpressionGenerator.ParseExpression(init, info);
            }
            foreach (var inc in forStatement.Incrementors)
            {
                LanguageManager.ExpressionGenerator.ParseExpression(inc, info);
            }
            ParseStatement(forStatement.Statement, info);
        }

        public void ParseGoto(SyntaxNode statement, ParsingInfo info)
        {
            GotoStatementSyntax gotoStatement = (GotoStatementSyntax)statement;
            // No parsing needed for goto
        }

        public void ParseLabeled(SyntaxNode statement, ParsingInfo info)
        {
            // This is currently the only reason why we are parsing the function
            // Mainly to know the defined label, so we can detect if a goto is invalid
            LabeledStatementSyntax labeledStatement = (LabeledStatementSyntax)statement;
            if (info.Labels == null)
            {
                info.Labels = new Dictionary<string, string>();
            }
            info.Labels.Add(labeledStatement.Identifier.ToString(), labeledStatement.Identifier.ToString());
            ParseStatement(labeledStatement.Statement, info);
        }

        public void ParseLock(SyntaxNode statement, ParsingInfo info)
        {
            LockStatementSyntax lockStatement = (LockStatementSyntax)statement;
            LanguageManager.ExpressionGenerator.ParseExpression(lockStatement.Expression, info);
            ParseStatement(lockStatement.Statement, info);
        }

        public void ParseMemoryCopy(SyntaxNode statement, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
        }

        public void ParseMemoryInitialize(SyntaxNode statement, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
        }

        public void ParseMethodReturn(SyntaxNode statement, ParsingInfo info)
        {
            ReturnStatementSyntax methodReturnStatement = (ReturnStatementSyntax)statement;
            if (methodReturnStatement.Expression != null)
            {
                LanguageManager.ExpressionGenerator.ParseExpression(methodReturnStatement.Expression, info);
            }
        }

        public void ParseRemoveEvent(SyntaxNode statement, ParsingInfo info)
        {
            Debug.Fail("Not implemented!");
        }

        public void ParseSwitch(SyntaxNode statement, ParsingInfo info)
        {
            SwitchStatementSyntax switchStatement = (SwitchStatementSyntax)statement;
            LanguageManager.ExpressionGenerator.ParseExpression(switchStatement.Expression, info);
            foreach (SwitchSectionSyntax section in switchStatement.Sections)
            {
                foreach (StatementSyntax stmt in section.Statements)
                {
                    ParseStatement(stmt, info);
                }
            }
        }

        public void ParseThrowException(SyntaxNode statement, ParsingInfo info)
        {
            ThrowStatementSyntax throwExceptionStatement = (ThrowStatementSyntax)statement;
            if (throwExceptionStatement.Expression != null)
            {
                LanguageManager.ExpressionGenerator.ParseExpression(throwExceptionStatement.Expression, info);
            }
        }

        public void ParseTryCatchFinally(SyntaxNode statement, ParsingInfo info)
        {
            TryStatementSyntax tryCatchFinallyStatement = (TryStatementSyntax)statement;
            ParseStatement(tryCatchFinallyStatement.Block, info);
            foreach (CatchClauseSyntax catchClause in tryCatchFinallyStatement.Catches)
            {
                ParseStatement(catchClause.Block, info);
            }
            if (tryCatchFinallyStatement.Finally != null)
            {
                ParseStatement(tryCatchFinallyStatement.Finally.Block, info);
            }
        }

        public void ParseUsing(SyntaxNode statement, ParsingInfo info)
        {
            UsingStatementSyntax usingStatement = (UsingStatementSyntax)statement;
            if (usingStatement.Declaration != null)
            {
                // Parse declaration if needed
            }
            if (usingStatement.Expression != null)
            {
                LanguageManager.ExpressionGenerator.ParseExpression(usingStatement.Expression, info);
            }
            ParseStatement(usingStatement.Statement, info);
        }

        public void ParseWhile(SyntaxNode statement, ParsingInfo info)
        {
            WhileStatementSyntax whileStatement = (WhileStatementSyntax)statement;
            LanguageManager.ExpressionGenerator.ParseExpression(whileStatement.Condition, info);
            ParseStatement(whileStatement.Statement, info);
        }

        private IDictionary<Type, GenerateStatementDelegate> sDelegates = new Dictionary<Type, GenerateStatementDelegate>();
        private IDictionary<Type, ParseStatementDelegate> sParseDelegates = new Dictionary<Type, ParseStatementDelegate>();
    }
}