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
    public class CppReferenceGenerator : IReferenceGenerator
    {
        // Interface methods - take SyntaxNode
        public StringData GenerateCodeMethodReference(SyntaxNode methodReference, ParsingInfo info)
        {
            IMethodSymbol methodSymbol = null;
            if (info?.SemanticModel != null)
            {
                methodSymbol = info.SemanticModel.GetSymbolInfo(methodReference).Symbol as IMethodSymbol;
                if (methodSymbol == null && methodReference is IdentifierNameSyntax identifier)
                {
                    var symbolInfo = info.SemanticModel.GetSymbolInfo(identifier);
                    methodSymbol = symbolInfo.Symbol as IMethodSymbol;
                }
            }

            if (methodSymbol != null)
            {
                return GenerateCodeMethodReference(methodSymbol, info);
            }

            // Fallback - try to extract name from syntax
            string methodName = methodReference.ToString();
            methodName = LanguageManager.NameFixup.UnmangleMethodName(methodName, false);
            methodName = LanguageManager.NameFixup.ConvertMethodName(methodName, methodReference, out info.MethodType);
            info.MethodName = methodName;
            return new StringData(methodName);
        }

        // Internal helper
        private StringData GenerateCodeMethodReference(IMethodSymbol methodSymbol, ParsingInfo info)
        {
            string methodName;
            if (methodSymbol.Name == ".ctor")
            {
                // If constructor, use the type name
                ITypeSymbol declaringType = methodSymbol.ContainingType;
                methodName = declaringType.ToDisplayString();
            }
            else
            {
                // otherwise can use the method name
                methodName = methodSymbol.Name;
                
                // Handle generic arguments if any
                if (methodSymbol.TypeArguments.Length > 0)
                {
                    methodName += "<";
                    for (int i = 0; i < methodSymbol.TypeArguments.Length; i++)
                    {
                        if (i > 0)
                            methodName += ", ";
                        methodName += methodSymbol.TypeArguments[i].ToDisplayString();
                    }
                    methodName += ">";
                }
            }
            
            methodName = LanguageManager.NameFixup.UnmangleMethodName(methodName, false);
            // Convert IMethodSymbol to SyntaxNode for the interface method
            SyntaxNode methodNode = methodSymbol.DeclaringSyntaxReferences.Length > 0 
                ? methodSymbol.DeclaringSyntaxReferences[0].GetSyntax() 
                : null;
            methodName = LanguageManager.NameFixup.ConvertMethodName(methodName, methodNode, out info.MethodType);
            info.MethodName = methodName;
            info.MethodReference = methodSymbol;
            StringData data = new StringData(methodName);
            
            return (data);
        }

        public StringData GenerateCodeTypeReference(SyntaxNode typeReference, ParsingInfo info)
        {
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(typeReference).Type;
                if (typeSymbol == null)
                {
                    var symbolInfo = info.SemanticModel.GetSymbolInfo(typeReference);
                    typeSymbol = symbolInfo.Symbol as ITypeSymbol;
                }
            }

            if (typeSymbol != null)
            {
                return GenerateCodeTypeReference(typeSymbol, info);
            }

            // Fallback
            string text = GenerateCodeTypeReferenceAsString(typeReference, info);
            StringData data = new StringData(text);
            return data;
        }

        public string GenerateCodeTypeReferenceAsString(SyntaxNode typeReference, ParsingInfo info)
        {
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(typeReference).Type;
                if (typeSymbol == null)
                {
                    var symbolInfo = info.SemanticModel.GetSymbolInfo(typeReference);
                    typeSymbol = symbolInfo.Symbol as ITypeSymbol;
                }
            }

            if (typeSymbol != null)
            {
                return GenerateCodeTypeReferenceAsString(typeSymbol, info);
            }

            // Fallback
            return typeReference.ToString();
        }

        // Internal helper
        private StringData GenerateCodeTypeReference(ITypeSymbol typeSymbol, ParsingInfo info)
        {
            string text = GenerateCodeTypeReferenceAsString(typeSymbol, info);
            StringData data = new StringData(text);
            data.LocalType = LanguageManager.LocalTypeManager.GetLocalType(typeSymbol, text);
            return (data);
        }

        // Internal helper
        private string GenerateCodeTypeReferenceAsString(ITypeSymbol typeSymbol, ParsingInfo info)
        {
            return (GenerateCodeTypeReferenceAsString(typeSymbol, info, false));
        }

        private string GenerateCodeTypeReferenceAsString(ITypeSymbol typeSymbol, ParsingInfo info, bool nestedGeneric)
        {
            StringBuilder data = new StringBuilder();
            
            // Handle nested types - include containing type(s) before the type name
            if (typeSymbol is INamedTypeSymbol namedType && namedType.ContainingType != null)
            {
                // This is a nested type - build the full path including containing types
                List<string> typePath = new List<string>();
                INamedTypeSymbol currentType = namedType;
                
                // Collect all containing types (from innermost to outermost)
                while (currentType != null)
                {
                    typePath.Insert(0, currentType.Name);
                    currentType = currentType.ContainingType;
                }
                
                // Handle namespace
                if (namedType.ContainingNamespace != null && !string.IsNullOrEmpty(namedType.ContainingNamespace.Name))
                {
                    string nameSpace = namedType.ContainingNamespace.ToDisplayString();
                    nameSpace = nameSpace.Replace(".", "::");
                    if (!nameSpace.StartsWith("<"))
                    {
                        // Avoid incorrect namespace (when starting with "<")
                        nameSpace = LanguageManager.NameFixup.GetSafeName(nameSpace);
                        data.Append(nameSpace);
                        data.Append("::");
                    }
                }
                
                // Build the type path: OuterType::InnerType::NestedType
                string fullTypePath = string.Join("::", typePath);
                data.Append(fullTypePath);
                
                // Handle generic arguments for the innermost type
                if (namedType.TypeArguments.Length > 0)
                {
                    data.Append("<");
                    for (int i = 0; i < namedType.TypeArguments.Length; i++)
                    {
                        if (i > 0)
                            data.Append(", ");
                        data.Append(namedType.TypeArguments[i].ToDisplayString());
                    }
                    data.Append(">");
                }
            }
            else
            {
                // Not a nested type - handle normally
                // Handle namespace
                if (typeSymbol.ContainingNamespace != null && !string.IsNullOrEmpty(typeSymbol.ContainingNamespace.Name))
                {
                    string nameSpace = typeSymbol.ContainingNamespace.ToDisplayString();
                    nameSpace = nameSpace.Replace(".", "::");
                    if (!nameSpace.StartsWith("<"))
                    {
                        // Avoid incorrect namespace (when starting with "<")
                        nameSpace = LanguageManager.NameFixup.GetSafeName(nameSpace);
                        data.Append(nameSpace);
                        data.Append("::");
                    }
                }
                
                // Handle type name
                string typeName = typeSymbol.Name;
                if (typeSymbol is INamedTypeSymbol namedType2)
                {
                    // Handle generic arguments
                    if (namedType2.TypeArguments.Length > 0)
                    {
                        typeName += "<";
                        for (int i = 0; i < namedType2.TypeArguments.Length; i++)
                        {
                            if (i > 0)
                                typeName += ", ";
                            typeName += namedType2.TypeArguments[i].ToDisplayString();
                        }
                        typeName += ">";
                    }
                }
                
                data.Append(typeName);
            }
            
            string result = data.ToString();
            result = LanguageManager.NameFixup.GetSafeName(result);
            return (result);
        }

        private string GenerateStringType(ITypeSymbol type, ParsingInfo info, bool nestedGeneric)
        {
            if (type == null)
            {
                return ("[NULL]");
            }

            // Handle different type kinds
            if (type is INamedTypeSymbol namedType)
            {
                string typeName = namedType.Name;
                
                // Handle generic arguments
                if (namedType.TypeArguments.Length > 0)
                {
                    typeName += "<";
                    for (int i = 0; i < namedType.TypeArguments.Length; i++)
                    {
                        if (i > 0)
                            typeName += ", ";
                        typeName += GenerateStringType(namedType.TypeArguments[i], info, nestedGeneric);
                    }
                    typeName += ">";
                }
                
                // Handle nested types - include containing type(s) before the type name
                if (namedType.ContainingType != null)
                {
                    // This is a nested type - build the full path including containing types
                    List<string> typePath = new List<string>();
                    INamedTypeSymbol currentType = namedType;
                    
                    // Collect all containing types (from innermost to outermost)
                    while (currentType != null)
                    {
                        string currentTypeName = currentType.Name;
                        // Add generic arguments if any
                        if (currentType.TypeArguments.Length > 0)
                        {
                            currentTypeName += "<";
                            for (int i = 0; i < currentType.TypeArguments.Length; i++)
                            {
                                if (i > 0)
                                    currentTypeName += ", ";
                                currentTypeName += GenerateStringType(currentType.TypeArguments[i], info, nestedGeneric);
                            }
                            currentTypeName += ">";
                        }
                        typePath.Insert(0, currentTypeName);
                        currentType = currentType.ContainingType;
                    }
                    
                    // Build the type path: OuterType::InnerType::NestedType
                    typeName = string.Join("::", typePath);
                }
                
                // Handle namespace - ensure proper :: prefix
                if (namedType.ContainingNamespace != null && !namedType.ContainingNamespace.IsGlobalNamespace)
                {
                    string nameSpace = namedType.ContainingNamespace.ToDisplayString();
                    nameSpace = nameSpace.Replace(".", "::");
                    if (!nameSpace.StartsWith("<"))
                    {
                        // Ensure namespace starts with ::
                        if (!nameSpace.StartsWith("::"))
                        {
                            typeName = "::" + nameSpace + "::" + typeName;
                        }
                        else
                        {
                            typeName = nameSpace + "::" + typeName;
                        }
                    }
                }
                else
                {
                    // Global namespace, ensure type name starts with ::
                    if (!typeName.StartsWith("::"))
                    {
                        typeName = "::" + typeName;
                    }
                }
                
                return (typeName);
            }
            else if (type is IArrayTypeSymbol arrayType)
            {
                string elementTypeText = GenerateStringType(arrayType.ElementType, info, nestedGeneric);
                
                // For classes (reference types), arrays should store pointers
                // So Array__G<Sphere> should become Array__G<Sphere *>
                if (arrayType.ElementType != null && !arrayType.ElementType.IsValueType && arrayType.ElementType.SpecialType == SpecialType.None)
                {
                    // It's a class type - add * to make it a pointer in the array
                    if (!elementTypeText.EndsWith("*") && !elementTypeText.EndsWith(" *"))
                    {
                        elementTypeText = elementTypeText + " *";
                    }
                }
                
                return ("::System::Array__G< " + elementTypeText + " > *");
            }
            else if (type is IPointerTypeSymbol pointerType)
            {
                string elementTypeText = GenerateStringType(pointerType.PointedAtType, info, nestedGeneric);
                return (elementTypeText + " *");
            }
            else if (type is ITypeParameterSymbol typeParameter)
            {
                return (typeParameter.Name);
            }
            else
            {
                // For other types, return their display string
                return (type.ToDisplayString());
            }
        }

        public StringData GenerateCodeType(SyntaxNode type, ParsingInfo info)
        {
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(type).Type;
            }

            if (typeSymbol != null)
            {
                return GenerateCodeType(typeSymbol, info);
            }

            // Fallback - handle TypeDeclarationSyntax properly
            if (type is TypeDeclarationSyntax typeDecl)
            {
                // Extract just the identifier, not the full syntax
                string typeName = typeDecl.Identifier.ValueText;
                // Try to get namespace from parent
                string ns = "";
                var parent = typeDecl.Parent;
                while (parent != null)
                {
                    if (parent is NamespaceDeclarationSyntax nsDecl)
                    {
                        ns = nsDecl.Name.ToString().Replace(".", "::") + "::";
                        break;
                    }
                    parent = parent.Parent;
                }
                if (!string.IsNullOrEmpty(ns) && !ns.StartsWith("::"))
                {
                    ns = "::" + ns;
                }
                typeName = ns + typeName;
                StringData data = new StringData(typeName);
                return data;
            }

            // Other fallback
            string typeName2 = type.ToString();
            StringData data2 = new StringData(typeName2);
            return data2;
        }

        public string GenerateCodeTypeAsString(SyntaxNode type, ParsingInfo info)
        {
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(type).Type;
            }

            if (typeSymbol != null)
            {
                return GenerateCodeTypeAsString(typeSymbol, info);
            }

            // Fallback - handle TypeDeclarationSyntax properly
            if (type is TypeDeclarationSyntax typeDecl)
            {
                // Extract just the identifier, not the full syntax
                string typeName = typeDecl.Identifier.ValueText;
                // Try to get namespace from parent
                string ns = "";
                var parent = typeDecl.Parent;
                while (parent != null)
                {
                    if (parent is NamespaceDeclarationSyntax nsDecl)
                    {
                        ns = nsDecl.Name.ToString().Replace(".", "::") + "::";
                        break;
                    }
                    parent = parent.Parent;
                }
                if (!string.IsNullOrEmpty(ns) && !ns.StartsWith("::"))
                {
                    ns = "::" + ns;
                }
                return ns + typeName;
            }

            return type.ToString();
        }

        public StringData GenerateCodeTypeWithPostfix(SyntaxNode type, ParsingInfo info)
        {
            ITypeSymbol typeSymbol = null;
            if (info?.SemanticModel != null)
            {
                typeSymbol = info.SemanticModel.GetTypeInfo(type).Type;
            }

            if (typeSymbol != null)
            {
                return GenerateCodeTypeWithPostfix(typeSymbol, info);
            }

            StringData data = GenerateCodeType(type, info);
            return data;
        }

        // Internal helpers
        private StringData GenerateCodeType(ITypeSymbol type, ParsingInfo info)
        {
            string typeName = GenerateCodeTypeAsString(type, info);
            StringData data = new StringData(typeName);
            data.LocalType = LanguageManager.LocalTypeManager.GetLocalType(type, typeName);
            return (data);
        }

        // Internal helper
        private string GenerateCodeTypeAsString(ITypeSymbol type, ParsingInfo info)
        {
            return (GenerateCodeTypeAsString(type, info, false));
        }

        private string GenerateCodeTypeAsString(ITypeSymbol type, ParsingInfo info, bool nestedGeneric)
        {
            string typeName = GenerateStringType(type, info, nestedGeneric);
            return (typeName);
        }

        // Internal helper
        private StringData GenerateCodeTypeWithPostfix(ITypeSymbol type, ParsingInfo info)
        {
            StringData data = GenerateCodeType(type, info);
            
            // For reference types (classes) that aren't value types, they should typically be pointers
            // Check if this is a reference type that should be a pointer
            // Note: String is always a pointer in C++, and classes returned from methods should be pointers
            if (!type.IsValueType && type.SpecialType == SpecialType.None)
            {
                // It's a class (reference type) - in C++ these are pointers
                // Add * if not already present
                string typeStr = data.Text.Trim();
                if (!typeStr.EndsWith("*") && !typeStr.EndsWith(" *"))
                {
                    // For classes (reference types), always add * for pointers
                    // This applies to method return types, fields, variables, etc.
                    string fullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    if (fullName == "System.String" || fullName == "string")
                    {
                        data = new StringData(typeStr + " *");
                    }
                    else
                    {
                        // All other classes should be pointers in C++
                        data = new StringData(typeStr + " *");
                    }
                }
            }
            else if (type.SpecialType == SpecialType.System_String)
            {
                // String is always a pointer
                string typeStr = data.Text.Trim();
                if (!typeStr.EndsWith("*") && !typeStr.EndsWith(" *"))
                {
                    data = new StringData(typeStr + " *");
                }
            }
            
            return (data);
        }

        // Public helper for generating type declarations from symbols
        public StringData GenerateCodeTypeWithPostfixFromSymbol(ITypeSymbol type, ParsingInfo info)
        {
            return GenerateCodeTypeWithPostfix(type, info);
        }

        // Public method to generate type code from ITypeSymbol (without postfix)
        public StringData GenerateCodeTypeFromSymbol(ITypeSymbol type, ParsingInfo info)
        {
            return GenerateCodeType(type, info);
        }

        public StringData GenerateCodeVariableDeclaration(SyntaxNode variableDeclaration, ParsingInfo info)
        {
            ITypeSymbol variableType = null;
            string variableName = null;

            if (variableDeclaration is VariableDeclaratorSyntax declarator)
            {
                variableName = declarator.Identifier.Text;
                if (declarator.Parent is VariableDeclarationSyntax varDecl)
                {
                    if (info?.SemanticModel != null)
                    {
                        variableType = info.SemanticModel.GetTypeInfo(varDecl.Type).Type;
                    }
                }
            }
            else if (variableDeclaration is VariableDeclarationSyntax varDecl)
            {
                if (info?.SemanticModel != null)
                {
                    variableType = info.SemanticModel.GetTypeInfo(varDecl.Type).Type;
                }
                if (varDecl.Variables.Count > 0)
                {
                    variableName = varDecl.Variables[0].Identifier.Text;
                }
            }

            if (variableType != null && !string.IsNullOrEmpty(variableName))
            {
                StringData data = GenerateCodeTypeWithPostfix(variableType, info);
                data.AppendSameLine(" ");
                data.Append(LanguageManager.NameFixup.GetSafeName(variableName));
                return data;
            }

            // Fallback
            return new StringData(variableDeclaration.ToString());
        }

        public StringData GenerateCodeVariableReference(SyntaxNode variableReference)
        {
            string variableName = null;
            ITypeSymbol variableType = null;

            if (variableReference is IdentifierNameSyntax identifier)
            {
                variableName = identifier.Identifier.Text;
            }
            else if (variableReference is MemberAccessExpressionSyntax memberAccess)
            {
                variableName = memberAccess.Name?.ToString();
            }

            if (string.IsNullOrEmpty(variableName))
            {
                variableName = variableReference.ToString();
            }

            StringData data = new StringData(LanguageManager.NameFixup.GetSafeName(variableName));
            if (variableType != null)
            {
                data.EmbeddedType = variableType;
            }
            return data;
        }

        public StringData GenerateCodeFieldReference(SyntaxNode fieldReference, ParsingInfo info)
        {
            IFieldSymbol fieldSymbol = null;
            if (info?.SemanticModel != null)
            {
                fieldSymbol = info.SemanticModel.GetSymbolInfo(fieldReference).Symbol as IFieldSymbol;
            }

            if (fieldSymbol != null)
            {
                return GenerateCodeFieldReference(fieldSymbol, info);
            }

            // Fallback
            string fieldName = fieldReference.ToString();
            fieldName = LanguageManager.NameFixup.UnmangleName(fieldName);
            return new StringData(fieldName);
        }

        public StringData GenerateCodeFieldDeclaration(SyntaxNode fieldDeclaration, ParsingInfo info)
        {
            IFieldSymbol fieldSymbol = null;
            if (info?.SemanticModel != null && fieldDeclaration is FieldDeclarationSyntax fieldDecl)
            {
                if (fieldDecl.Declaration.Variables.Count > 0)
                {
                    var symbolInfo = info.SemanticModel.GetSymbolInfo(fieldDecl.Declaration.Variables[0]);
                    fieldSymbol = symbolInfo.Symbol as IFieldSymbol;
                }
            }

            if (fieldSymbol != null)
            {
                return GenerateCodeFieldDeclaration(fieldSymbol, info);
            }

            // Fallback
            return new StringData(fieldDeclaration.ToString());
        }

        public StringData GenerateCodeEnumDeclaration(SyntaxNode fieldDeclaration, ParsingInfo info)
        {
            IFieldSymbol fieldSymbol = null;
            if (info?.SemanticModel != null && fieldDeclaration is EnumMemberDeclarationSyntax enumMember)
            {
                var symbolInfo = info.SemanticModel.GetSymbolInfo(enumMember);
                fieldSymbol = symbolInfo.Symbol as IFieldSymbol;
            }

            if (fieldSymbol != null)
            {
                return GenerateCodeEnumDeclaration(fieldSymbol, info);
            }

            // Fallback
            string fieldName = fieldDeclaration.ToString();
            fieldName = LanguageManager.NameFixup.UnmangleName(fieldName);
            return new StringData(fieldName);
        }

        // Internal helpers
        private StringData GenerateCodeFieldReference(IFieldSymbol fieldSymbol, ParsingInfo info)
        {
            GenerateCodeType(fieldSymbol.Type, info);       // Don't use the resulting string, just used to update the info...

            string fieldName = fieldSymbol.Name;
            fieldName = LanguageManager.NameFixup.UnmangleName(fieldName);
            StringData data = new StringData(fieldName);
            data.EmbeddedType = fieldSymbol.Type;
            return (data);
        }

        // Internal helper
        private StringData GenerateCodeFieldDeclaration(IFieldSymbol fieldSymbol, ParsingInfo info)
        {
            StringData data = GenerateCodeTypeWithPostfix(fieldSymbol.Type, info);
            data.AppendSameLine(" ");
            string fieldName = LanguageManager.NameFixup.UnmangleName(fieldSymbol.Name);
            data.AppendSameLine(fieldName);
            return (data);
        }

        // Internal helper
        private StringData GenerateCodeEnumDeclaration(IFieldSymbol fieldSymbol, ParsingInfo info)
        {
            string fieldName = fieldSymbol.Name;
            fieldName = LanguageManager.NameFixup.UnmangleName(fieldName);

            if (info.BaseDeclaringType != null && fieldName == info.BaseDeclaringType.Identifier.ValueText)
            {
                // It happens that the name of the enum value is the same as the name of the enum type
                // This is not valid in C++, let's patch it
                fieldName = "__" + fieldName + "__";
            }

            StringData data = new StringData(fieldName);
            return (data);
        }

        public StringData GenerateCodePropertyDeclaration(SyntaxNode propertyDeclaration, ParsingInfo info, out string returnValue)
        {
            IPropertySymbol propertySymbol = null;
            if (info?.SemanticModel != null && propertyDeclaration is PropertyDeclarationSyntax propDecl)
            {
                propertySymbol = info.SemanticModel.GetDeclaredSymbol(propDecl);
            }

            if (propertySymbol != null)
            {
                return GenerateCodePropertyDeclaration(propertySymbol, info, out returnValue);
            }

            // Fallback
            returnValue = "";
            return new StringData(propertyDeclaration.ToString());
        }

        public StringData GenerateCodePropertyDeclarationName(SyntaxNode propertyDeclaration, ParsingInfo info)
        {
            if (propertyDeclaration is PropertyDeclarationSyntax propDecl)
            {
                return new StringData(propDecl.Identifier.Text);
            }

            // Fallback
            return new StringData(propertyDeclaration.ToString());
        }

        public StringData GenerateCodePropertyDeclarationParameters(SyntaxNode propertyDeclaration, ParsingInfo info)
        {
            IPropertySymbol propertySymbol = null;
            if (info?.SemanticModel != null && propertyDeclaration is PropertyDeclarationSyntax propDecl)
            {
                propertySymbol = info.SemanticModel.GetDeclaredSymbol(propDecl);
            }

            if (propertySymbol != null)
            {
                return GenerateCodePropertyDeclarationParameters(propertySymbol, info);
            }

            // Fallback
            info.Parameters = new Dictionary<string, VariableInfo>();
            return new StringData();
        }

        // Internal helpers
        private StringData GenerateCodePropertyDeclaration(IPropertySymbol propertySymbol, ParsingInfo info, out string returnValue)
        {
            StringData data = GenerateCodeTypeWithPostfix(propertySymbol.Type, info);
            returnValue = data.Text;
            data.AppendSameLine(" ");
            data.AppendSameLine(propertySymbol.Name);
            return (data);
        }

        // Internal helper
        private StringData GenerateCodePropertyDeclarationParameters(IPropertySymbol propertySymbol, ParsingInfo info)
        {
            // For properties with parameters (indexers), we need to handle them
            if (propertySymbol.Parameters.Length > 0)
            {
                StringData data = new StringData("[");
                for (int i = 0; i < propertySymbol.Parameters.Length; i++)
                {
                    if (i > 0)
                        data.AppendSameLine(", ");
                    data.AppendSameLine(GenerateCodeParameterDeclaration(propertySymbol.Parameters[i], info));
                }
                data.AppendSameLine("]");
                return (data);
            }
            else
            {
                // Not an indexer, there is no parameter...
                info.Parameters = new Dictionary<string, VariableInfo>();
                return (new StringData());
            }
        }

        public string GenerateCodeParameterDeclaration(SyntaxNode parameterDeclarations, ParsingInfo info)
        {
            IParameterSymbol parameterSymbol = null;
            if (info?.SemanticModel != null && parameterDeclarations is ParameterSyntax paramSyntax)
            {
                parameterSymbol = info.SemanticModel.GetDeclaredSymbol(paramSyntax);
            }

            if (parameterSymbol != null)
            {
                return GenerateCodeParameterDeclaration(parameterSymbol, info);
            }

            // Fallback
            return parameterDeclarations.ToString();
        }

        public StringData GenerateCodeParameterDeclarationCollection(SyntaxNode parameterDeclarations, ParsingInfo info)
        {
            if (parameterDeclarations is ParameterListSyntax paramList)
            {
                List<IParameterSymbol> parameters = new List<IParameterSymbol>();
                foreach (var param in paramList.Parameters)
                {
                    if (info?.SemanticModel != null)
                    {
                        var symbol = info.SemanticModel.GetDeclaredSymbol(param);
                        if (symbol != null)
                        {
                            parameters.Add(symbol);
                        }
                    }
                }

                if (parameters.Count > 0)
                {
                    return GenerateCodeParameterDeclarationCollection(parameters.ToArray(), info);
                }
            }

            // Fallback
            info.Parameters = new Dictionary<string, VariableInfo>();
            return new StringData(parameterDeclarations.ToString());
        }

        public StringData GenerateCodeParameterCollection(SyntaxNode parameterDeclarations, ParsingInfo info)
        {
            if (parameterDeclarations is ParameterListSyntax paramList)
            {
                List<IParameterSymbol> parameters = new List<IParameterSymbol>();
                foreach (var param in paramList.Parameters)
                {
                    if (info?.SemanticModel != null)
                    {
                        var symbol = info.SemanticModel.GetDeclaredSymbol(param);
                        if (symbol != null)
                        {
                            parameters.Add(symbol);
                        }
                    }
                }

                if (parameters.Count > 0)
                {
                    return GenerateCodeParameterCollection(parameters.ToArray(), info);
                }
            }

            // Fallback
            return new StringData(parameterDeclarations.ToString());
        }

        public StringData GenerateCodeParameterReference(SyntaxNode parameterReference)
        {
            IParameterSymbol parameterSymbol = null;
            if (parameterReference is IdentifierNameSyntax identifier)
            {
                // In practice, we'd need to look up the parameter from context
                string paramName = identifier.Identifier.Text;
                return new StringData(LanguageManager.NameFixup.UnmangleName(paramName));
            }

            // Fallback
            return new StringData(parameterReference.ToString());
        }

        public StringData GenerateCodePropertyReference(SyntaxNode propertyReference)
        {
            IPropertySymbol propertySymbol = null;
            if (propertyReference is IdentifierNameSyntax identifier)
            {
                return new StringData(identifier.Identifier.Text);
            }
            else if (propertyReference is MemberAccessExpressionSyntax memberAccess)
            {
                return new StringData(memberAccess.Name?.ToString() ?? propertyReference.ToString());
            }

            // Fallback
            return new StringData(propertyReference.ToString());
        }

        public StringData GenerateCodeEventReference(SyntaxNode eventReference)
        {
            IEventSymbol eventSymbol = null;
            if (eventReference is IdentifierNameSyntax identifier)
            {
                return new StringData(identifier.Identifier.Text);
            }
            else if (eventReference is MemberAccessExpressionSyntax memberAccess)
            {
                return new StringData(memberAccess.Name?.ToString() ?? eventReference.ToString());
            }

            // Fallback
            return new StringData(eventReference.ToString());
        }

        public StringData GenerateCodeEventDeclaration(SyntaxNode eventDeclaration, ParsingInfo info)
        {
            IEventSymbol eventSymbol = null;
            if (info?.SemanticModel != null && eventDeclaration is EventDeclarationSyntax eventDecl)
            {
                eventSymbol = info.SemanticModel.GetDeclaredSymbol(eventDecl);
            }

            if (eventSymbol != null)
            {
                return GenerateCodeEventDeclaration(eventSymbol, info);
            }

            // Fallback
            return new StringData(eventDeclaration.ToString());
        }

        public StringData GenerateCodeMemberReference(SyntaxNode memberReference, ParsingInfo info)
        {
            ISymbol memberSymbol = null;
            if (info?.SemanticModel != null)
            {
                memberSymbol = info.SemanticModel.GetSymbolInfo(memberReference).Symbol;
            }

            if (memberSymbol != null)
            {
                return new StringData(memberSymbol.Name);
            }

            // Fallback
            return new StringData(memberReference.ToString());
        }

        // Internal helpers
        private string GenerateCodeParameterDeclaration(IParameterSymbol parameterSymbol, ParsingInfo info)
        {
            string text = "";
            
            // Generate the type
            StringData originalTypeString = GenerateCodeTypeWithPostfix(parameterSymbol.Type, info);
            string typeString = originalTypeString.Text.TrimEnd('&');
            
            // Add the parameter name
            if (!string.IsNullOrEmpty(parameterSymbol.Name))
            {
                text += typeString + " " + LanguageManager.NameFixup.UnmangleName(parameterSymbol.Name);
            }
            else
            {
                text += typeString;
            }
            
            return (text);
        }

        // Internal helper
        private StringData GenerateCodeParameterDeclarationCollection(IParameterSymbol[] parameterSymbols, ParsingInfo info)
        {
            string text = "";

            info.Parameters = new Dictionary<string, VariableInfo>(parameterSymbols.Length);

            bool prev = false;
            foreach (IParameterSymbol parameter in parameterSymbols)
            {
                if (prev)
                {
                    text += ", ";
                }

                text += GenerateCodeParameterDeclaration(parameter, info);
                prev = true;
            }
            return (new StringData(text));
        }

        // Internal helper
        private StringData GenerateCodeParameterCollection(IParameterSymbol[] parameterSymbols, ParsingInfo info)
        {
            string text = "";

            bool prev = false;
            foreach (IParameterSymbol parameter in parameterSymbols)
            {
                if (prev)
                {
                    text += ", ";
                }

                if (!string.IsNullOrEmpty(parameter.Name))
                {
                    // Add the parameter name if we have one...
                    text += " ";
                    text += LanguageManager.NameFixup.UnmangleName(parameter.Name);
                }
                else
                {
                    Debug.Fail("With this function, we should not be here otherwise it is meaningless...");
                }
                prev = true;
            }
            return (new StringData(text));
        }

        // Internal helper
        private StringData GenerateCodeEventDeclaration(IEventSymbol eventSymbol, ParsingInfo info)
        {
            // Use the private overload that accepts ITypeSymbol directly
            StringData data = GenerateCodeTypeReferenceInternal(eventSymbol.Type, info);
            data.AppendSameLine(" ");
            data.AppendSameLine(LanguageManager.NameFixup.GetSafeName(eventSymbol.Name));
            return (data);
        }

        // Internal helper that explicitly takes ITypeSymbol (to avoid ambiguity with public SyntaxNode overload)
        private StringData GenerateCodeTypeReferenceInternal(ITypeSymbol typeSymbol, ParsingInfo info)
        {
            return GenerateCodeTypeReference(typeSymbol, info);
        }
    }
}