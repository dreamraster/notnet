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
    public class CppExpressionGenerator : IExpressionGenerator
    {
        // Track if System.Math functions are used (for automatic include)
        private static bool sMathFunctionsUsed = false;
        
        public static bool MathFunctionsUsed => sMathFunctionsUsed;
        
        public static void ResetMathFunctionsUsed()
        {
            sMathFunctionsUsed = false;
        }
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
            if (foundIt && del != null)
            {
                // Yes, invoke it
                return (del(expression, info));
            }

            // There was no corresponding delegate, do the slow comparison
            // At the same time, it will populate the hashtable for the next time...

            del = null;

            if (expression is MemberAccessExpressionSyntax)
            {
                del = GenerateCodeMemberAccess;
            }
            else if (expression is IdentifierNameSyntax)
            {
                del = GenerateCodeIdentifierName;
            }
            else if (expression is InvocationExpressionSyntax)
            {
                del = GenerateCodeInvocation;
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
            else if (expression is ConditionalExpressionSyntax)
            {
                del = GenerateCodeConditional;
            }
            else if (expression is CastExpressionSyntax)
            {
                del = GenerateCodeCast;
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
            else if (expression is ConditionalAccessExpressionSyntax)
            {
                del = GenerateCodeConditionalAccess;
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
            else if (expression is TypeOfExpressionSyntax)
            {
                del = GenerateCodeTypeOf;
            }
            else if (expression is SizeOfExpressionSyntax)
            {
                del = GenerateCodeSizeOf;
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
            else if (expression is IsPatternExpressionSyntax || (expression is BinaryExpressionSyntax binExpr && binExpr.Kind() == SyntaxKind.IsExpression))
            {
                del = GenerateCodeIs;
            }
            else if (expression is BinaryExpressionSyntax asExpr && asExpr.Kind() == SyntaxKind.AsExpression)
            {
                del = GenerateCodeAs;
            }
            else if (expression is SwitchExpressionSyntax)
            {
                del = GenerateCodeSwitch;
            }
            else if (expression is ThrowExpressionSyntax)
            {
                del = GenerateCodeThrow;
            }
            else if (expression is TupleExpressionSyntax)
            {
                del = GenerateCodeTuple;
            }
            else if (expression is AnonymousObjectCreationExpressionSyntax)
            {
                del = GenerateCodeAnonymousObject;
            }
            else if (expression is QueryExpressionSyntax)
            {
                del = GenerateCodeQuery;
            }
            else if (expression is InterpolatedStringExpressionSyntax)
            {
                del = GenerateCodeInterpolatedString;
            }
            else if (expression is InterpolationSyntax)
            {
                del = GenerateCodeInterpolation;
            }
            else if (expression is CastExpressionSyntax)
            {
                del = GenerateCodeCast;
            }
            else if (expression is ParenthesizedExpressionSyntax)
            {
                del = GenerateCodeParenthesized;
            }
            else if (expression is PredefinedTypeSyntax)
            {
                del = GenerateCodePredefinedType;
            }
            else if (expression is OmittedArraySizeExpressionSyntax)
            {
                del = GenerateCodeOmittedArraySize;
            }
            else if (expression is ThrowExpressionSyntax)
            {
                del = GenerateCodeThrow;
            }
            else if (expression is TupleExpressionSyntax)
            {
                del = GenerateCodeTuple;
            }
            else if (expression is AnonymousObjectCreationExpressionSyntax)
            {
                del = GenerateCodeAnonymousObject;
            }
            else if (expression is QueryExpressionSyntax)
            {
                del = GenerateCodeQuery;
            }
            else if (expression is InterpolatedStringExpressionSyntax)
            {
                del = GenerateCodeInterpolatedString;
            }
            else if (expression is InterpolationSyntax)
            {
                del = GenerateCodeInterpolation;
            }

            if (del == null)
            {
                // Unknown expression type - generate a TODO comment
                System.Console.WriteLine($"    [WARNING] Unknown expression type: {expressionType.Name}");
                StringData unknown = new StringData();
                unknown.Append($"/* TODO: Unknown expression type: {expressionType.Name} */");
                return (unknown);
            }

            // Add the delegate on the hashtable to optimize the next time
            sGenerateDelegates[expressionType] = del;
            return (del(expression, info));
        }

        public StringData GenerateCodeMemberAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            MemberAccessExpressionSyntax expression = (MemberAccessExpressionSyntax)passedExpression;
            StringData data = new StringData();
            
            StringData left = GenerateCode(expression.Expression, info);
            StringData right = GenerateCode(expression.Name, info);
            
            // Check if this is a static member access (type.member) vs instance member access (instance.member)
            bool useScopeResolution = false;
            ITypeSymbol resolvedType = null;
            SymbolInfo memberSymbolInfo = default(SymbolInfo);
            
            // Early check: if left side is an identifier like "Console", try to resolve it as a well-known type
            if (expression.Expression is IdentifierNameSyntax identifierExpr && info?.SemanticModel != null)
            {
                string identifierName = identifierExpr.Identifier.Text;
                // Check for well-known static types first
                if (identifierName == "Console" || identifierName == "Math" || identifierName == "DateTime")
                {
                    var compilation = info.SemanticModel.Compilation;
                    string typeName = "System." + identifierName;
                    var typeSymbol = compilation.GetTypeByMetadataName(typeName);
                    if (typeSymbol != null)
                    {
                        useScopeResolution = true;
                        resolvedType = typeSymbol;
                    }
                }
            }
            
            if (info?.SemanticModel != null)
            {
                var leftSymbolInfo = info.SemanticModel.GetSymbolInfo(expression.Expression);
                // If the left side is a type (ITypeSymbol), use :: for scope resolution
                ITypeSymbol leftTypeSymbol = leftSymbolInfo.Symbol as ITypeSymbol;
                if (leftTypeSymbol != null && !useScopeResolution)
                {
                    useScopeResolution = true;
                    resolvedType = leftTypeSymbol;
                }
                // Also check if the member being accessed is static
                memberSymbolInfo = info.SemanticModel.GetSymbolInfo(expression);
                if (memberSymbolInfo.Symbol is IMethodSymbol methodSymbol && methodSymbol.IsStatic)
                {
                    useScopeResolution = true;
                    if (resolvedType == null)
                    {
                        resolvedType = methodSymbol.ContainingType;
                    }
                }
                
                // Also check if the left side is an identifier that refers to a type (e.g., "Console")
                // If it's a type, use scope resolution
                if (!useScopeResolution && expression.Expression is IdentifierNameSyntax identifier)
                {
                    var identifierSymbol = info.SemanticModel.GetSymbolInfo(identifier);
                    if (identifierSymbol.Symbol is INamedTypeSymbol typeSymbolFromIdentifier)
                    {
                        useScopeResolution = true;
                        resolvedType = typeSymbolFromIdentifier;
                    }
                    // Also check if it's a namespace or type name
                    else if (identifierSymbol.Symbol == null && memberSymbolInfo.Symbol != null)
                    {
                        // Might be a type name like "Console" - try to resolve as type
                        var typeSymbol = info.SemanticModel.GetTypeInfo(identifier).Type;
                        if (typeSymbol == null && memberSymbolInfo.Symbol is IMethodSymbol memberMethod && memberMethod.IsStatic)
                        {
                            // If member is static, the left side should be a type
                            useScopeResolution = true;
                            resolvedType = memberMethod.ContainingType;
                        }
                    }
                    // Also check: if the member is static and identifier resolves to null, assume it's a type
                    else if (identifierSymbol.Symbol == null && memberSymbolInfo.Symbol is IMethodSymbol staticMethod && staticMethod.IsStatic)
                    {
                        useScopeResolution = true;
                        resolvedType = staticMethod.ContainingType;
                    }
                }
                else if (memberSymbolInfo.Symbol is IFieldSymbol fieldSymbol && fieldSymbol.IsStatic)
                {
                    useScopeResolution = true;
                    if (resolvedType == null)
                    {
                        resolvedType = fieldSymbol.ContainingType;
                    }
                    
                    // Check if this is a MaxValue/MinValue/etc field on a primitive type
                    // These should be accessed via BaseTypeWrapper
                    string fieldName = fieldSymbol.Name;
                    if (resolvedType != null && 
                        (fieldName == "MaxValue" || fieldName == "MinValue" || fieldName == "Epsilon" || 
                         fieldName == "NaN" || fieldName == "NegativeInfinity" || fieldName == "PositiveInfinity"))
                    {
                        // Check if it's a primitive type
                        if (resolvedType.SpecialType != SpecialType.None)
                        {
                            // Convert to BaseTypeWrapper access
                            string typeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(resolvedType, info).Text ?? resolvedType.ToDisplayString();
                            typeName = typeName.Replace(".", "::").TrimStart(':');
                            if (!typeName.StartsWith("::"))
                            {
                                typeName = "::" + typeName;
                            }
                            // Return BaseTypeWrapper access instead of regular member access
                            StringData wrapperData = new StringData("NotNetRuntime::BaseTypeWrapper<" + typeName + " >::" + fieldName);
                            return wrapperData;
                        }
                    }
                }
                else if (memberSymbolInfo.Symbol is IPropertySymbol propSymbol)
                {
                    if (propSymbol.IsStatic)
                    {
                        useScopeResolution = true;
                        if (resolvedType == null)
                        {
                            resolvedType = propSymbol.ContainingType;
                        }
                        
                        // Static property - convert to getter method call: Type::get_PropertyName()
                        string propertyName = propSymbol.Name;
                        string getterName = "get_" + propertyName;
                        
                        // Generate the resolved type name
                        StringData resolvedTypeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(resolvedType, info);
                        if (resolvedTypeName != null && !string.IsNullOrEmpty(resolvedTypeName.Text))
                        {
                            string typeNameStr = resolvedTypeName.Text.TrimEnd(' ', '*', '&', '[');
                            data.AppendSameLine(typeNameStr);
                        }
                        else
                        {
                            data.AppendSameLine(left);
                        }
                        data.AppendSameLine("::");
                        data.AppendSameLine(getterName);
                        data.AppendSameLine("()");
                        return data;
                    }
                    else
                    {
                        // Instance property - convert to getter method call
                        // Properties in C++ are accessed via get_PropertyName() methods
                        string propertyName = propSymbol.Name;
                        string getterName = "get_" + propertyName;
                        
                        // Determine access operator
                        bool useArrow = false;
                        var leftTypeInfo = info?.SemanticModel?.GetTypeInfo(expression.Expression);
                        if (leftTypeInfo.HasValue && leftTypeInfo.Value.Type != null)
                        {
                            var leftType = leftTypeInfo.Value.Type;
                            if (leftType is IPointerTypeSymbol || 
                                (left.LocalType != null && left.LocalType.FullName != null && left.LocalType.FullName.EndsWith("*")))
                            {
                                useArrow = true;
                            }
                            else if (!leftType.IsValueType && leftType.SpecialType == SpecialType.None)
                            {
                                useArrow = true;
                            }
                        }
                        else if (left.LocalType != null)
                        {
                            var typeInfo = left.LocalType.GetTypeInfo();
                            if (typeInfo != null && !typeInfo.IsValueType)
                            {
                                useArrow = true;
                            }
                            else if (left.LocalType.FullName != null && left.LocalType.FullName.EndsWith("*"))
                            {
                                useArrow = true;
                            }
                        }
                        
                        data.AppendSameLine(left);
                        data.AppendSameLine(useArrow ? "->" : ".");
                        data.AppendSameLine(getterName);
                        data.AppendSameLine("()");
                        return data;
                    }
                }
            }
            
            // If we resolved a type from semantic model, use that instead of the generated left
            // This handles type aliases like Num -> System.Single
            if (useScopeResolution && resolvedType != null)
            {
                // Generate the resolved type name (handles type aliases)
                StringData resolvedTypeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(resolvedType, info);
                if (resolvedTypeName != null && !string.IsNullOrEmpty(resolvedTypeName.Text))
                {
                    // Remove pointer/array postfixes for type name in scope resolution
                    string typeNameStr = resolvedTypeName.Text.TrimEnd(' ', '*', '&', '[');
                    data.AppendSameLine(typeNameStr);
                }
                else
                {
                    // Fallback: use fully qualified name from type symbol
                    string fullName = resolvedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    fullName = fullName.Replace(".", "::");
                    if (!fullName.StartsWith("::"))
                    {
                        fullName = "::" + fullName;
                    }
                    data.AppendSameLine(fullName);
                }
            }
            else if (expression.Expression is IdentifierNameSyntax identifierCheck && left.Text.Trim() == identifierCheck.Identifier.Text)
            {
                // Direct fallback: if left is an identifier and matches well-known types, use fully qualified name
                string identifierText = identifierCheck.Identifier.Text;
                if (identifierText == "Console")
                {
                    useScopeResolution = true;
                    data.AppendSameLine("::System::Console");
                }
                else if (identifierText == "Math")
                {
                    useScopeResolution = true;
                    data.AppendSameLine("::System::Math");
                }
                else if (identifierText == "DateTime")
                {
                    useScopeResolution = true;
                    data.AppendSameLine("::System::DateTime");
                }
                else
                {
                    data.AppendSameLine(left);
                }
            }
            else
            {
                // Check if left is an identifier that should be a fully qualified type name
                // This handles cases like "Console.WriteLine" where Console should be ::System::Console
                if (expression.Expression is IdentifierNameSyntax identifier)
                {
                    string identifierName = identifier.Identifier.Text;
                    ITypeSymbol containingType = null;
                    
                    // First, try to get the containing type from the member symbol if it's static
                    if (info?.SemanticModel != null && memberSymbolInfo.Symbol != null && memberSymbolInfo.Symbol.IsStatic)
                    {
                        // The member is static, so the left side should be a type
                        if (memberSymbolInfo.Symbol is IMethodSymbol methodSym)
                        {
                            containingType = methodSym.ContainingType;
                        }
                        else if (memberSymbolInfo.Symbol is IPropertySymbol propSym)
                        {
                            containingType = propSym.ContainingType;
                        }
                        else if (memberSymbolInfo.Symbol is IFieldSymbol fieldSym)
                        {
                            containingType = fieldSym.ContainingType;
                        }
                    }
                    
                    // Also check for well-known static types like Console, Math, etc.
                    if (containingType == null && info?.SemanticModel != null)
                    {
                        // Try to resolve the identifier as a type
                        var identifierSymbol = info.SemanticModel.GetSymbolInfo(identifier);
                        if (identifierSymbol.Symbol is INamedTypeSymbol namedType)
                        {
                            containingType = namedType;
                        }
                        // If it's null but we have a static member, try to resolve by name
                        else if (identifierSymbol.Symbol == null && memberSymbolInfo.Symbol != null && memberSymbolInfo.Symbol.IsStatic)
                        {
                            // Try common static class names
                            if (identifierName == "Console")
                            {
                                // Resolve System.Console
                                var compilation = info.SemanticModel.Compilation;
                                containingType = compilation.GetTypeByMetadataName("System.Console");
                            }
                            else if (identifierName == "Math")
                            {
                                var compilation = info.SemanticModel.Compilation;
                                containingType = compilation.GetTypeByMetadataName("System.Math");
                            }
                            else if (identifierName == "DateTime")
                            {
                                var compilation = info.SemanticModel.Compilation;
                                containingType = compilation.GetTypeByMetadataName("System.DateTime");
                            }
                            // If we still don't have it, try getting from member's containing type
                            if (containingType == null)
                            {
                                if (memberSymbolInfo.Symbol is IMethodSymbol methodSym)
                                {
                                    containingType = methodSym.ContainingType;
                                }
                                else if (memberSymbolInfo.Symbol is IPropertySymbol propSym)
                                {
                                    containingType = propSym.ContainingType;
                                }
                                else if (memberSymbolInfo.Symbol is IFieldSymbol fieldSym)
                                {
                                    containingType = fieldSym.ContainingType;
                                }
                            }
                        }
                    }
                    
                    if (containingType != null)
                    {
                        // Check if left side is already fully qualified (starts with ::) or contains ::
                        // If so, we should use it directly instead of re-qualifying
                        string leftText = left.Text.Trim();
                        bool leftAlreadyQualified = leftText.StartsWith("::") || leftText.Contains("::");
                        
                        // Also check if the left side already contains the containing type name
                        // This prevents double qualification like TreeNode::TreeNode::bottomUpTree
                        if (leftAlreadyQualified)
                        {
                            // Check if left side already contains the containing type name
                            string containingTypeName = containingType.Name;
                            // Check if left already has the full type path including containing type
                            if (leftText.Contains("::" + containingTypeName + "::") || 
                                leftText.EndsWith("::" + containingTypeName) ||
                                leftText.Contains(containingTypeName + "::"))
                            {
                                // Left side already contains the containing type - use it directly
                                // This prevents double qualification like TreeNode::TreeNode::bottomUpTree
                                // or HashtableTest::HashtableTest::Test
                                data.AppendSameLine(left);
                            }
                            else
                            {
                                // Left side is qualified but doesn't contain the containing type
                                // This might be a nested type access - use it directly to avoid double qualification
                                data.AppendSameLine(left);
                            }
                        }
                        else
                        {
                            // Set useScopeResolution to true so we use :: operator
                            useScopeResolution = true;
                            resolvedType = containingType;
                            
                            // Generate fully qualified type name
                            StringData typeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(containingType, info);
                            if (typeName != null && !string.IsNullOrEmpty(typeName.Text))
                            {
                                string typeNameStr = typeName.Text.TrimEnd(' ', '*', '&', '[');
                                data.AppendSameLine(typeNameStr);
                            }
                            else
                            {
                                // Fallback: use fully qualified name from type symbol
                                string fullName = containingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                                fullName = fullName.Replace(".", "::");
                                if (!fullName.StartsWith("::"))
                                {
                                    fullName = "::" + fullName;
                                }
                                data.AppendSameLine(fullName);
                            }
                        }
                    }
                    else
                    {
                        data.AppendSameLine(left);
                    }
                }
                else
                {
                    data.AppendSameLine(left);
                }
            }
            
            if (useScopeResolution)
            {
                data.AppendSameLine("::");
            }
            else
            {
                // Check if left is a pointer/reference type - use -> instead of .
                bool useArrow = false;
                if (info?.SemanticModel != null)
                {
                    var leftTypeInfo = info.SemanticModel.GetTypeInfo(expression.Expression);
                    if (leftTypeInfo.Type != null)
                    {
                        // Check if it's a pointer type
                        if (leftTypeInfo.Type is IPointerTypeSymbol)
                        {
                            useArrow = true;
                        }
                        // Check if the type name ends with * (pointer)
                        else if (left.LocalType != null && left.LocalType.FullName != null && left.LocalType.FullName.EndsWith("*"))
                        {
                            useArrow = true;
                        }
                        // Check if it's a reference type (not value type and not primitive)
                        else if (!leftTypeInfo.Type.IsValueType && leftTypeInfo.Type.SpecialType == SpecialType.None)
                        {
                            // Reference type (class), use ->
                            useArrow = true;
                        }
                    }
                }
                else if (left.LocalType != null)
                {
                    // Fallback: check LocalType
                    var typeInfo = left.LocalType.GetTypeInfo();
                    if (typeInfo != null)
                    {
                        // Reference type (not value type), use ->
                        if (!typeInfo.IsValueType)
                        {
                            useArrow = true;
                        }
                    }
                    // Check if type name indicates pointer
                    else if (left.LocalType.FullName != null && left.LocalType.FullName.EndsWith("*"))
                    {
                        useArrow = true;
                    }
                }
                
                if (useArrow)
                {
                    // Pointer or reference type, use ->
                    data.AppendSameLine("->");
                }
                else
                {
                    // Value type or fallback, use .
                    data.AppendSameLine(".");
                }
            }
            
            // Final check: if right side is a common property name and we're accessing it on a type that likely has that property
            // This is a fallback for cases where semantic model doesn't detect it as a property
            // NOTE: This must happen BEFORE we append right, and we need to rebuild data if it's a property
            string rightText = right.Text.Trim();
            if (rightText == "Length" || rightText == "TotalSeconds" || rightText == "ToString" || rightText == "Count")
            {
                // Check if left side could be an array or collection type
                if (left.LocalType != null && left.LocalType.FullName != null)
                {
                    string leftTypeName = left.LocalType.FullName;
                    // If it's an array type or looks like it could have Length/Count property, convert to getter
                    if (leftTypeName.Contains("Array__G") || rightText == "Length" || rightText == "Count")
                    {
                        // Rebuild data from scratch to avoid duplication
                        data = new StringData();
                        data.AppendSameLine(left);
                        bool useArrow = leftTypeName.EndsWith("*") || leftTypeName.EndsWith(" *");
                        data.AppendSameLine(useArrow ? "->" : ".");
                        data.AppendSameLine("get_" + rightText);
                        data.AppendSameLine("()");
                        return data;
                    }
                }
                // Also check if this is a member access that should be a property getter
                // (e.g., span.TotalSeconds should be span.get_TotalSeconds())
                if (!useScopeResolution && info?.SemanticModel != null)
                {
                    // Check if this is ToString() on a primitive type
                    if (rightText == "ToString")
                    {
                        if (info?.SemanticModel != null)
                        {
                            var leftTypeInfo = info.SemanticModel.GetTypeInfo(expression.Expression);
                            if (leftTypeInfo.Type != null)
                            {
                                var leftType = leftTypeInfo.Type;
                                // Check if left type is a primitive type
                                if (leftType.SpecialType != SpecialType.None && leftType.IsValueType)
                                {
                                    // For primitives, use BaseTypeWrapper::ToString()
                                    // Need to wrap the value in BaseTypeWrapper
                                    string typeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(leftType, info).Text ?? leftType.ToDisplayString();
                                    typeName = typeName.Replace(".", "::").TrimStart(':');
                                    if (!typeName.StartsWith("::"))
                                    {
                                        typeName = "::" + typeName;
                                    }
                                    
                                    // Generate: NotNetRuntime::BaseTypeWrapper<Type>(value).ToString
                                    // Note: Don't add () here - let the invocation handler add it if needed
                                    data = new StringData();
                                    data.AppendSameLine("NotNetRuntime::BaseTypeWrapper<");
                                    data.AppendSameLine(typeName);
                                    data.AppendSameLine(" >(");
                                    data.AppendSameLine(left);
                                    data.AppendSameLine(").ToString");
                                    return data;
                                }
                            }
                        }
                    }
                    
                    // Try to detect if this is a property access
                    var memberInfo = info.SemanticModel.GetSymbolInfo(expression);
                    if (memberInfo.Symbol is IPropertySymbol)
                    {
                        // It's actually a property, use getter - rebuild data to avoid duplication
                        data = new StringData();
                        data.AppendSameLine(left);
                        bool useArrow = false;
                        if (info?.SemanticModel != null)
                        {
                            var leftTypeInfo2 = info.SemanticModel.GetTypeInfo(expression.Expression);
                            if (leftTypeInfo2.Type != null)
                            {
                                var leftType = leftTypeInfo2.Type;
                                if (leftType is IPointerTypeSymbol || 
                                    (!leftType.IsValueType && leftType.SpecialType == SpecialType.None))
                                {
                                    useArrow = true;
                                }
                            }
                        }
                        if (left.LocalType != null && left.LocalType.FullName != null)
                        {
                            // Fallback to LocalType
                            string leftTypeName = left.LocalType.FullName;
                            if (leftTypeName.EndsWith("*") || leftTypeName.EndsWith(" *"))
                            {
                                useArrow = true;
                            }
                        }
                        data.AppendSameLine(useArrow ? "->" : ".");
                        data.AppendSameLine("get_" + rightText);
                        data.AppendSameLine("()");
                        return data;
                    }
                }
            }
            
            data.AppendSameLine(right);
            
            return (data);
        }

        public StringData GenerateCodeIdentifierName(SyntaxNode passedExpression, ParsingInfo info)
        {
            IdentifierNameSyntax expression = (IdentifierNameSyntax)passedExpression;
            
            // Check if this identifier refers to a static member (field, property, method) or nested type
            if (info?.SemanticModel != null)
            {
                var symbolInfo = info.SemanticModel.GetSymbolInfo(expression);
                if (symbolInfo.Symbol != null)
                {
                    // Check if it's a static field or property
                    if (symbolInfo.Symbol is IFieldSymbol fieldSymbol && fieldSymbol.IsStatic)
                    {
                        // Static field - just return the field name
                        // The qualification will be handled by GenerateCodeMemberAccess
                        // This prevents double qualification like ::RayTraceBenchmark::Vec3::::RayTraceBenchmark::Vec3::Zero
                        StringData resultData = new StringData(expression.Identifier.Text);
                        return (resultData);
                    }
                    else if (symbolInfo.Symbol is IPropertySymbol propertySymbol && propertySymbol.IsStatic)
                    {
                        // Static property - just return the property name
                        // The qualification will be handled by GenerateCodeMemberAccess
                        // This prevents double qualification
                        StringData resultData = new StringData(expression.Identifier.Text);
                        return (resultData);
                    }
                    else if (symbolInfo.Symbol is IMethodSymbol methodSymbol && methodSymbol.IsStatic)
                    {
                        // Static method - just return the method name
                        // The qualification will be handled by GenerateCodeMemberAccess
                        // This prevents double qualification like ::RayTraceBenchmark::Vec3::::RayTraceBenchmark::Vec3::Dot
                        StringData resultData = new StringData(expression.Identifier.Text);
                        return (resultData);
                    }
                    else if (symbolInfo.Symbol is INamedTypeSymbol typeSymbol && typeSymbol.ContainingType != null)
                    {
                        // Nested type - need to qualify with containing type
                        // Generate the full nested type path: OuterType::InnerType::NestedType
                        StringData fullTypeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(typeSymbol, info);
                        if (fullTypeName != null && !string.IsNullOrEmpty(fullTypeName.Text))
                        {
                            string fullTypeNameStr = fullTypeName.Text.TrimEnd(' ', '*', '&', '[');
                            StringData resultData = new StringData(fullTypeNameStr);
                            return (resultData);
                        }
                        // Fallback: build it manually
                        StringData typeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(typeSymbol.ContainingType, info);
                        if (typeName != null && !string.IsNullOrEmpty(typeName.Text))
                        {
                            string typeNameStr = typeName.Text.TrimEnd(' ', '*', '&', '[');
                            StringData resultData = new StringData(typeNameStr);
                            resultData.AppendSameLine("::");
                            resultData.AppendSameLine(expression.Identifier.Text);
                            return (resultData);
                        }
                    }
                }
            }
            
            // Default: just return the identifier name
            StringData data = new StringData(expression.Identifier.Text);
            return (data);
        }

        public StringData GenerateCodeInvocation(SyntaxNode passedExpression, ParsingInfo info)
        {
            InvocationExpressionSyntax expression = (InvocationExpressionSyntax)passedExpression;
            
            // Check if this is a System.Math call that should be converted to libc math function
            if (info?.SemanticModel != null && expression.Expression != null)
            {
                var symbolInfo = info.SemanticModel.GetSymbolInfo(expression.Expression);
                if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
                {
                    // Check if it's a static method call to System.Math
                    if (methodSymbol.IsStatic && methodSymbol.ContainingType != null)
                    {
                        string containingTypeName = methodSymbol.ContainingType.ToDisplayString();
                        if (containingTypeName == "System.Math" || containingTypeName == "System.Math`1")
                        {
                            // Convert System.Math method to libc math function
                            string mathFunctionName = this.ConvertMathMethodToLibC(methodSymbol.Name, methodSymbol, expression.ArgumentList, info, out bool isInline);
                            if (mathFunctionName != null)
                            {
                                if (isInline)
                                {
                                    // For inline expressions like Min/Max, return the generated code directly
                                    return new StringData(mathFunctionName);
                                }
                                else
                                {
                                    StringData data = new StringData(mathFunctionName);
                                    StringData arguments = GenerateCodeArguments(expression.ArgumentList, info);
                                    data.AppendSameLine(arguments);
                                    return (data);
                                }
                            }
                        }
                    }
                }
                // Also check MemberAccessExpressionSyntax case (e.g., Math.Sqrt)
                else if (expression.Expression is MemberAccessExpressionSyntax memberAccess)
                {
                    var memberSymbolInfo = info.SemanticModel.GetSymbolInfo(memberAccess);
                    if (memberSymbolInfo.Symbol is IMethodSymbol memberMethodSymbol)
                    {
                        if (memberMethodSymbol.IsStatic && memberMethodSymbol.ContainingType != null)
                        {
                            string containingTypeName = memberMethodSymbol.ContainingType.ToDisplayString();
                            if (containingTypeName == "System.Math" || containingTypeName == "System.Math`1")
                            {
                                string mathFunctionName = this.ConvertMathMethodToLibC(memberMethodSymbol.Name, memberMethodSymbol, expression.ArgumentList, info, out bool isInline);
                                if (mathFunctionName != null)
                                {
                                    if (isInline)
                                    {
                                        // For inline expressions like Min/Max, return the generated code directly
                                        return new StringData(mathFunctionName);
                                    }
                                    else
                                    {
                                        StringData data = new StringData(mathFunctionName);
                                        StringData arguments = GenerateCodeArguments(expression.ArgumentList, info);
                                        data.AppendSameLine(arguments);
                                        return (data);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            
            // Default: generate normal method invocation
            StringData defaultData = GenerateCode(expression.Expression, info);
            
            // Check if this is a delegate invocation (expression.Expression is an identifier referring to a delegate)
            if (expression.Expression is IdentifierNameSyntax identifierExpr && info?.SemanticModel != null)
            {
                var symbolInfo = info.SemanticModel.GetSymbolInfo(identifierExpr);
                if (symbolInfo.Symbol is IParameterSymbol paramSymbol && paramSymbol.Type != null)
                {
                    // Check if parameter type is a delegate type
                    var paramType = paramSymbol.Type;
                    if (paramType.TypeKind == TypeKind.Delegate || paramType.BaseType?.Name == "MulticastDelegate" || paramType.BaseType?.Name == "Delegate")
                    {
                        // This is a delegate invocation - use ->Invoke() syntax
                        StringData delegateArgs = GenerateCodeArguments(expression.ArgumentList, info);
                        defaultData.AppendSameLine("->Invoke");
                        defaultData.AppendSameLine(delegateArgs);
                        return (defaultData);
                    }
                }
                else if (symbolInfo.Symbol is ILocalSymbol localSymbol && localSymbol.Type != null)
                {
                    // Check if local variable is a delegate type
                    var localType = localSymbol.Type;
                    if (localType.TypeKind == TypeKind.Delegate || localType.BaseType?.Name == "MulticastDelegate" || localType.BaseType?.Name == "Delegate")
                    {
                        // This is a delegate invocation - use ->Invoke() syntax
                        StringData delegateArgs = GenerateCodeArguments(expression.ArgumentList, info);
                        defaultData.AppendSameLine("->Invoke");
                        defaultData.AppendSameLine(delegateArgs);
                        return (defaultData);
                    }
                }
            }
            
            StringData defaultArguments = GenerateCodeArguments(expression.ArgumentList, info);
            defaultData.AppendSameLine(defaultArguments);
            return (defaultData);
        }
        
        /// <summary>
        /// Converts System.Math method names to their C standard library equivalents
        /// </summary>
        private string ConvertMathMethodToLibC(string methodName, IMethodSymbol methodSymbol, ArgumentListSyntax argumentList, ParsingInfo info, out bool isInline)
        {
            isInline = false;
            
            // Mark that math functions are being used
            sMathFunctionsUsed = true;
            
            // Map System.Math methods to C standard library functions
            // Note: For C++, we use <cmath> functions (which are in std namespace)
            // But for compatibility, we'll use the C-style functions from <math.h>
            switch (methodName)
            {
                // Trigonometric functions
                case "Sin":
                    return "sin";
                case "Cos":
                    return "cos";
                case "Tan":
                    return "tan";
                case "Asin":
                    return "asin";
                case "Acos":
                    return "acos";
                case "Atan":
                    return "atan";
                case "Atan2":
                    return "atan2";
                case "Sinh":
                    return "sinh";
                case "Cosh":
                    return "cosh";
                case "Tanh":
                    return "tanh";
                
                // Exponential and logarithmic functions
                case "Exp":
                    return "exp";
                case "Log":
                    return "log";  // Natural logarithm
                case "Log10":
                    return "log10";
                case "Pow":
                    return "pow";
                case "Sqrt":
                    return "sqrt";
                
                // Rounding and absolute value
                case "Floor":
                    return "floor";
                case "Ceiling":
                    return "ceil";
                case "Round":
                    return "round";  // Note: C99/C++11 standard
                case "Truncate":
                    return "trunc";  // Note: C99/C++11 standard
                case "Abs":
                    // Abs has overloads - choose the right C function based on parameter type
                    if (methodSymbol.Parameters.Length > 0)
                    {
                        var paramType = methodSymbol.Parameters[0].Type;
                        if (paramType.SpecialType == SpecialType.System_Single)
                        {
                            return "fabsf";  // C99 float version
                        }
                        else if (paramType.SpecialType == SpecialType.System_Double)
                        {
                            return "fabs";  // double version
                        }
                        else if (paramType.SpecialType == SpecialType.System_Int32 || 
                                 paramType.SpecialType == SpecialType.System_Int64)
                        {
                            return "abs";  // integer version (may need labs for long)
                        }
                    }
                    return "fabs";  // Default to double version
                
                // Min/Max - generate inline ternary expressions
                case "Max":
                    if (argumentList != null && argumentList.Arguments.Count >= 2)
                    {
                        isInline = true;
                        StringData arg1 = GenerateCode(argumentList.Arguments[0].Expression, info);
                        StringData arg2 = GenerateCode(argumentList.Arguments[1].Expression, info);
                        return $"(({arg1.Text}) > ({arg2.Text}) ? ({arg1.Text}) : ({arg2.Text}))";
                    }
                    return null;
                case "Min":
                    if (argumentList != null && argumentList.Arguments.Count >= 2)
                    {
                        isInline = true;
                        StringData arg1 = GenerateCode(argumentList.Arguments[0].Expression, info);
                        StringData arg2 = GenerateCode(argumentList.Arguments[1].Expression, info);
                        return $"(({arg1.Text}) < ({arg2.Text}) ? ({arg1.Text}) : ({arg2.Text}))";
                    }
                    return null;
                
                // Other functions
                case "Sign":
                    // Generate inline: (x > 0 ? 1 : (x < 0 ? -1 : 0))
                    if (argumentList != null && argumentList.Arguments.Count >= 1)
                    {
                        isInline = true;
                        StringData arg = GenerateCode(argumentList.Arguments[0].Expression, info);
                        return $"(({arg.Text}) > 0 ? 1 : (({arg.Text}) < 0 ? -1 : 0))";
                    }
                    return null;
                case "IEEERemainder":
                    // No direct C equivalent - use fmod and adjust
                    return null;
                case "BigMul":
                    // No direct C equivalent
                    return null;
                case "DivRem":
                    // No direct C equivalent - returns multiple values
                    return null;
                
                default:
                    return null;  // Unknown method, don't convert
            }
        }

        public StringData GenerateCodeArguments(ArgumentListSyntax arguments, ParsingInfo info)
        {
            StringData data = new StringData("(");
            bool first = true;
            
            // Get method symbol if available to check parameter types
            IMethodSymbol methodSymbol = null;
            if (info?.SemanticModel != null && arguments.Parent is InvocationExpressionSyntax invocation)
            {
                var symbolInfo = info.SemanticModel.GetSymbolInfo(invocation);
                methodSymbol = symbolInfo.Symbol as IMethodSymbol;
            }
            
            int paramIndex = 0;
            foreach (ArgumentSyntax argument in arguments.Arguments)
            {
                if (!first)
                {
                    data.AppendSameLine(", ");
                }
                first = false;
                
                // Check if argument is a string literal and parameter expects System.String BEFORE generating code
                // This ensures we convert the literal to a StringPool variable instead of generating raw string
                StringData arg = null;
                bool isStringLiteral = false;
                
                // First, check if the argument is a string literal
                if (argument.Expression is LiteralExpressionSyntax literal)
                {
                    object literalValue = literal.Token.Value;
                    if (literalValue is string stringLiteral)
                    {
                        // Check if the method parameter expects System.String
                        bool shouldConvert = false;
                        if (methodSymbol != null && paramIndex < methodSymbol.Parameters.Length)
                        {
                            var param = methodSymbol.Parameters[paramIndex];
                            string paramTypeName = param.Type?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) ?? "";
                            if (paramTypeName == "System.String" || paramTypeName == "string")
                            {
                                shouldConvert = true;
                            }
                        }
                        else if (info?.SemanticModel != null)
                        {
                            // Fallback: check argument type info to see if it's being used as a string
                            var argTypeInfo = info.SemanticModel.GetTypeInfo(argument.Expression);
                            if (argTypeInfo.Type != null)
                            {
                                var argType = argTypeInfo.Type;
                                if (argType.SpecialType == SpecialType.System_String)
                                {
                                    shouldConvert = true;
                                }
                            }
                            // Also check if the parent invocation is a known method that takes strings
                            // (like Console.WriteLine)
                            if (arguments.Parent is InvocationExpressionSyntax parentInvocation)
                            {
                                var invocationSymbol = info.SemanticModel.GetSymbolInfo(parentInvocation);
                                if (invocationSymbol.Symbol is IMethodSymbol invMethod)
                                {
                                    string methodName = invMethod.Name;
                                    string containingType = invMethod.ContainingType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) ?? "";
                                    // Common methods that take strings: Console.WriteLine, Debug.WriteLine, etc.
                                    if ((containingType == "System.Console" && methodName == "WriteLine") ||
                                        (containingType == "System.Console" && methodName == "Write"))
                                    {
                                        shouldConvert = true;
                                    }
                                }
                            }
                        }
                        
                        if (shouldConvert)
                        {
                            // Convert string literal to System::String using StringPool
                            string stringPoolName = StringPool.CreateString(stringLiteral);
                            arg = new StringData(stringPoolName);
                            isStringLiteral = true;
                        }
                    }
                }
                
                // If not a string literal, generate code normally
                if (!isStringLiteral)
                {
                    arg = GenerateCode(argument.Expression, info);
                }
                
                // Check if we need to convert value type to pointer for method call
                if (methodSymbol != null && paramIndex < methodSymbol.Parameters.Length)
                {
                    var param = methodSymbol.Parameters[paramIndex];
                    var argTypeInfo = info.SemanticModel?.GetTypeInfo(argument.Expression);
                    
                    // If parameter expects pointer but argument is value type, take address
                    if (argTypeInfo.HasValue && argTypeInfo.Value.Type != null && param.Type != null)
                    {
                        var argType = argTypeInfo.Value.Type;
                        string paramTypeStr = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeWithPostfixFromSymbol(param.Type, info).Text ?? "";
                        bool paramIsPointer = paramTypeStr.EndsWith("*") || paramTypeStr.EndsWith(" *");
                        
                        // If parameter is pointer and argument is value type (and not already a pointer), take address
                        if (paramIsPointer && argType.IsValueType && !arg.Text.EndsWith("*") && !arg.Text.StartsWith("&"))
                        {
                            // Check if argument type matches parameter type (when dereferenced)
                            arg.AppendSameLine("");
                            arg = new StringData("&" + arg.Text.Trim());
                        }
                        
                        // Also handle out/ref parameters - always pass address
                        if ((param.RefKind == RefKind.Out || param.RefKind == RefKind.Ref) && !arg.Text.StartsWith("&"))
                        {
                            arg = new StringData("&" + arg.Text.Trim());
                        }
                    }
                }
                
                data.AppendSameLine(arg);
                paramIndex++;
            }
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeBracketedArguments(BracketedArgumentListSyntax arguments, ParsingInfo info)
        {
            StringData data = new StringData("[");
            bool first = true;
            foreach (ArgumentSyntax argument in arguments.Arguments)
            {
                if (!first)
                {
                    data.AppendSameLine(", ");
                }
                first = false;
                StringData arg = GenerateCode(argument.Expression, info);
                data.AppendSameLine(arg);
            }
            data.AppendSameLine("]");
            return (data);
        }

        public StringData GenerateCodeLiteral(SyntaxNode passedExpression, ParsingInfo info)
        {
            LiteralExpressionSyntax expression = (LiteralExpressionSyntax)passedExpression;
            string literalText = expression.Token.Text;
            
            // Convert C# null to C++ NULL
            if (literalText == "null")
            {
                literalText = "static_cast<void*>(NULL)";
            }
            else if (literalText == "true")
            {
                literalText = "true";
            }
            else if (literalText == "false")
            {
                literalText = "false";
            }
            
            StringData data = new StringData(literalText);
            return (data);
        }

        public StringData GenerateCodeBinary(SyntaxNode passedExpression, ParsingInfo info)
        {
            BinaryExpressionSyntax expression = (BinaryExpressionSyntax)passedExpression;
            StringData left = GenerateCode(expression.Left, info);
            StringData right = GenerateCode(expression.Right, info);
            StringData data = new StringData();
            
            // Check if this is a custom type operator that needs to be converted to a method call
            bool useOperatorMethod = false;
            string operatorMethodName = null;
            ITypeSymbol leftType = null;
            ITypeSymbol rightType = null;
            
            if (info?.SemanticModel != null)
            {
                var leftTypeInfo = info.SemanticModel.GetTypeInfo(expression.Left);
                var rightTypeInfo = info.SemanticModel.GetTypeInfo(expression.Right);
                leftType = leftTypeInfo.Type;
                rightType = rightTypeInfo.Type;
                
                // Check if this is string concatenation (either operand is string or result is string)
                bool isStringConcatenation = false;
                if (expression.Kind() == SyntaxKind.AddExpression)
                {
                    // Check if either operand is System.String
                    if ((leftType != null && leftType.SpecialType == SpecialType.System_String) ||
                        (rightType != null && rightType.SpecialType == SpecialType.System_String))
                    {
                        isStringConcatenation = true;
                    }
                    // Also check if the result type is string
                    else
                    {
                        var binaryTypeInfo = info.SemanticModel.GetTypeInfo(expression);
                        if (binaryTypeInfo.Type != null && binaryTypeInfo.Type.SpecialType == SpecialType.System_String)
                        {
                            isStringConcatenation = true;
                        }
                    }
                }
                
                if (isStringConcatenation)
                {
                    // Convert string concatenation to System::String::Concat
                    // Need to ensure both operands are System::String *
                    // Convert string literals to StringPool variables if needed
                    StringData leftStr = left;
                    StringData rightStr = right;
                    
                    // Check if left is a string literal and convert it
                    if (expression.Left is LiteralExpressionSyntax leftLiteral && 
                        leftLiteral.Token.Value is string leftStringLiteral)
                    {
                        string stringPoolName = StringPool.CreateString(leftStringLiteral);
                        leftStr = new StringData(stringPoolName);
                    }
                    
                    // Check if right is a string literal and convert it
                    if (expression.Right is LiteralExpressionSyntax rightLiteral && 
                        rightLiteral.Token.Value is string rightStringLiteral)
                    {
                        string stringPoolName = StringPool.CreateString(rightStringLiteral);
                        rightStr = new StringData(stringPoolName);
                    }
                    
                    // Generate: System::String::Concat(left, right)
                    data.AppendSameLine("::System::String::Concat(");
                    data.AppendSameLine(leftStr);
                    data.AppendSameLine(", ");
                    data.AppendSameLine(rightStr);
                    data.AppendSameLine(")");
                    return data;
                }
                
                // Check if left or right is a custom type (not a primitive special type)
                // Vec3 is a struct (value type) but it's a custom type, not a primitive
                bool leftIsCustomType = leftType != null && 
                                       leftType.SpecialType == SpecialType.None && 
                                       leftType is INamedTypeSymbol;
                bool rightIsCustomType = rightType != null && 
                                        rightType.SpecialType == SpecialType.None && 
                                        rightType is INamedTypeSymbol;
                
                // Check if either operand is a custom type
                if (leftIsCustomType || rightIsCustomType)
                {
                    // Use the left type's operator if available, otherwise right type
                    ITypeSymbol operatorType = leftIsCustomType ? leftType : rightType;
                    if (operatorType != null && operatorType is INamedTypeSymbol)
                    {
                        useOperatorMethod = true;
                        // Map operator to method name
                        switch (expression.Kind())
                        {
                            case SyntaxKind.AddExpression:
                                operatorMethodName = "op_Addition";
                                break;
                            case SyntaxKind.SubtractExpression:
                                operatorMethodName = "op_Subtraction";
                                break;
                            case SyntaxKind.MultiplyExpression:
                                operatorMethodName = "op_Multiply";
                                break;
                            case SyntaxKind.DivideExpression:
                                operatorMethodName = "op_Division";
                                break;
                            case SyntaxKind.ModuloExpression:
                                operatorMethodName = "op_Modulus";
                                break;
                            default:
                                useOperatorMethod = false;
                                break;
                        }
                    }
                }
            }
            
            if (useOperatorMethod && operatorMethodName != null && leftType != null)
            {
                // Convert to operator method call: TypeName::op_Operator(left, right)
                // Get type name from left type
                StringData typeName = null;
                if (leftType != null)
                {
                    var typeNameData = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(leftType, info);
                    if (typeNameData != null)
                    {
                        typeName = typeNameData;
                        // Remove pointer/array postfixes for type name
                        string typeNameStr = typeName.Text.TrimEnd(' ', '*', '&', '[');
                        typeName = new StringData(typeNameStr);
                    }
                }
                
                if (typeName == null || string.IsNullOrEmpty(typeName.Text))
                {
                    // Fallback: use left type's display name
                    string fallbackName = leftType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace(".", "::");
                    if (!fallbackName.StartsWith("::"))
                    {
                        fallbackName = "::" + fallbackName;
                    }
                    typeName = new StringData(fallbackName);
                }
                
                data.AppendSameLine(typeName);
                data.AppendSameLine("::");
                data.AppendSameLine(operatorMethodName);
                data.AppendSameLine("(");
                data.AppendSameLine(left);
                data.AppendSameLine(", ");
                data.AppendSameLine(right);
                data.AppendSameLine(")");
            }
            else
            {
                // Standard operator syntax
                data.AppendSameLine(left);
                data.AppendSameLine(" ");
                data.AppendSameLine(expression.OperatorToken.Text);
                data.AppendSameLine(" ");
                data.AppendSameLine(right);
            }
            
            return (data);
        }

        public StringData GenerateCodeUnary(SyntaxNode passedExpression, ParsingInfo info)
        {
            PrefixUnaryExpressionSyntax prefixExpression = passedExpression as PrefixUnaryExpressionSyntax;
            PostfixUnaryExpressionSyntax postfixExpression = passedExpression as PostfixUnaryExpressionSyntax;
            
            SyntaxNode expression = prefixExpression ?? (SyntaxNode)postfixExpression;
            if (expression == null)
                return new StringData("");
                
            StringData data = new StringData();
            
            if (prefixExpression != null)
            {
                StringData operand = GenerateCode(prefixExpression.Operand, info);
                string opToken = prefixExpression.OperatorToken.Text;
                
                // Check if this is a unary minus on a custom type that needs op_UnaryNegation
                bool useOperatorMethod = false;
                ITypeSymbol operandType = null;
                
                if (info?.SemanticModel != null && opToken == "-")
                {
                    var operandTypeInfo = info.SemanticModel.GetTypeInfo(prefixExpression.Operand);
                    operandType = operandTypeInfo.Type;
                    
                    // Check if operand is a custom type
                    if (operandType != null && operandType.SpecialType == SpecialType.None && operandType is INamedTypeSymbol)
                    {
                        useOperatorMethod = true;
                    }
                }
                
                if (useOperatorMethod && operandType != null)
                {
                    // Convert to operator method call: TypeName::op_UnaryNegation(operand)
                    StringData typeName = null;
                    var typeNameData = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(operandType, info);
                    if (typeNameData != null)
                    {
                        typeName = typeNameData;
                        string typeNameStr = typeName.Text.TrimEnd(' ', '*', '&', '[');
                        typeName = new StringData(typeNameStr);
                    }
                    
                    if (typeName == null || string.IsNullOrEmpty(typeName.Text))
                    {
                        string fallbackName = operandType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace(".", "::");
                        if (!fallbackName.StartsWith("::"))
                        {
                            fallbackName = "::" + fallbackName;
                        }
                        typeName = new StringData(fallbackName);
                    }
                    
                    data.AppendSameLine(typeName);
                    data.AppendSameLine("::op_UnaryNegation(");
                    data.AppendSameLine(operand);
                    data.AppendSameLine(")");
                }
                else
                {
                    // Standard unary operator
                    data.AppendSameLine(opToken);
                    data.AppendSameLine(operand);
                }
            }
            else if (postfixExpression != null)
            {
                StringData operand = GenerateCode(postfixExpression.Operand, info);
                data.AppendSameLine(operand);
                data.AppendSameLine(postfixExpression.OperatorToken.Text);
            }
            
            return (data);
        }

        public StringData GenerateCodeConditional(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalExpressionSyntax expression = (ConditionalExpressionSyntax)passedExpression;
            StringData condition = GenerateCode(expression.Condition, info);
            StringData whenTrue = GenerateCode(expression.WhenTrue, info);
            StringData whenFalse = GenerateCode(expression.WhenFalse, info);
            
            StringData data = new StringData();
            data.AppendSameLine(condition);
            data.AppendSameLine(" ? ");
            data.AppendSameLine(whenTrue);
            data.AppendSameLine(" : ");
            data.AppendSameLine(whenFalse);
            
            return (data);
        }

        public StringData GenerateCodeCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            CastExpressionSyntax expression = (CastExpressionSyntax)passedExpression;
            StringData data = new StringData("(");
            
            // Get the actual type symbol and resolve type aliases
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(expression.Type).Type;
                if (typeSymbol == null)
                {
                    var symbolInfo = info.SemanticModel.GetSymbolInfo(expression.Type);
                    typeSymbol = symbolInfo.Symbol as ITypeSymbol;
                }
            }
            
            StringData type;
            if (typeSymbol != null)
            {
                // Use ReferenceGenerator to get the proper C++ type name, which handles type aliases
                // Cast to CppReferenceGenerator since GenerateCodeTypeWithPostfixFromSymbol is a specific method
                type = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeWithPostfixFromSymbol(typeSymbol, info) 
                    ?? GenerateCode(expression.Type, info);
            }
            else
            {
                // Fallback to generating from syntax
                type = GenerateCode(expression.Type, info);
            }
            
            data.AppendSameLine(type);
            data.AppendSameLine(")");
            StringData expressionData = GenerateCode(expression.Expression, info);
            data.AppendSameLine(expressionData);
            return (data);
        }

        public StringData GenerateCodeParenthesized(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParenthesizedExpressionSyntax expression = (ParenthesizedExpressionSyntax)passedExpression;
            StringData data = new StringData("(");
            StringData innerExpression = GenerateCode(expression.Expression, info);
            data.AppendSameLine(innerExpression);
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodePredefinedType(SyntaxNode passedExpression, ParsingInfo info)
        {
            PredefinedTypeSyntax expression = (PredefinedTypeSyntax)passedExpression;
            // PredefinedTypeSyntax is a type - use ReferenceGenerator to get proper C++ type name
            // This handles conversions like "byte" -> "::System::Byte"
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(expression).Type;
            }
            
            if (typeSymbol != null)
            {
                // Cast to CppReferenceGenerator to use the type symbol method
                StringData data = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(typeSymbol, info)
                    ?? new StringData(typeSymbol.ToDisplayString());
                return data;
            }
            
            // Fallback: try to map common keywords
            string keyword = expression.Keyword.ValueText;
            switch (keyword)
            {
                case "byte": return new StringData("::System::Byte");
                case "sbyte": return new StringData("::System::SByte");
                case "int": return new StringData("::System::Int32");
                case "uint": return new StringData("::System::UInt32");
                case "short": return new StringData("::System::Int16");
                case "ushort": return new StringData("::System::UInt16");
                case "long": return new StringData("::System::Int64");
                case "ulong": return new StringData("::System::UInt64");
                case "float": return new StringData("::System::Single");
                case "double": return new StringData("::System::Double");
                case "bool": return new StringData("::System::Boolean");
                case "char": return new StringData("::System::Char");
                case "string": return new StringData("::System::String");
                case "object": return new StringData("::System::Object");
                case "void": return new StringData("void");
                default:
                    return new StringData(keyword);
            }
        }

        public StringData GenerateCodeOmittedArraySize(SyntaxNode passedExpression, ParsingInfo info)
        {
            OmittedArraySizeExpressionSyntax expression = (OmittedArraySizeExpressionSyntax)passedExpression;
            // OmittedArraySizeExpressionSyntax appears in array initializers like "new int[] { ... }"
            // In expression context, this is empty (the size is omitted)
            StringData data = new StringData("");
            return (data);
        }

        public StringData GenerateCodeObjectCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ObjectCreationExpressionSyntax expression = (ObjectCreationExpressionSyntax)passedExpression;
            
            // Get type symbol to determine if it's a class or struct
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(expression.Type).Type;
                // Also try to get type from the expression itself if Type is not available
                if (typeSymbol == null)
                {
                    typeSymbol = info.SemanticModel.GetTypeInfo(expression).Type;
                }
            }
            
            StringData data = new StringData();
            
            // Get fully qualified type name from symbol if available
            string typeStr = null;
            if (typeSymbol != null)
            {
                StringData typeFromSymbol = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(typeSymbol, info);
                if (typeFromSymbol != null && !string.IsNullOrEmpty(typeFromSymbol.Text))
                {
                    typeStr = typeFromSymbol.Text.Trim();
                }
            }
            
            // Fallback to generating from syntax
            if (string.IsNullOrEmpty(typeStr))
            {
                StringData type = GenerateCode(expression.Type, info);
                typeStr = type.Text.Trim();
            }
            
            // For classes, use __Create__() method instead of "new Type()"
            // For structs (value types), use direct construction "Type(...)" without "new"
            // Check if typeSymbol indicates it's a class (reference type, not value type, not a special type)
            bool isClass = false;
            if (typeSymbol != null)
            {
                // Check TypeKind first (most reliable)
                if (typeSymbol is INamedTypeSymbol namedType && namedType.TypeKind == TypeKind.Class)
                {
                    isClass = true;
                }
                // Fallback to IsValueType check
                else if (!typeSymbol.IsValueType && typeSymbol.SpecialType == SpecialType.None)
                {
                    isClass = true;
                }
            }
            
            if (isClass)
            {
                // Class type - create instance and call __ctor__
                // Since __Create__ overloads may not be generated, we create the object directly
                // and call __ctor__ on it, similar to how __Create__ implementations work
                if (expression.ArgumentList != null && expression.ArgumentList.Arguments.Count > 0)
                {
                    // Generate a temporary variable name
                    string tempVarName = "__tempClass__" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    
                    // Add pre-statement to create the object and set interface map
                    StringData preStatement = new StringData();
                    preStatement.Append(typeStr);
                    preStatement.AppendSameLine(" * " + tempVarName + " = new ");
                    preStatement.AppendSameLine(typeStr);
                    preStatement.AppendSameLine("();\n");
                    preStatement.Append("NOTNET_ASSERT(");
                    // Get the class name without namespace for __GetInterfaceMap__
                    string className = typeStr;
                    if (className.Contains("::"))
                    {
                        className = className.Substring(className.LastIndexOf("::") + 2);
                    }
                    preStatement.AppendSameLine(typeStr);
                    preStatement.AppendSameLine("::__GetInterfaceMap__() != NULL, \"Interface map not set correctly!\");\n");
                    preStatement.Append(tempVarName);
                    preStatement.AppendSameLine("->m__InterfaceMap__ = ");
                    preStatement.AppendSameLine(typeStr);
                    preStatement.AppendSameLine("::__GetInterfaceMap__();\n");
                    if (info != null)
                    {
                        info.AddToPreStatements(preStatement);
                    }
                    
                    // Get constructor symbol to check for optional parameters
                    IMethodSymbol constructorSymbol = null;
                    if (info?.SemanticModel != null && typeSymbol is INamedTypeSymbol namedType)
                    {
                        var symbolInfo = info.SemanticModel.GetSymbolInfo(expression);
                        constructorSymbol = symbolInfo.Symbol as IMethodSymbol;
                        // If not found, try to find constructor by matching parameters
                        if (constructorSymbol == null && symbolInfo.CandidateSymbols.Length > 0)
                        {
                            constructorSymbol = symbolInfo.CandidateSymbols[0] as IMethodSymbol;
                        }
                    }
                    
                    // Generate __ctor__ call with arguments, filling in optional parameters
                    // Build argument list manually to avoid issues with argument concatenation
                    List<string> argList = new List<string>();
                    
                    // Generate provided arguments first
                    if (expression.ArgumentList != null && expression.ArgumentList.Arguments.Count > 0)
                    {
                        foreach (var arg in expression.ArgumentList.Arguments)
                        {
                            StringData argCode = GenerateCode(arg.Expression, info);
                            string singleArgText = argCode.Text.Trim();
                            if (!string.IsNullOrEmpty(singleArgText))
                            {
                                argList.Add(singleArgText);
                            }
                        }
                    }
                    
                    // Fill in optional parameters with default values if constructor symbol is available
                    if (constructorSymbol != null && constructorSymbol.Parameters.Length > argList.Count)
                    {
                        int providedArgCount = argList.Count;
                        for (int i = providedArgCount; i < constructorSymbol.Parameters.Length; i++)
                        {
                            var param = constructorSymbol.Parameters[i];
                            if (param.HasExplicitDefaultValue)
                            {
                                // Generate the default value
                                object defaultValue = param.ExplicitDefaultValue;
                                string defaultValueStr;
                                
                                if (defaultValue == null)
                                {
                                    defaultValueStr = "0";
                                }
                                else if (defaultValue is bool boolVal)
                                {
                                    defaultValueStr = boolVal ? "true" : "false";
                                }
                                else if (defaultValue is string)
                                {
                                    defaultValueStr = "NULL";
                                }
                                else if (defaultValue is float floatVal)
                                {
                                    // Format float literals correctly for C++
                                    // For 0, use 0.0f; for other values, format properly
                                    if (floatVal == 0.0f)
                                    {
                                        defaultValueStr = "0.0f";
                                    }
                                    else
                                    {
                                        string floatStr = floatVal.ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
                                        // Remove any existing 'f' suffix
                                        floatStr = floatStr.TrimEnd('f', 'F');
                                        // If it doesn't contain a decimal point or exponent, add .0
                                        if (!floatStr.Contains(".") && !floatStr.Contains("e") && !floatStr.Contains("E"))
                                        {
                                            floatStr += ".0";
                                        }
                                        defaultValueStr = floatStr + "f";
                                    }
                                }
                                else if (defaultValue is double doubleVal)
                                {
                                    // For double, don't add 'f' suffix
                                    defaultValueStr = doubleVal.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
                                }
                                else if (defaultValue is int || defaultValue is long || defaultValue is short || defaultValue is byte || 
                                         defaultValue is uint || defaultValue is ulong || defaultValue is ushort || defaultValue is sbyte)
                                {
                                    defaultValueStr = defaultValue.ToString();
                                }
                                else
                                {
                                    defaultValueStr = defaultValue.ToString();
                                }
                                
                                argList.Add(defaultValueStr);
                            }
                        }
                    }
                    
                    // Build the final argument string
                    StringData arguments = new StringData("(");
                    for (int i = 0; i < argList.Count; i++)
                    {
                        if (i > 0)
                        {
                            arguments.AppendSameLine(", ");
                        }
                        arguments.AppendSameLine(argList[i]);
                    }
                    arguments.AppendSameLine(")");
                    string argText = arguments.Text.Trim();
                    
                    // Add post-statement to call __ctor__
                    StringData postStatement = new StringData();
                    postStatement.Append(tempVarName);
                    postStatement.AppendSameLine("->__ctor__");
                    postStatement.AppendSameLine(argText);
                    postStatement.AppendSameLine(";");
                    if (info != null)
                    {
                        info.AddToPostStatements(postStatement);
                    }
                    
                    // Return the temp variable name
                    data = new StringData(tempVarName);
                }
                else
                {
                    // No arguments - use __Create__() which should exist
                    data.AppendSameLine(typeStr);
                    data.AppendSameLine("::__Create__()");
                }
            }
            else
            {
                // Value type (struct) - need to create temporary and call __ctor__
                // Structs use __ctor__ method instead of C++ constructor
                if (expression.ArgumentList != null && expression.ArgumentList.Arguments.Count > 0)
                {
                    // Generate a temporary variable name
                    string tempVarName = "__tempStruct__" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    
                    // Add pre-statement to declare the temp variable
                    StringData preStatement = new StringData();
                    preStatement.Append(typeStr);
                    preStatement.AppendSameLine(" " + tempVarName + ";");
                    if (info != null)
                    {
                        info.AddToPreStatements(preStatement);
                    }
                    
                    // Generate __ctor__ call with arguments
                    StringData arguments = GenerateCodeArguments(expression.ArgumentList, info);
                    string argText = arguments.Text.Trim();
                    if (argText.StartsWith("(") && argText.EndsWith(")"))
                    {
                        argText = argText.Substring(1, argText.Length - 2).Trim();
                    }
                    
                    // Add post-statement to call __ctor__
                    StringData postStatement = new StringData();
                    postStatement.Append(tempVarName);
                    postStatement.AppendSameLine(".__ctor__(");
                    postStatement.AppendSameLine(argText);
                    postStatement.AppendSameLine(");");
                    if (info != null)
                    {
                        info.AddToPostStatements(postStatement);
                    }
                    
                    // Return the temp variable name
                    data = new StringData(tempVarName);
                }
                else
                {
                    // No arguments - use default constructor
                    data.AppendSameLine(typeStr);
                    data.AppendSameLine("()");
                }
            }
            
            return (data);
        }

        public StringData GenerateCodeArrayCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ArrayCreationExpressionSyntax expression = (ArrayCreationExpressionSyntax)passedExpression;
            
            // Get element type symbol
            ITypeSymbol elementTypeSymbol = null;
            if (info?.SemanticModel != null)
            {
                var arrayTypeInfo = info.SemanticModel.GetTypeInfo(expression.Type);
                if (arrayTypeInfo.Type is IArrayTypeSymbol arrayType)
                {
                    elementTypeSymbol = arrayType.ElementType;
                }
            }
            
            StringData data = new StringData();
            
            // Check if array size is specified
            bool hasSize = false;
            StringData sizeExpr = null;
            if (expression.Type.RankSpecifiers.Count > 0)
            {
                var rankSpec = expression.Type.RankSpecifiers[0];
                if (rankSpec.Sizes.Count > 0 && !rankSpec.Sizes[0].IsKind(SyntaxKind.OmittedArraySizeExpression))
                {
                    hasSize = true;
                    sizeExpr = GenerateCode(rankSpec.Sizes[0], info);
                }
            }
            
            // Get fully qualified element type name from symbol if available
            string elementTypeStr = null;
            if (elementTypeSymbol != null)
            {
                StringData elementTypeFromSymbol = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(elementTypeSymbol, info);
                if (elementTypeFromSymbol != null && !string.IsNullOrEmpty(elementTypeFromSymbol.Text))
                {
                    elementTypeStr = elementTypeFromSymbol.Text.Trim();
                }
            }
            
            // Fallback to generating from syntax
            if (string.IsNullOrEmpty(elementTypeStr))
            {
                StringData type = GenerateCode(expression.Type.ElementType, info);
                elementTypeStr = type.Text.Trim();
            }
            
            // For classes (reference types), arrays should store pointers
            // So Array__G<Sphere> should become Array__G<Sphere *>
            // This matches the array type declaration fix we made earlier
            if (elementTypeSymbol != null && !elementTypeSymbol.IsValueType && elementTypeSymbol.SpecialType == SpecialType.None)
            {
                // It's a class type - add * to make it a pointer in the array
                if (!elementTypeStr.EndsWith("*") && !elementTypeStr.EndsWith(" *"))
                {
                    elementTypeStr = elementTypeStr + " *";
                }
            }
            
            // Check if there's an array initializer
            if (expression.Initializer != null && expression.Initializer.Expressions.Count > 0)
            {
                // Array with initializer: create array with count, then populate elements
                int elementCount = expression.Initializer.Expressions.Count;
                
                // Generate a temporary variable name for the array
                // This will be used in post-statements to populate the array
                string tempVarName = "__tempArray__" + Guid.NewGuid().ToString("N").Substring(0, 8);
                
                // Generate array creation code
                StringData arrayCreation = new StringData();
                arrayCreation.Append("::System::Array__G< ");
                arrayCreation.AppendSameLine(elementTypeStr);
                arrayCreation.AppendSameLine(" >::__Create__(");
                arrayCreation.AppendSameLine(elementCount.ToString());
                arrayCreation.AppendSameLine(")");
                
                // Add pre-statement to declare and initialize the temp variable
                StringData preStatement = new StringData();
                preStatement.Append("::System::Array__G< ");
                preStatement.AppendSameLine(elementTypeStr);
                preStatement.AppendSameLine(" > * " + tempVarName + " = ");
                preStatement.AppendSameLine(arrayCreation);
                preStatement.AppendSameLine(";");
                if (info != null)
                {
                    info.AddToPreStatements(preStatement);
                }
                
                // Add post-statements to populate the array
                int index = 0;
                foreach (ExpressionSyntax elementExpr in expression.Initializer.Expressions)
                {
                    StringData elementCode = GenerateCode(elementExpr, info);
                    StringData postStatement = new StringData();
                    postStatement.Append(tempVarName);
                    postStatement.AppendSameLine("->Item(" + index.ToString() + ") = ");
                    postStatement.AppendSameLine(elementCode);
                    postStatement.AppendSameLine(";");
                    
                    if (info != null)
                    {
                        info.AddToPostStatements(postStatement);
                    }
                    index++;
                }
                
                // Return the temp variable name
                data = new StringData(tempVarName);
            }
            else if (hasSize && sizeExpr != null)
            {
                // Array with size: use Array__G::__Create__(size)
                // Convert to Array__G<Type> format
                data.AppendSameLine("::System::Array__G< ");
                data.AppendSameLine(elementTypeStr);
                data.AppendSameLine(" >::__Create__(");
                data.AppendSameLine(sizeExpr);
                data.AppendSameLine(")");
            }
            else
            {
                // Empty array initializer: use Array__G<Type>::__Create__(0) or similar
                data.AppendSameLine("::System::Array__G< ");
                data.AppendSameLine(elementTypeStr);
                data.AppendSameLine(" >::__Create__(0)");
            }
            
            return (data);
        }

        public StringData GenerateCodeAssign(SyntaxNode passedExpression, ParsingInfo info)
        {
            AssignmentExpressionSyntax expression = (AssignmentExpressionSyntax)passedExpression;
            StringData left = GenerateCode(expression.Left, info);
            StringData right = GenerateCode(expression.Right, info);
            
            // Check if left side is an out/ref parameter - need to dereference it
            bool needsDereference = false;
            if (info?.SemanticModel != null && expression.Left != null)
            {
                // Check if it's an identifier that refers to a parameter
                if (expression.Left is IdentifierNameSyntax identifier)
                {
                    var symbolInfo = info.SemanticModel.GetSymbolInfo(identifier);
                    if (symbolInfo.Symbol is IParameterSymbol paramSymbol)
                    {
                        // If parameter is out or ref, we need to dereference it
                        if (paramSymbol.RefKind == RefKind.Out || paramSymbol.RefKind == RefKind.Ref)
                        {
                            needsDereference = true;
                            // Wrap left in *() to dereference
                            left = new StringData("*(" + left.Text.Trim() + ")");
                        }
                    }
                }
            }
            
            StringData data = new StringData();
            
            // Handle compound assignment operators (+=, -=, *=, /=, etc.)
            // For custom types, these need to be converted to operator method calls
            bool useOperatorMethod = false;
            string operatorMethodName = null;
            ITypeSymbol leftType = null;
            ITypeSymbol rightType = null;
            
            if (info?.SemanticModel != null)
            {
                var leftTypeInfo = info.SemanticModel.GetTypeInfo(expression.Left);
                var rightTypeInfo = info.SemanticModel.GetTypeInfo(expression.Right);
                leftType = leftTypeInfo.Type;
                rightType = rightTypeInfo.Type;
                
                // Check if left or right is a custom type (not a primitive special type)
                bool leftIsCustomType = leftType != null && 
                                       leftType.SpecialType == SpecialType.None && 
                                       leftType is INamedTypeSymbol;
                bool rightIsCustomType = rightType != null && 
                                        rightType.SpecialType == SpecialType.None && 
                                        rightType is INamedTypeSymbol;
                
                if (leftIsCustomType || rightIsCustomType)
                {
                    useOperatorMethod = true;
                    ITypeSymbol operatorType = leftIsCustomType ? leftType : rightType;
                    if (operatorType != null && operatorType is INamedTypeSymbol)
                    {
                        // Map operator to method name
                        if (expression.IsKind(SyntaxKind.AddAssignmentExpression))
                        {
                            operatorMethodName = "op_Addition";
                        }
                        else if (expression.IsKind(SyntaxKind.SubtractAssignmentExpression))
                        {
                            operatorMethodName = "op_Subtraction";
                        }
                        else if (expression.IsKind(SyntaxKind.MultiplyAssignmentExpression))
                        {
                            operatorMethodName = "op_Multiply";
                        }
                        else if (expression.IsKind(SyntaxKind.DivideAssignmentExpression))
                        {
                            operatorMethodName = "op_Division";
                        }
                        else if (expression.IsKind(SyntaxKind.ModuloAssignmentExpression))
                        {
                            operatorMethodName = "op_Modulus";
                        }
                    }
                }
            }
            
            if (useOperatorMethod && operatorMethodName != null && leftType != null)
            {
                // Convert to operator method call: TypeName::op_Operator(left, right)
                StringData typeName = null;
                var typeNameData = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(leftType, info);
                if (typeNameData != null)
                {
                    typeName = typeNameData;
                    string typeNameStr = typeName.Text.TrimEnd(' ', '*', '&', '[');
                    typeName = new StringData(typeNameStr);
                }
                
                if (typeName == null || string.IsNullOrEmpty(typeName.Text))
                {
                    string fallbackName = leftType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace(".", "::");
                    if (!fallbackName.StartsWith("::"))
                    {
                        fallbackName = "::" + fallbackName;
                    }
                    typeName = new StringData(fallbackName);
                }
                
                // Generate: left = TypeName::op_Operator(left, right)
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(typeName);
                data.AppendSameLine("::");
                data.AppendSameLine(operatorMethodName);
                data.AppendSameLine("(");
                data.AppendSameLine(left);
                data.AppendSameLine(", ");
                data.AppendSameLine(right);
                data.AppendSameLine(")");
            }
            else if (expression.IsKind(SyntaxKind.AddAssignmentExpression))
            {
                // += operator: left = left + right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" + ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.SubtractAssignmentExpression))
            {
                // -= operator: left = left - right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" - ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.MultiplyAssignmentExpression))
            {
                // *= operator: left = left * right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" * ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.DivideAssignmentExpression))
            {
                // /= operator: left = left / right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" / ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.ModuloAssignmentExpression))
            {
                // %= operator: left = left % right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" % ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.OrAssignmentExpression))
            {
                // |= operator: left = left | right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" | ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.AndAssignmentExpression))
            {
                // &= operator: left = left & right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" & ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.ExclusiveOrAssignmentExpression))
            {
                // ^= operator: left = left ^ right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" ^ ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.LeftShiftAssignmentExpression))
            {
                // <<= operator: left = left << right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" << ");
                data.AppendSameLine(right);
            }
            else if (expression.IsKind(SyntaxKind.RightShiftAssignmentExpression))
            {
                // >>= operator: left = left >> right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(left);  // Add left side again
                data.AppendSameLine(" >> ");
                data.AppendSameLine(right);
            }
            else
            {
                // Simple assignment: left = right
                data.AppendSameLine(left);
                data.AppendSameLine(" = ");
                data.AppendSameLine(right);
            }
            
            return (data);
        }

        public StringData GenerateCodeConditionalAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalAccessExpressionSyntax expression = (ConditionalAccessExpressionSyntax)passedExpression;
            StringData expressionData = GenerateCode(expression.Expression, info);
            StringData whenNotNull = GenerateCode(expression.WhenNotNull, info);
            
            StringData data = new StringData();
            data.AppendSameLine(expressionData);
            data.AppendSameLine("?.");
            data.AppendSameLine(whenNotNull);
            
            return (data);
        }

        public StringData GenerateCodeElementAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ElementAccessExpressionSyntax expression = (ElementAccessExpressionSyntax)passedExpression;
            StringData expressionData = GenerateCode(expression.Expression, info);
            StringData arguments = GenerateCodeBracketedArguments(expression.ArgumentList, info);
            
            // Check if this is an array access that should use ->Item() instead of []
            bool useItemAccessor = false;
            if (info?.SemanticModel != null)
            {
                var typeInfo = info.SemanticModel.GetTypeInfo(expression.Expression);
                if (typeInfo.Type != null)
                {
                    // Check if it's System::Array__G type (converted from C# arrays)
                    string typeName = typeInfo.Type.ToDisplayString();
                    // Arrays in .NET are converted to System::Array__G<...>*
                    if (typeName.Contains("System.Array") || 
                        (expressionData.LocalType != null && expressionData.LocalType.FullName?.StartsWith("::System::Array__G") == true))
                    {
                        useItemAccessor = true;
                    }
                    // Also check if it's an IArrayTypeSymbol (direct array type)
                    else if (typeInfo.Type is IArrayTypeSymbol)
                    {
                        useItemAccessor = true;
                    }
                }
            }
            
            StringData data = new StringData();
            data.AppendSameLine(expressionData);
            if (useItemAccessor)
            {
                // Use ->Item() for System::Array__G types
                data.AppendSameLine("->Item");
                // Generate arguments in parentheses instead of brackets
                StringData parenArguments = new StringData("(");
                bool first = true;
                foreach (var argument in expression.ArgumentList.Arguments)
                {
                    if (!first)
                    {
                        parenArguments.AppendSameLine(", ");
                    }
                    first = false;
                    StringData arg = GenerateCode(argument.Expression, info);
                    parenArguments.AppendSameLine(arg);
                }
                parenArguments.AppendSameLine(")");
                data.AppendSameLine(parenArguments);
            }
            else
            {
                // Use regular array indexing []
                data.AppendSameLine(arguments);
            }
            
            return (data);
        }

        public StringData GenerateCodeArrayIndexer(SyntaxNode passedExpression, ParsingInfo info)
        {
            // Array indexer is the same as element access in Roslyn
            return GenerateCodeElementAccess(passedExpression, info);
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

        public StringData GenerateCodeMemberBinding(SyntaxNode passedExpression, ParsingInfo info)
        {
            MemberBindingExpressionSyntax expression = (MemberBindingExpressionSyntax)passedExpression;
            StringData data = new StringData(expression.Name.Identifier.Text);
            return (data);
        }

        public StringData GenerateCodeLambda(SyntaxNode passedExpression, ParsingInfo info)
        {
            // For now, just return the expression as-is
            StringData data = new StringData("[lambda]");
            return (data);
        }

        public StringData GenerateCodeTypeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            TypeOfExpressionSyntax expression = (TypeOfExpressionSyntax)passedExpression;
            StringData data = new StringData("typeof(");
            StringData type = GenerateCode(expression.Type, info);
            data.AppendSameLine(type);
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeSizeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            SizeOfExpressionSyntax expression = (SizeOfExpressionSyntax)passedExpression;
            StringData data = new StringData("sizeof(");
            StringData type = GenerateCode(expression.Type, info);
            data.AppendSameLine(type);
            data.AppendSameLine(")");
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
            StringData type = GenerateCode(expression.Type, info);
            data.AppendSameLine(type);
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeIs(SyntaxNode passedExpression, ParsingInfo info)
        {
            StringData data = new StringData();
            SyntaxNode exprNode;
            SyntaxNode typeNode;
            
            if (passedExpression is IsPatternExpressionSyntax isPattern)
            {
                exprNode = isPattern.Expression;
                if (isPattern.Pattern is TypePatternSyntax typePattern)
                {
                    typeNode = typePattern.Type;
                }
                else
                {
                    typeNode = isPattern.Pattern;
                }
            }
            else if (passedExpression is BinaryExpressionSyntax binExpr && binExpr.Kind() == SyntaxKind.IsExpression)
            {
                exprNode = binExpr.Left;
                typeNode = binExpr.Right;
            }
            else
            {
                return new StringData();
            }
            
            // Convert 'is' expression to C++ type check
            // Format: ::NotNetRuntime::TypeCheck::IsInstanceOf<Type>(expr)
            StringData expressionData = GenerateCode(exprNode, info);
            
            // Get the type symbol for the type being checked
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null && typeNode != null)
            {
                var typeInfo = info.SemanticModel.GetTypeInfo(typeNode);
                typeSymbol = typeInfo.Type;
            }
            
            if (typeSymbol != null)
            {
                // Generate fully qualified type name
                StringData typeName = (LanguageManager.ReferenceGenerator as CppReferenceGenerator)?.GenerateCodeTypeFromSymbol(typeSymbol, info);
                if (typeName != null && !string.IsNullOrEmpty(typeName.Text))
                {
                    string typeNameStr = typeName.Text.TrimEnd(' ', '*', '&', '[');
                    data.AppendSameLine("::NotNetRuntime::TypeCheck::IsInstanceOf<");
                    data.AppendSameLine(typeNameStr);
                    data.AppendSameLine(">(");
                    data.AppendSameLine(expressionData);
                    data.AppendSameLine(")");
                }
                else
                {
                    // Fallback: use type name from node
                    StringData type = GenerateCode(typeNode, info);
                    string typeStr = type.Text.Trim();
                    data.AppendSameLine("::NotNetRuntime::TypeCheck::IsInstanceOf<");
                    data.AppendSameLine(typeStr);
                    data.AppendSameLine(">(");
                    data.AppendSameLine(expressionData);
                    data.AppendSameLine(")");
                }
            }
            else
            {
                // Fallback: generate type name from syntax
                StringData type = GenerateCode(typeNode, info);
                string typeStr = type.Text.Trim();
                data.AppendSameLine("::NotNetRuntime::TypeCheck::IsInstanceOf<");
                data.AppendSameLine(typeStr);
                data.AppendSameLine(">(");
                data.AppendSameLine(expressionData);
                data.AppendSameLine(")");
            }
            
            return (data);
        }

        public StringData GenerateCodeAs(SyntaxNode passedExpression, ParsingInfo info)
        {
            if (!(passedExpression is BinaryExpressionSyntax expression) || expression.Kind() != SyntaxKind.AsExpression)
            {
                return new StringData();
            }
            
            StringData data = new StringData();
            StringData expressionData = GenerateCode(expression.Left, info);
            data.AppendSameLine(expressionData);
            data.AppendSameLine(" as ");
            StringData type = GenerateCode(expression.Right, info);
            data.AppendSameLine(type);
            return (data);
        }

        public StringData GenerateCodeSwitch(SyntaxNode passedExpression, ParsingInfo info)
        {
            SwitchExpressionSyntax expression = (SwitchExpressionSyntax)passedExpression;
            StringData data = new StringData("switch (");
            StringData expressionData = GenerateCode(expression.GoverningExpression, info);
            data.AppendSameLine(expressionData);
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeThrow(SyntaxNode passedExpression, ParsingInfo info)
        {
            ThrowExpressionSyntax expression = (ThrowExpressionSyntax)passedExpression;
            StringData data = new StringData("throw ");
            StringData expressionData = GenerateCode(expression.Expression, info);
            data.AppendSameLine(expressionData);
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
                StringData arg = GenerateCode(item.Expression, info);
                data.AppendSameLine(arg);
            }
            data.AppendSameLine(")");
            return (data);
        }

        public StringData GenerateCodeAnonymousObject(SyntaxNode passedExpression, ParsingInfo info)
        {
            AnonymousObjectCreationExpressionSyntax expression = (AnonymousObjectCreationExpressionSyntax)passedExpression;
            StringData data = new StringData("{ ");
            bool first = true;
            foreach (var member in expression.Initializers)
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

        public StringData GenerateCodeQuery(SyntaxNode passedExpression, ParsingInfo info)
        {
            QueryExpressionSyntax expression = (QueryExpressionSyntax)passedExpression;
            StringData data = new StringData("[query]");
            return (data);
        }

        public StringData GenerateCodeInterpolatedString(SyntaxNode passedExpression, ParsingInfo info)
        {
            InterpolatedStringExpressionSyntax expression = (InterpolatedStringExpressionSyntax)passedExpression;
            StringData data = new StringData("\"");
            foreach (var content in expression.Contents)
            {
                if (content is InterpolatedStringTextSyntax text)
                {
                    data.AppendSameLine(text.TextToken.Text);
                }
                else if (content is InterpolationSyntax interpolation)
                {
                    data.AppendSameLine("{" + interpolation.Expression.ToString() + "}");
                }
            }
            data.AppendSameLine("\"");
            return (data);
        }

        public StringData GenerateCodeInterpolation(SyntaxNode passedExpression, ParsingInfo info)
        {
            InterpolationSyntax expression = (InterpolationSyntax)passedExpression;
            StringData data = new StringData("{" + expression.Expression.ToString() + "}");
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

            if (expression is MemberAccessExpressionSyntax)
            {
                del = ParseMemberAccess;
            }
            else if (expression is IdentifierNameSyntax)
            {
                del = ParseIdentifierName;
            }
            else if (expression is InvocationExpressionSyntax)
            {
                del = ParseInvocation;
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
            else if (expression is ConditionalExpressionSyntax)
            {
                del = ParseConditional;
            }
            else if (expression is CastExpressionSyntax)
            {
                del = ParseCast;
            }
            else if (expression is ParenthesizedExpressionSyntax)
            {
                del = ParseParenthesized;
            }
            else if (expression is PredefinedTypeSyntax)
            {
                del = ParsePredefinedType;
            }
            else if (expression is OmittedArraySizeExpressionSyntax)
            {
                del = ParseOmittedArraySize;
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
            else if (expression is ConditionalAccessExpressionSyntax)
            {
                del = ParseConditionalAccess;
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
            else if (expression is TypeOfExpressionSyntax)
            {
                del = ParseTypeOf;
            }
            else if (expression is SizeOfExpressionSyntax)
            {
                del = ParseSizeOf;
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
            else if (expression is IsPatternExpressionSyntax || (expression is BinaryExpressionSyntax binExpr && binExpr.Kind() == SyntaxKind.IsExpression))
            {
                del = ParseIs;
            }
            else if (expression is BinaryExpressionSyntax asExpr && asExpr.Kind() == SyntaxKind.AsExpression)
            {
                del = ParseAs;
            }
            else if (expression is SwitchExpressionSyntax)
            {
                del = ParseSwitch;
            }
            else if (expression is ThrowExpressionSyntax)
            {
                del = ParseThrow;
            }
            else if (expression is TupleExpressionSyntax)
            {
                del = ParseTuple;
            }
            else if (expression is AnonymousObjectCreationExpressionSyntax)
            {
                del = ParseAnonymousObject;
            }
            else if (expression is QueryExpressionSyntax)
            {
                del = ParseQuery;
            }
            else if (expression is InterpolatedStringExpressionSyntax)
            {
                del = ParseInterpolatedString;
            }
            else if (expression is InterpolationSyntax)
            {
                del = ParseInterpolation;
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
            ParseExpression(expression.Name, info);
        }

        public void ParseIdentifierName(SyntaxNode passedExpression, ParsingInfo info)
        {
            IdentifierNameSyntax expression = (IdentifierNameSyntax)passedExpression;
            // Do nothing - just an identifier
        }

        public void ParseInvocation(SyntaxNode passedExpression, ParsingInfo info)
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

        public void ParseLiteral(SyntaxNode passedExpression, ParsingInfo info)
        {
            LiteralExpressionSyntax expression = (LiteralExpressionSyntax)passedExpression;
            // Do nothing - literal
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
            
            SyntaxNode expression = prefixExpression ?? (SyntaxNode)postfixExpression;
            if (expression != null)
            {
                if (prefixExpression != null)
                {
                    ParseExpression(prefixExpression.Operand, info);
                }
                else if (postfixExpression != null)
                {
                    ParseExpression(postfixExpression.Operand, info);
                }
            }
        }

        public void ParseConditional(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalExpressionSyntax expression = (ConditionalExpressionSyntax)passedExpression;
            ParseExpression(expression.Condition, info);
            ParseExpression(expression.WhenTrue, info);
            ParseExpression(expression.WhenFalse, info);
        }

        public void ParseCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            CastExpressionSyntax expression = (CastExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
        }

        public void ParseParenthesized(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParenthesizedExpressionSyntax expression = (ParenthesizedExpressionSyntax)passedExpression;
            // Just parse the inner expression - parentheses don't affect parsing
            ParseExpression(expression.Expression, info);
        }

        public void ParsePredefinedType(SyntaxNode passedExpression, ParsingInfo info)
        {
            // PredefinedTypeSyntax is a type, not an expression, so no parsing needed
            // This should rarely appear in expression context
        }

        public void ParseOmittedArraySize(SyntaxNode passedExpression, ParsingInfo info)
        {
            // OmittedArraySizeExpressionSyntax has nothing to parse - it's an omitted size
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
            if (expression.Type.RankSpecifiers.Count > 0)
            {
                var rankSpec = expression.Type.RankSpecifiers[0];
                if (rankSpec.Sizes.Count > 0)
                {
                    foreach (var size in rankSpec.Sizes)
                    {
                        ParseExpression(size, info);
                    }
                }
            }
        }

        public void ParseAssign(SyntaxNode passedExpression, ParsingInfo info)
        {
            AssignmentExpressionSyntax expression = (AssignmentExpressionSyntax)passedExpression;
            ParseExpression(expression.Left, info);
            ParseExpression(expression.Right, info);
        }

        public void ParseConditionalAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ConditionalAccessExpressionSyntax expression = (ConditionalAccessExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
            ParseExpression(expression.WhenNotNull, info);
        }

        public void ParseElementAccess(SyntaxNode passedExpression, ParsingInfo info)
        {
            ElementAccessExpressionSyntax expression = (ElementAccessExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
            if (expression.ArgumentList != null)
            {
                foreach (ArgumentSyntax argument in expression.ArgumentList.Arguments)
                {
                    ParseExpression(argument.Expression, info);
                }
            }
        }

        public void ParseThisReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ThisExpressionSyntax expression = (ThisExpressionSyntax)passedExpression;
            // Do nothing - this reference
        }

        public void ParseBaseReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            BaseExpressionSyntax expression = (BaseExpressionSyntax)passedExpression;
            // Do nothing - base reference
        }

        public void ParseMemberBinding(SyntaxNode passedExpression, ParsingInfo info)
        {
            MemberBindingExpressionSyntax expression = (MemberBindingExpressionSyntax)passedExpression;
            // Do nothing - member binding
        }

        public void ParseLambda(SyntaxNode passedExpression, ParsingInfo info)
        {
            // Do nothing for now
        }

        public void ParseTypeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            TypeOfExpressionSyntax expression = (TypeOfExpressionSyntax)passedExpression;
            ParseExpression(expression.Type, info);
        }

        public void ParseSizeOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            SizeOfExpressionSyntax expression = (SizeOfExpressionSyntax)passedExpression;
            ParseExpression(expression.Type, info);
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
            ParseExpression(expression.Type, info);
        }

        public void ParseIs(SyntaxNode passedExpression, ParsingInfo info)
        {
            SyntaxNode exprNode;
            SyntaxNode typeNode;
            
            if (passedExpression is IsPatternExpressionSyntax isPattern)
            {
                exprNode = isPattern.Expression;
                if (isPattern.Pattern is TypePatternSyntax typePattern)
                {
                    typeNode = typePattern.Type;
                }
                else
                {
                    typeNode = isPattern.Pattern;
                }
            }
            else if (passedExpression is BinaryExpressionSyntax binExpr && binExpr.Kind() == SyntaxKind.IsExpression)
            {
                exprNode = binExpr.Left;
                typeNode = binExpr.Right;
            }
            else
            {
                return;
            }
            
            ParseExpression(exprNode, info);
            ParseExpression(typeNode, info);
        }

        public void ParseAs(SyntaxNode passedExpression, ParsingInfo info)
        {
            if (!(passedExpression is BinaryExpressionSyntax expression) || expression.Kind() != SyntaxKind.AsExpression)
            {
                return;
            }
            
            ParseExpression(expression.Left, info);
            ParseExpression(expression.Right, info);
        }

        public void ParseSwitch(SyntaxNode passedExpression, ParsingInfo info)
        {
            SwitchExpressionSyntax expression = (SwitchExpressionSyntax)passedExpression;
            ParseExpression(expression.GoverningExpression, info);
        }

        public void ParseThrow(SyntaxNode passedExpression, ParsingInfo info)
        {
            ThrowExpressionSyntax expression = (ThrowExpressionSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
        }

        public void ParseTuple(SyntaxNode passedExpression, ParsingInfo info)
        {
            TupleExpressionSyntax expression = (TupleExpressionSyntax)passedExpression;
            foreach (var item in expression.Arguments)
            {
                ParseExpression(item.Expression, info);
            }
        }

        public void ParseAnonymousObject(SyntaxNode passedExpression, ParsingInfo info)
        {
            AnonymousObjectCreationExpressionSyntax expression = (AnonymousObjectCreationExpressionSyntax)passedExpression;
            foreach (var member in expression.Initializers)
            {
                ParseExpression(member, info);
            }
        }

        public void ParseQuery(SyntaxNode passedExpression, ParsingInfo info)
        {
            QueryExpressionSyntax expression = (QueryExpressionSyntax)passedExpression;
            // Do nothing for now
        }

        public void ParseInterpolatedString(SyntaxNode passedExpression, ParsingInfo info)
        {
            InterpolatedStringExpressionSyntax expression = (InterpolatedStringExpressionSyntax)passedExpression;
            foreach (var content in expression.Contents)
            {
                if (content is InterpolatedStringTextSyntax text)
                {
                    // Do nothing for text content
                }
                else if (content is InterpolationSyntax interpolation)
                {
                    ParseExpression(interpolation.Expression, info);
                }
            }
        }

        public void ParseInterpolation(SyntaxNode passedExpression, ParsingInfo info)
        {
            InterpolationSyntax expression = (InterpolationSyntax)passedExpression;
            ParseExpression(expression.Expression, info);
        }

        // Missing interface methods - added as stubs for now
        public StringData GenerateCodeAddressDereference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeAddressOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeAddressOut(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeAddressReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeAnonymousMethod(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeArgumentList(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeArguments((ArgumentListSyntax)passedExpression, info);
        }

        public StringData GenerateCodeArgumentReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeCanCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeCondition(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeConditional(passedExpression, info);
        }

        public StringData GenerateCodeDelegateCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeDelegateInvoke(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeInvocation(passedExpression, info);
        }

        public StringData GenerateCodeEventReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeFieldOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeMemberAccess(passedExpression, info);
        }

        public StringData GenerateCodeFieldReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeMemberAccess(passedExpression, info);
        }

        public StringData GenerateCodeGenericDefault(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeDefault(passedExpression, info);
        }

        public StringData GenerateCodeMemberInitializer(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeMethodInvoke(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeInvocation(passedExpression, info);
        }

        public StringData GenerateCodeMethodInvokeArguments(SyntaxNode arguments, ParsingInfo info)
        {
            if (arguments is ArgumentListSyntax argList)
            {
                return GenerateCodeArguments(argList, info);
            }
            return GenerateCode(arguments, info);
        }

        public StringData GenerateCodeMethodOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeMemberAccess(passedExpression, info);
        }

        public StringData GenerateCodeMethodReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeIdentifierName(passedExpression, info);
        }

        public StringData GenerateCodeNullCoalescing(SyntaxNode passedExpression, ParsingInfo info)
        {
            if (passedExpression is BinaryExpressionSyntax binary && binary.Kind() == SyntaxKind.CoalesceExpression)
            {
                return GenerateCodeBinary(binary, info);
            }
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodePropertyIndexer(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeElementAccess(passedExpression, info);
        }

        public StringData GenerateCodePropertyReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeMemberAccess(passedExpression, info);
        }

        public StringData GenerateCodeSnippet(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeStackAllocate(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeTryCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeAs(passedExpression, info);
        }

        public StringData GenerateCodeTypedReferenceCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeTypeOfTypedReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeTypeReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeIdentifierName(passedExpression, info);
        }

        public StringData GenerateCodeValueOfTypedReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeVariableDeclaration(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCode(passedExpression, info);
        }

        public StringData GenerateCodeVariableReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            return GenerateCodeIdentifierName(passedExpression, info);
        }

        public void ParseAddressDereference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseAddressOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseAddressOut(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseAddressReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseAnonymousMethod(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseLambda(passedExpression, info);
        }

        public void ParseArgumentList(SyntaxNode passedExpression, ParsingInfo info)
        {
            if (passedExpression is ArgumentListSyntax argList)
            {
                foreach (var arg in argList.Arguments)
                {
                    ParseExpression(arg.Expression, info);
                }
            }
        }

        public void ParseArgumentReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseArrayIndexer(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseElementAccess(passedExpression, info);
        }

        public void ParseBlock(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseCanCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseIs(passedExpression, info);
        }

        public void ParseCondition(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseConditional(passedExpression, info);
        }

        public void ParseDelegateCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseDelegateInvoke(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseInvocation(passedExpression, info);
        }

        public void ParseEventReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseFieldOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseMemberAccess(passedExpression, info);
        }

        public void ParseFieldReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseMemberAccess(passedExpression, info);
        }

        public void ParseGenericDefault(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseDefault(passedExpression, info);
        }

        public void ParseMemberInitializer(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseMethodInvoke(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseInvocation(passedExpression, info);
        }

        public void ParseMethodOf(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseMemberAccess(passedExpression, info);
        }

        public void ParseMethodReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseIdentifierName(passedExpression, info);
        }

        public void ParseNullCoalescing(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseBinary(passedExpression, info);
        }

        public void ParsePropertyIndexer(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseElementAccess(passedExpression, info);
        }

        public void ParsePropertyReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseMemberAccess(passedExpression, info);
        }

        public void ParseSnippet(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseStackAllocate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseTryCast(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseAs(passedExpression, info);
        }

        public void ParseTypedReferenceCreate(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseTypeOfTypedReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseTypeReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseIdentifierName(passedExpression, info);
        }

        public void ParseValueOfTypedReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseVariableDeclaration(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseExpression(passedExpression, info);
        }

        public void ParseVariableReference(SyntaxNode passedExpression, ParsingInfo info)
        {
            ParseIdentifierName(passedExpression, info);
        }

        private char[] mFloatNumbers = { '.', 'e', 'E' };
        private IDictionary<Type, GenerateExpressionDelegate> sGenerateDelegates = new Dictionary<Type, GenerateExpressionDelegate>();
        private IDictionary<Type, ParseExpressionDelegate> sParseDelegates = new Dictionary<Type, ParseExpressionDelegate>();
    }
}