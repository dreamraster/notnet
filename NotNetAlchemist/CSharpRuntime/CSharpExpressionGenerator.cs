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
    public class CSharpExpressionGenerator : IExpressionGenerator
    {
        public StringData GenerateCode(SyntaxNode expression, ParsingInfo info)
        {
            if (expression == null)
            {
                return (new StringData());
            }

            // Try to use the cache first
            // Get the type of the expression (i.e. the implementation)
            Type expressionType = expression.GetType();
            // See if there is a corresponding delegate for this type...
            GenerateExpressionDelegate del;
            bool foundIt = sGenerateDelegates.TryGetValue(expressionType, out del);
            if (foundIt)
            {
                // Yes, invoke it
                return (del(expression, info));
            }

            // There was no corresponding delegate, do the slow comparison
            // At the same time, it will populate the hashtable for the next time...

            del = null;

            // Handle Roslyn syntax nodes
            if (expression is MemberAccessExpressionSyntax)
            {
                del = GenerateCodeMemberAccess;
            }
            else if (expression is IdentifierNameSyntax)
            {
                del = GenerateCodeIdentifier;
            }
            else if (expression is LiteralExpressionSyntax)
            {
                del = GenerateCodeLiteral;
            }
            else if (expression is BinaryExpressionSyntax)
            {
                del = GenerateCodeBinary;
            }
            else if (expression is PrefixUnaryExpressionSyntax)
            {
                del = GenerateCodeUnary;
            }
            else if (expression is PostfixUnaryExpressionSyntax)
            {
                del = GenerateCodeUnary;
            }
            else if (expression is InvocationExpressionSyntax)
            {
                del = GenerateCodeInvoke;
            }
            else if (expression is ObjectCreationExpressionSyntax)
            {
                del = GenerateCodeObjectCreate;
            }
            else if (expression is ArrayCreationExpressionSyntax)
            {
                del = GenerateCodeArrayCreate;
            }
            else if (expression is AssignmentExpressionSyntax)
            {
                del = GenerateCodeAssign;
            }
            else if (expression is CastExpressionSyntax)
            {
                del = GenerateCodeCast;
            }
            else if (expression is ConditionalExpressionSyntax)
            {
                del = GenerateCodeCondition;
            }
            else if (expression is ConditionalAccessExpressionSyntax)
            {
                del = GenerateCodeConditionalAccess;
            }
            else if (expression is MemberBindingExpressionSyntax)
            {
                del = GenerateCodeMemberBinding;
            }
            else if (expression is SimpleLambdaExpressionSyntax)
            {
                del = GenerateCodeLambda;
            }
            else if (expression is ParenthesizedLambdaExpressionSyntax)
            {
                del = GenerateCodeLambda;
            }
            else if (expression is ElementAccessExpressionSyntax)
            {
                del = GenerateCodeElementAccess;
            }
            else if (expression is ThisExpressionSyntax)
            {
                del = GenerateCodeThisReference;
            }
            else if (expression is BaseExpressionSyntax)
            {
                del = GenerateCodeBaseReference;
            }
            else if (expression is SizeOfExpressionSyntax)
            {
                del = GenerateCodeSizeOf;
            }
            else if (expression is TypeOfExpressionSyntax)
            {
                del = GenerateCodeTypeOf;
            }
            else if (expression is InitializerExpressionSyntax)
            {
                del = GenerateCodeArrayInitializerWrapper;
            }
            else if (expression is AnonymousObjectCreationExpressionSyntax)
            {
                del = GenerateCodeAnonymousObject;
            }
            else if (expression is AnonymousMethodExpressionSyntax)
            {
                del = GenerateCodeAnonymousMethod;
            }
            else if (expression is AwaitExpressionSyntax)
            {
                del = GenerateCodeAwait;
            }
            else if (expression is CheckedExpressionSyntax)
            {
                del = GenerateCodeChecked;
            }
            else if (expression is DefaultExpressionSyntax)
            {
                del = GenerateCodeDefault;
            }
            else if (expression is BinaryExpressionSyntax binaryExpr && 
                     (binaryExpr.IsKind(SyntaxKind.IsExpression) || binaryExpr.IsKind(SyntaxKind.AsExpression)))
            {
                if (binaryExpr.IsKind(SyntaxKind.IsExpression))
                {
                    del = GenerateCodeIs;
                }
                else
                {
                    del = GenerateCodeAs;
                }
            }
            else if (expression is SwitchExpressionSyntax)
            {
                del = GenerateCodeSwitch;
            }
            else if (expression is TupleExpressionSyntax)
            {
                del = GenerateCodeTuple;
            }
            else if (expression is ThrowExpressionSyntax)
            {
                del = GenerateCodeThrow;
            }
            // ReturnExpressionSyntax doesn't exist in Roslyn - returns are statements, not expressions
            else if (expression is YieldStatementSyntax)
            {
                del = GenerateCodeYield;
            }
            else if (expression is InterpolatedStringExpressionSyntax)
            {
                del = GenerateCodeInterpolatedString;
            }

            Debug.Assert(del != null, "The delegate should be set!");
            // Add the delegate on the hashtable to optimize the next time
            sGenerateDelegates[expressionType] = del;
            return (del(expression, info));
        }

        public StringData GenerateCodeMemberAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            MemberAccessExpressionSyntax expression = (MemberAccessExpressionSyntax)passedExpression;
            StringData data = new StringData();
            StringData target = GenerateCode(expression.Expression, info);
            data.AppendSameLine(target);
            data.AppendSameLine(".");
            StringData member = new StringData(expression.Name.ToString());
            data.AppendSameLine(member);
            return (data);
        }

        public StringData GenerateCodeIdentifier(SyntaxNode passedExpression, ParsingInfo info)
        {
            IdentifierNameSyntax expression = (IdentifierNameSyntax)passedExpression;
            StringData data = new StringData(expression.Identifier.ValueText);
            return (data);
        }

        public StringData GenerateCodeLiteral(SyntaxNode passedExpression, ParsingInfo info)
        {
            LiteralExpressionSyntax expression = (LiteralExpressionSyntax)passedExpression;
            StringData data = new StringData(expression.Token.ValueText);
            return (data);
        }

        public StringData GenerateCodeBinary(SyntaxNode passedExpression, ParsingInfo info)
        {
            BinaryExpressionSyntax expression = (BinaryExpressionSyntax)passedExpression;
            StringData data = new StringData();
            StringData leftData = GenerateCode(expression.Left, info);
            StringData rightData = GenerateCode(expression.Right, info);

            string op = expression.OperatorToken.ToString();

            data.AppendSameLine("(");
            data.AppendSameLine(leftData);
            data.AppendSameLine(" ");
            data.AppendSameLine(op);
            data.AppendSameLine(" ");
            data.AppendSameLine(rightData);
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeUnary(SyntaxNode passedExpression, ParsingInfo info)
        {
            PrefixUnaryExpressionSyntax prefixExpression = passedExpression as PrefixUnaryExpressionSyntax;
            PostfixUnaryExpressionSyntax postfixExpression = passedExpression as PostfixUnaryExpressionSyntax;

            StringData data = new StringData();
            StringData operandData = GenerateCode(
                prefixExpression != null ? prefixExpression.Operand : postfixExpression.Operand, info);

            if (prefixExpression != null)
            {
                string op = prefixExpression.OperatorToken.ToString();
                data.AppendSameLine(op);
                data.AppendSameLine(operandData);
            }
            else
            {
                data.AppendSameLine(operandData);
                string op = postfixExpression.OperatorToken.ToString();
                data.AppendSameLine(op);
            }
            return (data);
        }

        public StringData GenerateCodeInvoke(SyntaxNode passedExpression, ParsingInfo info)
        {
            InvocationExpressionSyntax expression = (InvocationExpressionSyntax)passedExpression;
            StringData data = GenerateCode(expression.Expression, info);
            StringData arguments = GenerateCodeArguments(expression.ArgumentList, info);
            data.AppendSameLine(arguments);
            return (data);
        }

        public StringData GenerateCodeArguments(SyntaxNode arguments, ParsingInfo info)
        {
            ArgumentListSyntax argList = (ArgumentListSyntax)arguments;
            StringData data = new StringData("(");
            bool first = true;
            foreach (ArgumentSyntax argument in argList.Arguments)
            {
                if (!first)
                {
                    data.AppendSameLine(", ");
                }
                first = false;
                StringData argData = GenerateCode(argument.Expression, info);
                data.AppendSameLine(argData);
            }
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeObjectCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ObjectCreationExpressionSyntax expression = (ObjectCreationExpressionSyntax)passedExpression;
            StringData data = new StringData("new ");
            StringData type = new StringData(expression.Type.ToString());
            data.AppendSameLine(type);
            if (expression.ArgumentList != null)
            {
                StringData arguments = GenerateCodeArguments(expression.ArgumentList, info);
                data.AppendSameLine(arguments);
            }
            return (data);
        }

        public StringData GenerateCodeArrayCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ArrayCreationExpressionSyntax expression = (ArrayCreationExpressionSyntax)passedExpression;
            StringData data = new StringData("new ");
            StringData type = new StringData(expression.Type.ToString());
            data.AppendSameLine(type);
            if (expression.Initializer != null)
            {
                StringData initializer = GenerateCodeArrayInitializer(expression.Initializer, info);
                data.AppendSameLine(initializer);
            }
            return (data);
        }

        public StringData GenerateCodeArrayInitializerWrapper(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeArrayInitializer((InitializerExpressionSyntax)passedExpression, info);
        }

        public StringData GenerateCodeArrayInitializer(InitializerExpressionSyntax expression, ParsingInfo info)
        {
            StringData data = new StringData("{");
            bool first = true;
            foreach (ExpressionSyntax element in expression.Expressions)
            {
                if (!first)
                {
                    data.AppendSameLine(", ");
                }
                first = false;
                StringData elementData = GenerateCode(element, info);
                data.AppendSameLine(elementData);
            }
            data.AppendSameLine("}");
            return (data);
        }

        public StringData GenerateCodeAssign(SyntaxNode passedExpression, ParsingInfo info)
        {
            AssignmentExpressionSyntax expression = (AssignmentExpressionSyntax)passedExpression;
            StringData data = GenerateCode(expression.Left, info);
            data.AppendSameLine(" = ");
            StringData rightData = GenerateCode(expression.Right, info);
            data.AppendSameLine(rightData);
            return (data);
        }

        public StringData GenerateCodeCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            CastExpressionSyntax expression = (CastExpressionSyntax)passedExpression;
            StringData data = new StringData("(");
            StringData type = new StringData(expression.Type.ToString());
            data.AppendSameLine(type);
            data.AppendSameLine(")");
            StringData expressionData = GenerateCode(expression.Expression, info);
            data.AppendSameLine(expressionData);
            return (data);
        }

        public StringData GenerateCodeCondition(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalExpressionSyntax expression = (ConditionalExpressionSyntax)passedExpression;
            StringData data = GenerateCode(expression.Condition, info);
            data.AppendSameLine(" ? ");
            StringData whenTrue = GenerateCode(expression.WhenTrue, info);
            data.AppendSameLine(whenTrue);
            data.AppendSameLine(" : ");
            StringData whenFalse = GenerateCode(expression.WhenFalse, info);
            data.AppendSameLine(whenFalse);
            return (data);
        }

        public StringData GenerateCodeConditionalAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalAccessExpressionSyntax expression = (ConditionalAccessExpressionSyntax)passedExpression;
            StringData data = GenerateCode(expression.Expression, info);
            data.AppendSameLine("?");
            StringData whenNotNull = GenerateCode(expression.WhenNotNull, info);
            data.AppendSameLine(whenNotNull);
            return (data);
        }

        public StringData GenerateCodeMemberBinding(SyntaxNode passedExpression, ParsingInfo info)
        {
            MemberBindingExpressionSyntax expression = (MemberBindingExpressionSyntax)passedExpression;
            StringData data = new StringData(expression.Name.ToString());
            return (data);
        }

        public StringData GenerateCodeLambda(SyntaxNode passedExpression, ParsingInfo info)
        {
            // Simple lambda implementation - more complex handling needed for full support
            StringData data = new StringData();
            if (passedExpression is SimpleLambdaExpressionSyntax simpleLambda)
            {
                data.AppendSameLine("(");
                data.AppendSameLine(simpleLambda.Parameter.ToString());
                data.AppendSameLine(") => ");
                data.AppendSameLine(GenerateCode(simpleLambda.Body, info));
            }
            else if (passedExpression is ParenthesizedLambdaExpressionSyntax parenLambda)
            {
                data.AppendSameLine("(");
                bool first = true;
                foreach (var param in parenLambda.ParameterList.Parameters)
                {
                    if (!first)
                        data.AppendSameLine(", ");
                    first = false;
                    data.AppendSameLine(param.ToString());
                }
                data.AppendSameLine(") => ");
                data.AppendSameLine(GenerateCode(parenLambda.Body, info));
            }
            return (data);
        }

        public StringData GenerateCodeElementAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ElementAccessExpressionSyntax expression = (ElementAccessExpressionSyntax)passedExpression;
            StringData data = GenerateCode(expression.Expression, info);
            data.AppendSameLine("[");
            bool first = true;
            foreach (ArgumentSyntax arg in expression.ArgumentList.Arguments)
            {
                if (!first)
                {
                    data.AppendSameLine(", ");
                }
                first = false;
                StringData argData = GenerateCode(arg.Expression, info);
                data.AppendSameLine(argData);
            }
            data.AppendSameLine("]");
            return (data);
        }

        public StringData GenerateCodeThisReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ThisExpressionSyntax expression = (ThisExpressionSyntax)passedExpression;
            StringData data = new StringData("this");
            return (data);
        }

        public StringData GenerateCodeBaseReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            BaseExpressionSyntax expression = (BaseExpressionSyntax)passedExpression;
            StringData data = new StringData("base");
            return (data);
        }

        public StringData GenerateCodeSizeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            SizeOfExpressionSyntax expression = (SizeOfExpressionSyntax)passedExpression;
            StringData data = new StringData("sizeof(");
            data.AppendSameLine(expression.Type.ToString());
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeTypeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            TypeOfExpressionSyntax expression = (TypeOfExpressionSyntax)passedExpression;
            StringData data = new StringData("typeof(");
            data.AppendSameLine(expression.Type.ToString());
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeAnonymousObject(SyntaxNode passedExpression, ParsingInfo info)
        {
            AnonymousObjectCreationExpressionSyntax expression = (AnonymousObjectCreationExpressionSyntax)passedExpression;
            StringData data = new StringData("new { ");
            bool first = true;
            foreach (AnonymousObjectMemberDeclaratorSyntax member in expression.Initializers)
            {
                if (!first)
                {
                    data.AppendSameLine(", ");
                }
                first = false;
                StringData memberData = GenerateCode(member, info);
                data.AppendSameLine(memberData);
            }
            data.AppendSameLine(" }");
            return (data);
        }

        public StringData GenerateCodeAnonymousMethod(SyntaxNode passedExpression, ParsingInfo info)
        {
            AnonymousMethodExpressionSyntax expression = (AnonymousMethodExpressionSyntax)passedExpression;
            StringData data = new StringData("delegate ");
            if (expression.ParameterList != null)
            {
                data.AppendSameLine("(");
                bool first = true;
                foreach (var param in expression.ParameterList.Parameters)
                {
                    if (!first)
                        data.AppendSameLine(", ");
                    first = false;
                    data.AppendSameLine(param.ToString());
                }
                data.AppendSameLine(") ");
            }
            data.AppendSameLine("{ ");
            if (expression.Block != null)
            {
                data.AppendSameLine(expression.Block.ToString());
            }
            data.AppendSameLine(" }");
            return (data);
        }

        public StringData GenerateCodeAwait(SyntaxNode passedExpression, ParsingInfo info)
        {
            AwaitExpressionSyntax expression = (AwaitExpressionSyntax)passedExpression;
            StringData data = new StringData("await ");
            StringData expressionData = GenerateCode(expression.Expression, info);
            data.AppendSameLine(expressionData);
            return (data);
        }

        public StringData GenerateCodeChecked(SyntaxNode passedExpression, ParsingInfo info)
        {
            CheckedExpressionSyntax expression = (CheckedExpressionSyntax)passedExpression;
            StringData data = new StringData("checked(");
            StringData expressionData = GenerateCode(expression.Expression, info);
            data.AppendSameLine(expressionData);
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeDefault(SyntaxNode passedExpression, ParsingInfo info)
        {
            DefaultExpressionSyntax expression = (DefaultExpressionSyntax)passedExpression;
            StringData data = new StringData("default(");
            data.AppendSameLine(expression.Type.ToString());
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeIs(SyntaxNode passedExpression, ParsingInfo info)
        {
            BinaryExpressionSyntax expression = (BinaryExpressionSyntax)passedExpression;
            StringData data = GenerateCode(expression.Left, info);
            data.AppendSameLine(" is ");
            data.AppendSameLine(expression.Right.ToString());
            return (data);
        }

        public StringData GenerateCodeAs(SyntaxNode passedExpression, ParsingInfo info)
        {
            BinaryExpressionSyntax expression = (BinaryExpressionSyntax)passedExpression;
            StringData data = GenerateCode(expression.Left, info);
            data.AppendSameLine(" as ");
            data.AppendSameLine(expression.Right.ToString());
            return (data);
        }

        public StringData GenerateCodeSwitch(SyntaxNode passedExpression, ParsingInfo info)
        {
            SwitchExpressionSyntax expression = (SwitchExpressionSyntax)passedExpression;
            StringData data = new StringData("switch (");
            data.AppendSameLine(GenerateCode(expression.GoverningExpression, info));
            data.AppendSameLine(") { ");
            foreach (SwitchExpressionArmSyntax arm in expression.Arms)
            {
                data.AppendSameLine("case ");
                data.AppendSameLine(GenerateCode(arm.Pattern, info));
                data.AppendSameLine(": ");
                data.AppendSameLine(GenerateCode(arm.Expression, info));
                data.AppendSameLine("; ");
            }
            data.AppendSameLine("}");
            return (data);
        }

        public StringData GenerateCodeTuple(SyntaxNode passedExpression, ParsingInfo info)
        {
            TupleExpressionSyntax expression = (TupleExpressionSyntax)passedExpression;
            StringData data = new StringData("(");
            bool first = true;
            foreach (var item in expression.Arguments)
            {
                if (!first)
                {
                    data.AppendSameLine(", ");
                }
                first = false;
                StringData itemData = GenerateCode(item, info);
                data.AppendSameLine(itemData);
            }
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeThrow(SyntaxNode passedExpression, ParsingInfo info)
        {
            ThrowExpressionSyntax expression = (ThrowExpressionSyntax)passedExpression;
            StringData data = new StringData("throw ");
            if (expression.Expression != null)
            {
                StringData expressionData = GenerateCode(expression.Expression, info);
                data.AppendSameLine(expressionData);
            }
            return (data);
        }

        // ReturnExpressionSyntax doesn't exist in Roslyn - returns are statements, not expressions
        // This method should not be called, but kept for compatibility
        public StringData GenerateCodeReturn(SyntaxNode passedExpression, ParsingInfo info)
        {
            // This should never be reached as ReturnExpressionSyntax doesn't exist
            return new StringData("return");
        }

        public StringData GenerateCodeYield(SyntaxNode passedExpression, ParsingInfo info)
        {
            StringData data = new StringData("yield ");
            if (passedExpression is YieldStatementSyntax yieldStatement)
            {
                if (yieldStatement.ReturnOrBreakKeyword.Kind() == SyntaxKind.ReturnKeyword)
                {
                    data.AppendSameLine("return ");
                    if (yieldStatement.Expression != null)
                    {
                        StringData expressionData = GenerateCode(yieldStatement.Expression, info);
                        data.AppendSameLine(expressionData);
                    }
                }
                else
                {
                    data.AppendSameLine("break");
                }
            }
            return (data);
        }

        public StringData GenerateCodeInterpolatedString(SyntaxNode passedExpression, ParsingInfo info)
        {
            InterpolatedStringExpressionSyntax expression = (InterpolatedStringExpressionSyntax)passedExpression;
            StringData data = new StringData("@\"");
            foreach (var content in expression.Contents)
            {
                if (content is InterpolatedStringTextSyntax text)
                {
                    data.AppendSameLine(text.TextToken.ToString());
                }
                else if (content is InterpolationSyntax expr)
                {
                    data.AppendSameLine("{" + GenerateCode(expr.Expression, info).Text + "}");
                }
            }
            data.AppendSameLine("\"");
            return (data);
        }

        public void ParseExpression(SyntaxNode expression, ParsingInfo info)
        {
            if (expression == null)
            {
                return;
            }

            // Try to use the cache first
            // Get the type of the expression (i.e. the implementation)
            Type expressionType = expression.GetType();
            // See if there is a corresponding delegate for this type...
            ParseExpressionDelegate del;
            bool foundIt = sParseDelegates.TryGetValue(expressionType, out del);
            if (foundIt)
            {
                // Yes, there is one delegate
                if (del != null)
                {
                    // And it is not null, so it means that the expression has to be parsed...
                    del(expression, info);
                }
                return;
            }

            // There was no corresponding delegate, do the slow comparison
            // At the same time, it will populate the hashtable for the next time...

            del = null;

            // Handle Roslyn syntax nodes for parsing
            if (expression is MemberAccessExpressionSyntax)
            {
                del = ParseMemberAccess;
            }
            else if (expression is IdentifierNameSyntax)
            {
                del = ParseIdentifier;
            }
            else if (expression is LiteralExpressionSyntax)
            {
                del = ParseLiteral;
            }
            else if (expression is BinaryExpressionSyntax)
            {
                del = ParseBinary;
            }
            else if (expression is PrefixUnaryExpressionSyntax)
            {
                del = ParseUnary;
            }
            else if (expression is PostfixUnaryExpressionSyntax)
            {
                del = ParseUnary;
            }
            else if (expression is InvocationExpressionSyntax)
            {
                del = ParseInvoke;
            }
            else if (expression is ObjectCreationExpressionSyntax)
            {
                del = ParseObjectCreate;
            }
            else if (expression is ArrayCreationExpressionSyntax)
            {
                del = ParseArrayCreate;
            }
            else if (expression is AssignmentExpressionSyntax)
            {
                del = ParseAssign;
            }
            else if (expression is CastExpressionSyntax)
            {
                del = ParseCast;
            }
            else if (expression is ConditionalExpressionSyntax)
            {
                del = ParseCondition;
            }
            else if (expression is ConditionalAccessExpressionSyntax)
            {
                del = ParseConditionalAccess;
            }
            else if (expression is MemberBindingExpressionSyntax)
            {
                del = ParseMemberBinding;
            }
            else if (expression is SimpleLambdaExpressionSyntax)
            {
                del = ParseLambda;
            }
            else if (expression is ParenthesizedLambdaExpressionSyntax)
            {
                del = ParseLambda;
            }
            else if (expression is ElementAccessExpressionSyntax)
            {
                del = ParseElementAccess;
            }
            else if (expression is ThisExpressionSyntax)
            {
                del = ParseThisReference;
            }
            else if (expression is BaseExpressionSyntax)
            {
                del = ParseBaseReference;
            }
            else if (expression is SizeOfExpressionSyntax)
            {
                del = ParseSizeOf;
            }
            else if (expression is TypeOfExpressionSyntax)
            {
                del = ParseTypeOf;
            }
            else if (expression is InitializerExpressionSyntax)
            {
                del = ParseArrayInitializer;
            }
            else if (expression is AnonymousObjectCreationExpressionSyntax)
            {
                del = ParseAnonymousObject;
            }
            else if (expression is AnonymousMethodExpressionSyntax)
            {
                del = ParseAnonymousMethod;
            }
            else if (expression is AwaitExpressionSyntax)
            {
                del = ParseAwait;
            }
            else if (expression is CheckedExpressionSyntax)
            {
                del = ParseChecked;
            }
            else if (expression is DefaultExpressionSyntax)
            {
                del = ParseDefault;
            }
            else if (expression is BinaryExpressionSyntax binaryExpr && binaryExpr.IsKind(SyntaxKind.IsExpression))
            {
                del = ParseIs;
            }
            else if (expression is BinaryExpressionSyntax binaryExpr2 && binaryExpr2.IsKind(SyntaxKind.AsExpression))
            {
                del = ParseAs;
            }
            else if (expression is SwitchExpressionSyntax)
            {
                del = ParseSwitch;
            }
            else if (expression is TupleExpressionSyntax)
            {
                del = ParseTuple;
            }
            else if (expression is ThrowExpressionSyntax)
            {
                del = ParseThrow;
            }
            // ReturnExpressionSyntax doesn't exist in Roslyn - returns are statements, not expressions
            else if (expression is YieldStatementSyntax)
            {
                del = ParseYield;
            }
            else if (expression is InterpolatedStringExpressionSyntax)
            {
                del = ParseInterpolatedString;
            }

            // Add the delegate on the hashtable to optimize the next time
            sParseDelegates[expressionType] = del;
            if (del != null)
            {
                del(expression, info);
            }
        }

        public void ParseMemberAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            MemberAccessExpressionSyntax expression = (MemberAccessExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
        }

        public void ParseIdentifier(SyntaxNode passedExpression, ParsingInfo info)
        {
            IdentifierNameSyntax expression = (IdentifierNameSyntax)passedExpression;
            // Do nothing for identifiers in parsing context
        }

        public void ParseLiteral(SyntaxNode passedExpression, ParsingInfo info)
        {
            LiteralExpressionSyntax expression = (LiteralExpressionSyntax)passedExpression;
            // Do nothing for literals in parsing context
        }

        public void ParseBinary(SyntaxNode passedExpression, ParsingInfo info)
        {
            BinaryExpressionSyntax expression = (BinaryExpressionSyntax)passedExpression;
            ParseExpression(expression.Left, info);
            ParseExpression(expression.Right, info);
        }

        public void ParseUnary(SyntaxNode passedExpression, ParsingInfo info)
        {
            PrefixUnaryExpressionSyntax prefixExpression = passedExpression as PrefixUnaryExpressionSyntax;
            PostfixUnaryExpressionSyntax postfixExpression = passedExpression as PostfixUnaryExpressionSyntax;

            SyntaxNode operand = prefixExpression?.Operand ?? postfixExpression?.Operand;
            if (operand != null)
            {
                ParseExpression(operand, info);
            }
        }

        public void ParseInvoke(SyntaxNode passedExpression, ParsingInfo info)
        {
            InvocationExpressionSyntax expression = (InvocationExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
            if (expression.ArgumentList != null)
            {
                foreach (ArgumentSyntax argument in expression.ArgumentList.Arguments)
                {
                    ParseExpression(argument.Expression, info);
                }
            }
        }

        public void ParseObjectCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ObjectCreationExpressionSyntax expression = (ObjectCreationExpressionSyntax)passedExpression;
            if (expression.ArgumentList != null)
            {
                foreach (ArgumentSyntax argument in expression.ArgumentList.Arguments)
                {
                    ParseExpression(argument.Expression, info);
                }
            }
        }

        public void ParseArrayCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ArrayCreationExpressionSyntax expression = (ArrayCreationExpressionSyntax)passedExpression;
            if (expression.Initializer != null)
            {
                foreach (ExpressionSyntax element in expression.Initializer.Expressions)
                {
                    ParseExpression(element, info);
                }
            }
        }

        public void ParseAssign(SyntaxNode passedExpression, ParsingInfo info)
        {
            AssignmentExpressionSyntax expression = (AssignmentExpressionSyntax)passedExpression;
            ParseExpression(expression.Left, info);
            ParseExpression(expression.Right, info);
        }

        public void ParseCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            CastExpressionSyntax expression = (CastExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
        }

        public void ParseCondition(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalExpressionSyntax expression = (ConditionalExpressionSyntax)passedExpression;
            ParseExpression(expression.Condition, info);
            ParseExpression(expression.WhenTrue, info);
            ParseExpression(expression.WhenFalse, info);
        }

        public void ParseConditionalAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalAccessExpressionSyntax expression = (ConditionalAccessExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
            ParseExpression(expression.WhenNotNull, info);
        }

        public void ParseMemberBinding(SyntaxNode passedExpression, ParsingInfo info)
        {
            MemberBindingExpressionSyntax expression = (MemberBindingExpressionSyntax)passedExpression;
            // Do nothing for member binding in parsing context
        }

        public void ParseLambda(SyntaxNode passedExpression, ParsingInfo info)
        {
            if (passedExpression is SimpleLambdaExpressionSyntax simpleLambda)
            {
                ParseExpression(simpleLambda.Body, info);
            }
            else if (passedExpression is ParenthesizedLambdaExpressionSyntax parenLambda)
            {
                ParseExpression(parenLambda.Body, info);
            }
        }

        public void ParseElementAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ElementAccessExpressionSyntax expression = (ElementAccessExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
            foreach (ArgumentSyntax arg in expression.ArgumentList.Arguments)
            {
                ParseExpression(arg.Expression, info);
            }
        }

        public void ParseThisReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            // Do nothing for this reference in parsing context
        }

        public void ParseBaseReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            // Do nothing for base reference in parsing context
        }

        public void ParseSizeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            // Do nothing for sizeof in parsing context
        }

        public void ParseTypeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            // Do nothing for typeof in parsing context
        }

        public void ParseArrayInitializer(SyntaxNode passedExpression, ParsingInfo info)
        {
            InitializerExpressionSyntax expression = (InitializerExpressionSyntax)passedExpression;
            foreach (ExpressionSyntax element in expression.Expressions)
            {
                ParseExpression(element, info);
            }
        }

        public void ParseAnonymousObject(SyntaxNode passedExpression, ParsingInfo info)
        {
            AnonymousObjectCreationExpressionSyntax expression = (AnonymousObjectCreationExpressionSyntax)passedExpression;
            foreach (AnonymousObjectMemberDeclaratorSyntax member in expression.Initializers)
            {
                ParseExpression(member.Expression, info);
            }
        }

        public void ParseAnonymousMethod(SyntaxNode passedExpression, ParsingInfo info)
        {
            AnonymousMethodExpressionSyntax expression = (AnonymousMethodExpressionSyntax)passedExpression;
            if (expression.Block != null)
            {
                // Parse the block content
                ParseBlock(expression.Block as SyntaxNode, info);
            }
        }

        public void ParseAwait(SyntaxNode passedExpression, ParsingInfo info)
        {
            AwaitExpressionSyntax expression = (AwaitExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
        }

        public void ParseChecked(SyntaxNode passedExpression, ParsingInfo info)
        {
            CheckedExpressionSyntax expression = (CheckedExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
        }

        public void ParseDefault(SyntaxNode passedExpression, ParsingInfo info)
        {
            DefaultExpressionSyntax expression = (DefaultExpressionSyntax)passedExpression;
            // Do nothing for default in parsing context
        }

        public void ParseIs(SyntaxNode passedExpression, ParsingInfo info)
        {
            BinaryExpressionSyntax expression = (BinaryExpressionSyntax)passedExpression;
            if (expression.IsKind(SyntaxKind.IsExpression))
            {
                ParseExpression(expression.Left, info);
            }
        }

        public void ParseAs(SyntaxNode passedExpression, ParsingInfo info)
        {
            BinaryExpressionSyntax expression = (BinaryExpressionSyntax)passedExpression;
            if (expression.IsKind(SyntaxKind.AsExpression))
            {
                ParseExpression(expression.Left, info);
            }
        }

        public void ParseSwitch(SyntaxNode passedExpression, ParsingInfo info)
        {
            SwitchExpressionSyntax expression = (SwitchExpressionSyntax)passedExpression;
            ParseExpression(expression.GoverningExpression, info);
            foreach (SwitchExpressionArmSyntax arm in expression.Arms)
            {
                ParseExpression(arm.Pattern, info);
                ParseExpression(arm.Expression, info);
            }
        }

        public void ParseTuple(SyntaxNode passedExpression, ParsingInfo info)
        {
            TupleExpressionSyntax expression = (TupleExpressionSyntax)passedExpression;
            foreach (var item in expression.Arguments)
            {
                ParseExpression(item, info);
            }
        }

        public void ParseThrow(SyntaxNode passedExpression, ParsingInfo info)
        {
            ThrowExpressionSyntax expression = (ThrowExpressionSyntax)passedExpression;
            if (expression.Expression != null)
            {
                ParseExpression(expression.Expression, info);
            }
        }

        // ReturnExpressionSyntax doesn't exist in Roslyn - returns are statements, not expressions
        public void ParseReturn(SyntaxNode passedExpression, ParsingInfo info)
        {
            // This should never be reached as ReturnExpressionSyntax doesn't exist
        }

        public void ParseYield(SyntaxNode passedExpression, ParsingInfo info)
        {
            if (passedExpression is YieldStatementSyntax yieldStatement && 
                yieldStatement.ReturnOrBreakKeyword.Kind() == SyntaxKind.ReturnKeyword &&
                yieldStatement.Expression != null)
            {
                ParseExpression(yieldStatement.Expression, info);
            }
            // Yield break doesn't have an expression to parse
        }

        public void ParseInterpolatedString(SyntaxNode passedExpression, ParsingInfo info)
        {
            InterpolatedStringExpressionSyntax expression = (InterpolatedStringExpressionSyntax)passedExpression;
            foreach (var content in expression.Contents)
            {
                if (content is InterpolationSyntax expr)
                {
                    ParseExpression(expr.Expression, info);
                }
            }
        }

        public void ParseBlock(SyntaxNode passedExpression, ParsingInfo info)
        {
            BlockSyntax block = passedExpression as BlockSyntax;
            if (block != null)
            {
                foreach (StatementSyntax statement in block.Statements)
                {
                    ParseStatement(statement, info);
                }
            }
        }

        public void ParseStatement(StatementSyntax statement, ParsingInfo info)
        {
            if (statement is ExpressionStatementSyntax exprStmt)
            {
                ParseExpression(exprStmt.Expression, info);
            }
            else if (statement is LocalDeclarationStatementSyntax localDecl)
            {
                foreach (VariableDeclaratorSyntax variable in localDecl.Declaration.Variables)
                {
                    if (variable.Initializer != null)
                    {
                        ParseExpression(variable.Initializer.Value, info);
                    }
                }
            }
            else if (statement is IfStatementSyntax ifStmt)
            {
                ParseExpression(ifStmt.Condition, info);
                ParseStatement(ifStmt.Statement, info);
                if (ifStmt.Else != null)
                {
                    ParseStatement(ifStmt.Else.Statement, info);
                }
            }
            else if (statement is ForStatementSyntax forStmt)
            {
                if (forStmt.Declaration != null)
                {
                    foreach (VariableDeclaratorSyntax variable in forStmt.Declaration.Variables)
                    {
                        if (variable.Initializer != null)
                        {
                            ParseExpression(variable.Initializer.Value, info);
                        }
                    }
                }
                if (forStmt.Condition != null)
                {
                    ParseExpression(forStmt.Condition, info);
                }
                foreach (ExpressionSyntax incrementor in forStmt.Incrementors)
                {
                    ParseExpression(incrementor, info);
                }
                ParseStatement(forStmt.Statement, info);
            }
            else if (statement is WhileStatementSyntax whileStmt)
            {
                ParseExpression(whileStmt.Condition, info);
                ParseStatement(whileStmt.Statement, info);
            }
            else if (statement is DoStatementSyntax doStmt)
            {
                ParseStatement(doStmt.Statement, info);
                ParseExpression(doStmt.Condition, info);
            }
            else if (statement is SwitchStatementSyntax switchStmt)
            {
                ParseExpression(switchStmt.Expression, info);
                foreach (SwitchSectionSyntax section in switchStmt.Sections)
                {
                    foreach (SwitchLabelSyntax label in section.Labels)
                    {
                        if (label is CaseSwitchLabelSyntax caseLabel)
                        {
                            ParseExpression(caseLabel.Value, info);
                        }
                    }
                    foreach (StatementSyntax stmt in section.Statements)
                    {
                        ParseStatement(stmt, info);
                    }
                }
            }
        }

        // Missing interface methods - stub implementations
        public StringData GenerateCodeAddressDereference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeAddressOf(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeAddressOut(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeAddressReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeArgumentList(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeArgumentReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeArrayIndexer(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeCanCast(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeDelegateCreate(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeDelegateInvoke(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeEventReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeFieldOf(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeFieldReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeGenericDefault(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeMemberInitializer(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeMethodInvoke(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeMethodInvokeArguments(SyntaxNode arguments, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeMethodOf(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeMethodReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeNullCoalescing(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodePropertyIndexer(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodePropertyReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeSnippet(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeStackAllocate(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeTryCast(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeTypedReferenceCreate(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeTypeOfTypedReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeTypeReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeValueOfTypedReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeVariableDeclaration(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        public StringData GenerateCodeVariableReference(SyntaxNode passedExpression, ParsingInfo info) => throw new NotImplementedException();
        
        public void ParseAddressDereference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseAddressOf(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseAddressOut(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseAddressReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseArgumentList(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseArgumentReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseArrayIndexer(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseCanCast(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseDelegateCreate(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseDelegateInvoke(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseEventReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseFieldOf(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseFieldReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseGenericDefault(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseMemberInitializer(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseMethodInvoke(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseMethodOf(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseMethodReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseNullCoalescing(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParsePropertyIndexer(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParsePropertyReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseSnippet(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseStackAllocate(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseTryCast(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseTypedReferenceCreate(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseTypeOfTypedReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseTypeReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseValueOfTypedReference(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseVariableDeclaration(SyntaxNode passedExpression, ParsingInfo info) { }
        public void ParseVariableReference(SyntaxNode passedExpression, ParsingInfo info) { }

        private IDictionary<Type, GenerateExpressionDelegate> sGenerateDelegates = new Dictionary<Type, GenerateExpressionDelegate>();
        private IDictionary<Type, ParseExpressionDelegate> sParseDelegates = new Dictionary<Type, ParseExpressionDelegate>();
    }
}