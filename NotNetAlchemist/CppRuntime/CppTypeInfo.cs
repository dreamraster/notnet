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

namespace NotNet.CppRuntime
{
    public class CppTypeInfo : ITypeInfo
    {
        // NOTE: Commented out during Roslyn migration - ITypeReference doesn't exist in Roslyn
        /*
        internal CppTypeInfo(ITypeReference typeReference, string fullName)
        {
            string name = LanguageManager.NameFixup.GetSafeFullName(typeReference.Name);
            object owner = typeReference.Owner;
            while (owner is ITypeReference)
            {
                ITypeReference ownerType = (ITypeReference)owner;
                string ownerName = LanguageManager.NameFixup.GetSafeName(ownerType.Name);
                if (ownerType.GenericArguments.Count != 0)
                {
                    // That's a generic type, we add the generic postfix
                    ownerName += "__G" + ownerType.GenericArguments.Count.ToString();
                }

                name = ownerName + "__" + name;
                owner = ownerType.Owner;
            }

            // Why do we execute method name for the type name?
            // May the name of the method should not have method in it ;)
            // TODO: Change this
            mName = LanguageManager.NameFixup.UnmangleMethodName(name, true);
            if (typeReference.GenericArguments.Count != 0)
            {
                mName += "__G" + typeReference.GenericArguments.Count.ToString();
            }

            // Note: Deactivated for the moment as it seems it creates some issues with the generics...
            // fullName = LanguageManager.NameFixup.UnmangleMethodName(fullName, true);
            
            mFullName = LanguageManager.NameFixup.GetSafeFullName(fullName);
            mNamespace = "::" + LanguageManager.NameFixup.GetSafeFullName(typeReference.Namespace).Replace(".", "::");
        }
        */
        
        // New constructor that accepts SyntaxNode for Roslyn migration
        internal CppTypeInfo(SyntaxNode typeNode, string fullName)
        {
            mTypeNode = typeNode;
            mFullName = LanguageManager.NameFixup.GetSafeFullName(fullName);
            
            // Extract name from SyntaxNode
            if (typeNode is TypeDeclarationSyntax typeDecl)
            {
                mName = LanguageManager.NameFixup.GetSafeFullName(typeDecl.Identifier.ValueText);
                // Try to extract namespace from the type declaration
                if (typeDecl.Parent is NamespaceDeclarationSyntax namespaceDecl)
                {
                    mNamespace = "::" + LanguageManager.NameFixup.GetSafeFullName(namespaceDecl.Name.ToString()).Replace(".", "::");
                }
                else
                {
                    mNamespace = "";
                }
            }
            else
            {
                mName = fullName;
                mNamespace = "";
            }
        }

        // Constructor that works with ITypeSymbol directly (for compiled assemblies)
        internal CppTypeInfo(ITypeSymbol typeSymbol, string fullName)
        {
            mTypeSymbol = typeSymbol;
            mFullName = LanguageManager.NameFixup.GetSafeFullName(fullName);
            
            // Initialize collections
            mUnionOfInterfaces = new List<ITypeInfo>();
            mExclusiveInterfaces = new List<ITypeInfo>();
            RemainingDependencies = 0;
            mType = ObjectType.CLASS; // Default initialization
            
            // Extract name from ITypeSymbol
            if (typeSymbol is INamedTypeSymbol namedType)
            {
                mName = LanguageManager.NameFixup.GetSafeName(namedType.Name);
                // Extract namespace from the type symbol
                if (namedType.ContainingNamespace != null && !namedType.ContainingNamespace.IsGlobalNamespace)
                {
                    string nsName = namedType.ContainingNamespace.ToDisplayString();
                    mNamespace = "::" + LanguageManager.NameFixup.GetSafeFullName(nsName).Replace(".", "::");
                }
                else
                {
                    mNamespace = "";
                }
                
                // Determine type kind
                // First check TypeKind (most reliable)
                switch (namedType.TypeKind)
                {
                    case TypeKind.Class:
                        mType = ObjectType.CLASS;
                        break;
                    case TypeKind.Struct:
                        mType = ObjectType.STRUCT;
                        break;
                    case TypeKind.Interface:
                        mType = ObjectType.INTERFACE;
                        break;
                    case TypeKind.Enum:
                        mType = ObjectType.ENUM;
                        break;
                    case TypeKind.Delegate:
                        mType = ObjectType.DELEGATE;
                        break;
                    default:
                        mType = ObjectType.CLASS;
                        break;
                }
                
                // Also check if base type is ValueType or Enum as a fallback
                // (This handles cases where TypeKind might not be reliable in compiled assemblies)
                if (namedType.BaseType != null)
                {
                    var baseNamed = namedType.BaseType as INamedTypeSymbol;
                    if (baseNamed != null)
                    {
                        // Check both SpecialType and by name for reliability
                        string baseTypeName = baseNamed.ToDisplayString();
                        if (baseNamed.SpecialType == SpecialType.System_ValueType || 
                            baseTypeName == "System.ValueType")
                        {
                            mType = ObjectType.STRUCT;
                        }
                        else if (baseNamed.SpecialType == SpecialType.System_Enum ||
                                 baseTypeName == "System.Enum")
                        {
                            mType = ObjectType.ENUM;
                        }
                        else if (baseNamed.SpecialType == SpecialType.System_MulticastDelegate ||
                                 baseTypeName == "System.MulticastDelegate")
                        {
                            mType = ObjectType.DELEGATE;
                        }
                    }
                }
                
                // Set base type if available (and not System.Object)
                // For structs, we don't want to set BaseType even if it's ValueType
                if (mType != ObjectType.STRUCT && mType != ObjectType.ENUM && namedType.BaseType != null)
                {
                    var baseNamed = namedType.BaseType as INamedTypeSymbol;
                    if (baseNamed == null || baseNamed.SpecialType != SpecialType.System_Object)
                    {
                        try
                        {
                            ITypeInfo baseTypeInfo = TypeInfoManager.GetTypeInfo(namedType.BaseType);
                            if (baseTypeInfo is Common.TypeInfo commonTypeInfo)
                            {
                                mBaseType = commonTypeInfo;
                            }
                        }
                        catch
                        {
                            // If we can't get base type, continue without it
                        }
                    }
                }
                
                // Populate interfaces from AllInterfaces
                try
                {
                    foreach (var iface in namedType.AllInterfaces)
                    {
                        if (iface != null)
                        {
                            try
                            {
                                ITypeInfo ifaceTypeInfo = TypeInfoManager.GetTypeInfo(iface);
                                if (ifaceTypeInfo != null && !mUnionOfInterfaces.Contains(ifaceTypeInfo))
                                {
                                    mUnionOfInterfaces.Add(ifaceTypeInfo);
                                }
                            }
                            catch
                            {
                                // Skip interfaces we can't process
                            }
                        }
                    }
                }
                catch
                {
                    // If we can't get interfaces, continue without them
                }
            }
            else
            {
                mName = fullName;
                mNamespace = "";
                mType = ObjectType.CLASS;
            }
        }

        public string Name
        {
            get
            {
                return (mName);
            }
        }

        public string FullName
        {
            get
            {
                return (mFullName);
            }
        }

        public string FullNameWithoutGeneric
        {
            get
            {
                return (Namespace + "::" + Name);
            }
        }

        public string DotNetFullName
        {
            get
            {
                var typeDecl = TypeDeclaration;
                if (typeDecl != null)
                {
                    // Try to get namespace from syntax tree
                    var ns = GetNamespaceFromSyntax(typeDecl);
                    return (ns != "" ? ns + "." : "") + typeDecl.Identifier.ValueText;
                }
                return FullName;
            }
        }
        
        private string GetNamespaceFromSyntax(TypeDeclarationSyntax typeDecl)
        {
            var parent = typeDecl.Parent;
            while (parent != null)
            {
                if (parent is NamespaceDeclarationSyntax ns)
                {
                    return ns.Name.ToString();
                }
                if (parent is FileScopedNamespaceDeclarationSyntax fileNs)
                {
                    return fileNs.Name.ToString();
                }
                parent = parent.Parent;
            }
            return "";
        }

        public string NonScopedFullName
        {
            get
            {
                // Handle both "::" prefix (old format) and "global::" prefix (from SymbolDisplayFormat.FullyQualifiedFormat)
                if (mFullName.StartsWith("global::"))
                {
                    return mFullName.Substring(8); // Remove "global::"
                }
                else if (mFullName.StartsWith("::"))
                {
                    return mFullName.Substring(2); // Remove "::"
                }
                return mFullName;
            }
        }

        // This is unfrtunately more complicated than I would like
        // The goal is to create a wrapper name that is simple (like "Wrapper__" + interfaceName)
        // So it is easy to manipulate and debug.
        // But the issue happens when a wrapper can have the same meaning for two different interfaces
        // When it's on separate classes that's fine, but when it collides on the same class that generates some issues

        // The most common case is class implementing two time the same generic interface with different generic parameter
        // Although it could happen as well with two interfaces named the same but in two different namespaces
        // This code associates for a given interface (and it's generic parameter) a unique wrapper name.
        // The first given name is the simple one.
        // If another interface (same name or different generic parameter) is wrapped, it will have the name + "__" + count++
        // So each version will be unique from now on...

        // Note that it potentially still can create some issues (although I didn't find one yet)
        // If an implementation uses wrapper from a base class defined by another assembly (or written in C++),
        // The collision might not match and the numbers will probably not be the same...
        // If that happens, I'll have to name wrapper with the fully qualified type (and generic parameter)
        // This is going to be less handy and though... (lenghty names...)
        // Another solution would be to keep the short name and append the CRC of the full name
        // It would work but wrapper in C++ would be painful...
 
        // I guess we'll have to see how it goes...

        class Key
        {
            public Key(string name, string declaringType)
            {
                Name = name;
                DeclaringType = declaringType;
            }

            public override bool Equals(object obj)
            {
                Key k = obj as Key;
                if (k == null)
                {
                    return (false);
                }
                if (Name != k.Name)
                {
                    return (false);
                }
                return (DeclaringType == k.DeclaringType);
            }

            public override int GetHashCode()
            {
                return (Name.GetHashCode() ^ DeclaringType.GetHashCode());
            }

            public string Name;
            public string DeclaringType;
        }

        public string GetWrapperName(string declaringType)
        {
            if (mWrapperName == null)
            {
                // Don't use the generic parameters when looking for unique wrapper
                Key fullNameKey = new Key(FullName, declaringType);
                // First let's find if we have a wrapper with the same full name
                if (sWrapperNameFromFullName.TryGetValue(fullNameKey, out mWrapperName))
                {
                    // Already registered nothing else to do...
                    return (mWrapperName);
                }

                // Not yet registered, we have to register one
                // First let's look at possible collision
                mWrapperName = "Wrapper__" + Name;

                Key wrapperNameKey = new Key(mWrapperName, declaringType);

                int count;
                if (sWrapperCount.TryGetValue(wrapperNameKey, out count))
                {
                    // There is already a known collision, we have to use another count
                    string newWrapperName = mWrapperName + "__" + count++;
                    sWrapperNameFromFullName[fullNameKey] = newWrapperName;
                    sWrapperCount[wrapperNameKey] = count;
                    mWrapperName = newWrapperName;
                    return (newWrapperName);
                }

                // Register for next collision later
                sWrapperNameFromFullName[fullNameKey] = mWrapperName;
                sWrapperCount[wrapperNameKey] = 0;
            }
            return (mWrapperName);
        }

        public string Namespace
        {
            get
            {
                return (mNamespace);
            }
        }

        public ObjectType Type
        {
            get
            {
                return (mType);
            }
        }

        public ITypeInfo BaseType
        {
            get
            {
                return (mBaseType);
            }
        }

        public bool IsPrimitiveType
        {
            get
            {
                return (mLocalType.IsPrimitiveType);
            }
        }

        public IList<ITypeInfo> UnionOfInterfaces
        {
            get
            {
                if (mUnionOfInterfaces == null)
                {
                    mUnionOfInterfaces = new List<ITypeInfo>();
                }
                return (mUnionOfInterfaces);
            }
        }
        public IList<ITypeInfo> ExclusiveInterfaces
        {
            get
            {
                return (mExclusiveInterfaces);
            }
        }
        // NOTE: Commented out during Roslyn migration - ITypeReference doesn't exist in Roslyn
        /*
        public ITypeReference TypeReference
        {
            get
            {
                return (mTypeReference);
            }
        }
        */
        public object? TypeReference
        {
            get
            {
                return null; // ITypeReference doesn't exist in Roslyn
            }
        }
        
        // NOTE: Commented out during Roslyn migration - ITypeDeclaration doesn't exist in Roslyn
        /*
        public ITypeDeclaration TypeDeclaration
        {
            get
            {
                return (mTypeDeclaration);
            }
        }
        */
        public TypeDeclarationSyntax? TypeDeclaration
        {
            get
            {
                if (mTypeNode is TypeDeclarationSyntax tds)
                {
                    return tds;
                }
                
                // If we don't have a syntax node but have a type symbol, create a synthetic one
                if (mTypeSymbol != null && mTypeNode == null)
                {
                    mTypeNode = CreateSyntheticSyntaxNode(mTypeSymbol);
                    return mTypeNode as TypeDeclarationSyntax;
                }
                
                return null;
            }
        }
        
        private static SyntaxNode CreateSyntheticSyntaxNode(ITypeSymbol typeSymbol)
        {
            if (!(typeSymbol is INamedTypeSymbol namedType))
            {
                return null;
            }
            
            // Create a minimal syntax node from the type symbol using Roslyn's SyntaxFactory
            string name = namedType.Name;
            SyntaxNode typeDecl;
            
            switch (namedType.TypeKind)
            {
                case TypeKind.Class:
                    typeDecl = SyntaxFactory.ClassDeclaration(name)
                        .WithModifiers(SyntaxFactory.TokenList())
                        .WithMembers(SyntaxFactory.List<MemberDeclarationSyntax>())
                        .WithTypeParameterList(namedType.IsGenericType && namedType.TypeParameters.Length > 0
                            ? SyntaxFactory.TypeParameterList(SyntaxFactory.SeparatedList(
                                namedType.TypeParameters.Select(tp => SyntaxFactory.TypeParameter(tp.Name))))
                            : null);
                    break;
                    
                case TypeKind.Struct:
                    typeDecl = SyntaxFactory.StructDeclaration(name)
                        .WithModifiers(SyntaxFactory.TokenList())
                        .WithMembers(SyntaxFactory.List<MemberDeclarationSyntax>())
                        .WithTypeParameterList(namedType.IsGenericType && namedType.TypeParameters.Length > 0
                            ? SyntaxFactory.TypeParameterList(SyntaxFactory.SeparatedList(
                                namedType.TypeParameters.Select(tp => SyntaxFactory.TypeParameter(tp.Name))))
                            : null);
                    break;
                    
                case TypeKind.Interface:
                    typeDecl = SyntaxFactory.InterfaceDeclaration(name)
                        .WithModifiers(SyntaxFactory.TokenList())
                        .WithMembers(SyntaxFactory.List<MemberDeclarationSyntax>())
                        .WithTypeParameterList(namedType.IsGenericType && namedType.TypeParameters.Length > 0
                            ? SyntaxFactory.TypeParameterList(SyntaxFactory.SeparatedList(
                                namedType.TypeParameters.Select(tp => SyntaxFactory.TypeParameter(tp.Name))))
                            : null);
                    break;
                    
                case TypeKind.Enum:
                    // EnumDeclarationSyntax is not a TypeDeclarationSyntax, but we can cast it when needed
                    typeDecl = SyntaxFactory.EnumDeclaration(name)
                        .WithModifiers(SyntaxFactory.TokenList())
                        .WithMembers(SyntaxFactory.SeparatedList<EnumMemberDeclarationSyntax>());
                    break;
                    
                default:
                    typeDecl = SyntaxFactory.ClassDeclaration(name)
                        .WithModifiers(SyntaxFactory.TokenList())
                        .WithMembers(SyntaxFactory.List<MemberDeclarationSyntax>());
                    break;
            }
            
            return typeDecl;
        }
        
        // Expose TypeSymbol for use when TypeDeclaration is null
        public ITypeSymbol TypeSymbol => mTypeSymbol;

        // Interface property - required by ITypeInfo
        public SyntaxNode TypeNode
        {
            get
            {
                return mTypeNode;
            }
        }

        public bool IsValueType
        {
            get
            {
                switch (Type)
                {
                    case ObjectType.CLASS:
                    case ObjectType.INTERFACE:
                    case ObjectType.DELEGATE:
                        return (false);

                    default:
                    case ObjectType.STRUCT:
                    case ObjectType.ENUM:
                        return (true);
                }
            }
        }

        public string PointerToMember
        {
            get
            {
                if (IsValueType)
                {
                    return (".");
                }
                else
                {
                    return ("->");
                }
            }
        }

        public LocalType LocalType
        {
            get
            {
                return (mLocalType);
            }
        }

        public bool IsGeneric
        {
            get
            {
                var typeDecl = TypeDeclaration;
                if (typeDecl != null)
                {
                    return typeDecl.TypeParameterList != null && typeDecl.TypeParameterList.Parameters.Count > 0;
                }
                // Fallback: check if we have a TypeSymbol
                if (mLocalType?.TypeSymbol is INamedTypeSymbol named && named.IsGenericType)
                {
                    return true;
                }
                return false;
            }
        }

        public int NumGenericArguments
        {
            get
            {
                var typeDecl = TypeDeclaration;
                if (typeDecl != null && typeDecl.TypeParameterList != null)
                {
                    return typeDecl.TypeParameterList.Parameters.Count;
                }
                // Fallback: check if we have a TypeSymbol
                if (mLocalType?.TypeSymbol is INamedTypeSymbol named && named.IsGenericType)
                {
                    return named.TypeArguments.Length;
                }
                return 0;
            }
        }

        public bool IsFirstLevelGeneric
        {
            get
            {
                var typeDecl = TypeDeclaration;
                if (typeDecl == null || typeDecl.TypeParameterList == null || typeDecl.TypeParameterList.Parameters.Count == 0)
                {
                    // This level is not even a generic
                    return (false);
                }

                // Check if parent is a generic type
                var parent = typeDecl.Parent as TypeDeclarationSyntax;
                if (parent == null)
                {
                    // No parent type declaration, so this is indeed the first level
                    return (true);
                }
                // The owner must not be a generic either
                return parent.TypeParameterList == null || parent.TypeParameterList.Parameters.Count == 0;
            }
        }

        public int RemainingDependencies
        {
            get
            {
                if (mDependencies == null)
                {
                    return (0);
                }
                return (mDependencies.Count);
            }
#if !STANDARD_DEP
            set
            {
                mDependencies = null;
            }
#endif
        }

        public bool DependencyCleared
        {
            get
            {
                return (mDependencyCleared);
            }
            set
            {
                mDependencyCleared = value;
                if (value)
                {
                    // If the dependency have been cleared, clear mDependencies
                    // This ensures consistency when a type is marked as cleared
                    mDependencies = null;
                }
            }
        }

        public string GetFullName(ParsingInfo info)
        {
            var typeDecl = TypeDeclaration;
            if (typeDecl != null)
            {
                return (LanguageManager.ReferenceGenerator.GenerateCodeType(typeDecl, info).Text);
            }
            return FullName;
        }

        public string GetInstanceText(ParsingInfo info)
        {
            // Prefer using TypeSymbol if available - this avoids parsing TypeDeclarationSyntax
            // which can include keywords like "class" that we don't want in return types
            var typeSymbol = this.GetTypeSymbol();
            if (typeSymbol != null)
            {
                // Use the public method that accepts ITypeSymbol directly
                if (LanguageManager.ReferenceGenerator is CppReferenceGenerator cppRefGen)
                {
                    StringData data = cppRefGen.GenerateCodeTypeFromSymbol(typeSymbol, info);
                    data.AppendSameLine(GetInstancePostFix());
                    return (data.Text);
                }
            }
            
            // Fallback to TypeDeclaration if available
            var typeDecl = TypeDeclaration;
            if (typeDecl != null && info?.SemanticModel != null)
            {
                // Try to get TypeSymbol from SemanticModel
                var symbolFromDecl = info.SemanticModel.GetSymbolInfo(typeDecl).Symbol as ITypeSymbol;
                if (symbolFromDecl != null && LanguageManager.ReferenceGenerator is CppReferenceGenerator cppRefGen2)
                {
                    StringData data = cppRefGen2.GenerateCodeTypeFromSymbol(symbolFromDecl, info);
                    data.AppendSameLine(GetInstancePostFix());
                    return (data.Text);
                }
                // If we can't get TypeSymbol, don't parse TypeDeclarationSyntax directly
                // as it will include keywords like "class Benchmark{}" - use FullName instead
            }
            
            // Final fallback: use FullName which is the fully qualified type name
            return FullName + GetInstancePostFix();
        }

        public string GetInstancePostFix()
        {
            switch (Type)
            {
                case ObjectType.CLASS:
                case ObjectType.INTERFACE:
                case ObjectType.DELEGATE:
                    // For class, interface, delegate we are using pointer on the instance
                    return (" *");

                default:
                case ObjectType.STRUCT:
                case ObjectType.ENUM:
                    // For struct and enum, this is directly the value...
                    return ("");
            }
        }

        /// <summary>
        /// Tells if a type is a sub-type of a passed type as parameter.
        /// </summary>
        /// <param name="baseType">Base-type to compare to.</param>
        /// <returns>True if baseType is a base type of "this" type. False otherwise.</returns>
        public bool IsBaseType(ITypeInfo baseType)
        {
            // First we get rid of all the implicit types
            switch (Type)
            {
                case ObjectType.CLASS:
                case ObjectType.INTERFACE:
                    if (baseType.FullName == "System::Object")
                    {
                        return (true);
                    }
                    break;

                case ObjectType.DELEGATE:
                    if (baseType.FullName == "System::MulticastDelegate")
                    {
                        return (true);
                    }
                    if (baseType.FullName == "System::Object")
                    {
                        return (true);
                    }
                    break;

                case ObjectType.ENUM:
                    if (baseType.FullName == "System::Enum")
                    {
                        return (true);
                    }
                    break;

                case ObjectType.STRUCT:
                    if (baseType.FullName == "System::ValueType")
                    {
                        return (true);
                    }
                    break;
            }

            ITypeInfo current = this;
            while (current != null)
            {
                if (current.BaseType == baseType)
                {
                    return (true);
                }
                current = current.BaseType;
            }
            return (false);
        }

        // Interface method - required by ITypeInfo
        public void FillInfo(SyntaxNode typeNode)
        {
            mTypeNode = typeNode;
            if (typeNode is TypeDeclarationSyntax typeDecl)
            {
                // For now, we can't fully fill info from just SyntaxNode without ITypeDeclaration
                // This is a limitation during migration, but we at least store the SyntaxNode
                // Debug.Fail("FillInfo(SyntaxNode) cannot fully populate CppTypeInfo without ITypeDeclaration. Migration needed.");
            }
        }

        // Old method signature - kept for backward compatibility during migration
        // NOTE: Commented out during Roslyn migration - ITypeReference doesn't exist in Roslyn
        /*
        public void FillInfo(ITypeReference typeReference)
        {
            if (TypeDeclaration != null)
            {
                return;
            }
            mTypeReference = typeReference;
            ITypeDeclaration typeDeclaration = typeReference as ITypeDeclaration;
            if (typeDeclaration == null)
            {
                typeDeclaration = typeReference.Resolve();
            }
            FillInfo(typeDeclaration);
        }
        */

        // Old method signature - kept for backward compatibility during migration
        // NOTE: Commented out during Roslyn migration - ITypeDeclaration doesn't exist in Roslyn
        /*
        public void FillInfo(ITypeDeclaration typeDeclaration)
        {
            if (TypeDeclaration != null)
            {
                // Already filled...
                return;
            }
            mTypeDeclaration = typeDeclaration;
            mTypeReference = typeDeclaration;

            // We have now to parse the various information

            // Type and baseType discovered
            string baseTypeFullName = "";
            mBaseType = null;
            if (typeDeclaration.BaseType != null)
            {
                baseTypeFullName = typeDeclaration.BaseType.Namespace + "::" + typeDeclaration.BaseType.Name;
                if (baseTypeFullName == "System::MulticastDelegate")
                {
                    mType = ObjectType.DELEGATE;
                }
                else if (baseTypeFullName == "System::ValueType")
                {
                    mType = ObjectType.STRUCT;
                }
                else if (baseTypeFullName == "System::Enum")
                {
                    mType = ObjectType.ENUM;
                }
                else if (baseTypeFullName == "System::Object")
                {
                    mType = ObjectType.CLASS;
                }
                else
                {
                    // Another class
                    mType = ObjectType.CLASS;

                    // In this case, we have to go resolve the parent type as well
                    mBaseType = TypeInfoManager.GetTypeInfo(typeDeclaration.BaseType);
                }
            }
            else
            {
                // No base type
                if (typeDeclaration.Interface)
                {
                    mType = ObjectType.INTERFACE;
                }
                else
                {
                    mType = ObjectType.CLASS;
                }
            }

            // Now find all the interfaces
            IDictionary<ITypeInfo, ITypeInfo> interfacesAlreadyIncluded = new Dictionary<ITypeInfo, ITypeInfo>();
            IDictionary<ITypeInfo, ITypeInfo> exclusiveInterfacesAlreadyIncluded = new Dictionary<ITypeInfo, ITypeInfo>();
            // Note: Don't add the interface as itself...
            // if (Type == ObjectType.INTERFACE)
            // {
            //     // This is an interface, add itself
            //     interfacesAlreadyIncluded[this] = this;
            // }

            // Add unique interfaces from the base type
            if (BaseType != null)
            {
                foreach (ITypeInfo oneInterface in BaseType.UnionOfInterfaces)
                {
                    interfacesAlreadyIncluded[oneInterface] = oneInterface;
                }
            }

            // Add the interfaces from the passed interface as well
            IList<ITypeInfo> baseInterfaces = new List<ITypeInfo>(typeDeclaration.Interfaces.Count);
            mExclusiveInterfaces = new List<ITypeInfo>();
            foreach (ITypeReference baseInterface in typeDeclaration.Interfaces)
            {
                ITypeInfo typeInfo = TypeInfoManager.GetTypeInfo(baseInterface);
                // Don't add this interface, as that's the exclusive interfaces we want to detect
                // But add it to an associate list, so we don't have to search for them again
                baseInterfaces.Add(typeInfo);

                exclusiveInterfacesAlreadyIncluded[typeInfo] = typeInfo;

                // And all its parent interfaces...
                // It is expected that there is a lot of overlap as typeDeclaration.interfaces contain all the interfaces
                foreach (ITypeInfo subInterface in typeInfo.UnionOfInterfaces)
                {
                    interfacesAlreadyIncluded[subInterface] = subInterface;
                    exclusiveInterfacesAlreadyIncluded[subInterface] = subInterface;
                }
            }

            // Now we can determine which interface is exclusive
            // Note: Original code was:
            // foreach (ITypeInfo baseInterface in baseInterfaces)
            // {
            //     if (interfacesAlreadyIncluded.ContainsKey(baseInterface))
            //     {
            //         // This interface is already part of the tree, skip it
            //         continue;
            //     }
            //     ExclusiveInterfaces.Add(baseInterface);
            // }
            mExclusiveInterfaces = new List<ITypeInfo>();
            foreach (ITypeInfo eachExclusiveInterface in exclusiveInterfacesAlreadyIncluded.Keys)
            {
                mExclusiveInterfaces.Add(eachExclusiveInterface);
            }

            // Now we do the union (that is with the baseInterfaces)
            mUnionOfInterfaces = new List<ITypeInfo>();
            foreach (ITypeInfo baseInterface in baseInterfaces)
            {
                interfacesAlreadyIncluded[baseInterface] = baseInterface;
            }
            foreach (ITypeInfo baseInterface in interfacesAlreadyIncluded.Keys)
            {
                UnionOfInterfaces.Add(baseInterface);
            }

            // Note: Now look for the operators...
            // foreach (IMethodDeclaration methodDeclaration in typeDeclaration.Methods)
            // {
            //     MethodType methodType;
            //     LanguageManager.NameFixup.ConvertMethodName(methodDeclaration.Name, out methodType);
            //     if (methodType == MethodType.OPERATOR)
            //     {
            //         mOperators.Add(methodDeclaration);
            //     }
            //     else if (methodType == MethodType.NORMAL)
            //     {
            //         mOperators.Add(methodDeclaration);
            //     }
            //     else
            //     {
            //         // For the moment don't add any of the other method types...
            //     }
            // }

            // Before we leave the function, initialize mLocalType
            // This will create the cached version (or initlaize the base type if needed)
            mLocalType = LanguageManager.LocalTypeManager.GetLocalType(TypeDeclaration);
        }
        */

        public string GetPrefixedFullName(string prefix)
        {
            return (FullName + "::" + prefix);
        }

        public void DetectDependencies()
        {
            try
            {
                DetectDependencies(this, this);
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"    Warning: DetectDependencies failed for {FullName}: {ex.Message}");
                // Don't rethrow - allow code generation to continue
            }
        }

        private static void DetectDependencies(CppTypeInfo topOwner, ITypeInfo typeInfo)
        {
            if (topOwner == null || typeInfo == null)
            {
                return;
            }

            // We have to detect if a class must be defined before

            // A class must be defined before, if it is not a top class.
            //  Structures must be defined before.
            //  Enums must be defined before.
            //  Nested classes must be defined before.

            // This rule needs to be applied on all derived class, interfaces
            // All method parameters and return values
            // All inner classes, all properties, all members...

            // Finally all the dependencies of the nested classes must be sent to the owner

            try
            {
                // First look for base type... This is a dependency regardless of the type
                if (typeInfo.BaseType != null && topOwner != null)
                {
                    try
                    {
                        topOwner.AddDependency(typeInfo.BaseType, true);
                    }
                    catch (Exception baseEx)
                    {
                        System.Console.WriteLine($"    Warning: Could not add base type dependency for {typeInfo.FullName}: {baseEx.Message}");
                    }
                }

                // Then all the interfaces... This is a dependency regardless of the type
                IList<ITypeInfo> unionOfInterfaces = null;
                try
                {
                    unionOfInterfaces = typeInfo.UnionOfInterfaces;
                }
                catch (Exception uoiEx)
                {
                    System.Console.WriteLine($"    Warning: Could not access UnionOfInterfaces for {typeInfo.FullName}: {uoiEx.Message}");
                    unionOfInterfaces = null; // Ensure it's null on error
                }
                
                if (unionOfInterfaces != null && topOwner != null)
                {
                    try
                    {
                        // Create a copy of the list to iterate safely
                        var interfacesList = new List<ITypeInfo>(unionOfInterfaces);
                        foreach (ITypeInfo oneInterface in interfacesList)
                        {
                            if (oneInterface != null && topOwner != null)
                            {
                                try
                                {
                                    topOwner.AddDependency(oneInterface, true);
                                }
                                catch (Exception ifaceEx)
                                {
                                    System.Console.WriteLine($"    Warning: Could not add interface dependency {oneInterface?.FullName ?? "null"}: {ifaceEx.Message}");
                                    // Continue processing other interfaces
                                }
                            }
                        }
                    }
                    catch (Exception foreachEx)
                    {
                        System.Console.WriteLine($"    Warning: Error iterating UnionOfInterfaces: {foreachEx.Message}");
                    }
                }
            }
            catch (Exception outerEx)
            {
                System.Console.WriteLine($"ERROR in DetectDependencies outer catch: {outerEx.GetType().Name} - topOwner={topOwner != null}, typeInfo={typeInfo != null}");
                System.Console.WriteLine($"  Message: {outerEx.Message}");
                System.Console.WriteLine($"  topOwner.FullName: {(topOwner?.FullName ?? "null")}");
                System.Console.WriteLine($"  typeInfo.FullName: {(typeInfo?.FullName ?? "null")}");
                // Don't rethrow - log and continue
                // throw;
            }

            // Add the fields - access through TypeSymbol in Roslyn
            var typeSymbol = typeInfo.GetTypeSymbol();
            if (typeSymbol != null && typeSymbol is INamedTypeSymbol namedType)
            {
                // Add field dependencies
                try
                {
                    foreach (IFieldSymbol field in namedType.GetMembers().OfType<IFieldSymbol>())
                    {
                        if (field != null && field.Type != null)
                        {
                            try
                            {
                                ITypeInfo fieldTypeInfo = TypeInfoManager.GetTypeInfo(field.Type);
                                if (fieldTypeInfo != null && topOwner != null)
                                {
                                    topOwner.AddDependency(fieldTypeInfo, false);
                                }
                            }
                            catch (Exception fieldEx)
                            {
                                System.Console.WriteLine($"      Warning: Could not add field dependency: {fieldEx.Message}");
                            }
                        }
                    }
                }
                catch (Exception fieldsEx)
                {
                    System.Console.WriteLine($"    Warning: Could not process fields: {fieldsEx.Message}");
                }

                // Look at the methods... By the same occasion, this should look at the properties as well
#if !STANDARD_DEP
                // It seems that if we don't implement the method, we just need to forward declare the type
                // There is no need to actually have the type defined...
                // At least that's the case on VC++8.0, it might be different with other compilers :(

                // Except that for delegates, it's a bit different
                // later we will differentiate between declaration and implementation
                // But for the moment, do the dependency tracking just for delegate methods...

                if (typeInfo.Type == ObjectType.DELEGATE)
#endif
                {
                    try
                    {
                        foreach (IMethodSymbol method in namedType.GetMembers().OfType<IMethodSymbol>())
                        {
                            if (method == null)
                                continue;
                                
                            try
                            {
                                if (method.ReturnType != null)
                                {
                                    ITypeInfo returnTypeInfo = TypeInfoManager.GetTypeInfo(method.ReturnType);
                                    if (returnTypeInfo != null && topOwner != null)
                                    {
                                        topOwner.AddDependency(returnTypeInfo, false);
                                    }
                                }

                                if (method.Parameters != null)
                                {
                                    foreach (IParameterSymbol parameter in method.Parameters)
                                    {
                                        if (parameter != null && parameter.Type != null && topOwner != null)
                                        {
                                            ITypeInfo parameterTypeInfo = TypeInfoManager.GetTypeInfo(parameter.Type);
                                            if (parameterTypeInfo != null)
                                            {
                                                topOwner.AddDependency(parameterTypeInfo, false);
                                            }
                                        }
                                    }
                                }
                            }
                            catch (Exception methodEx)
                            {
                                System.Console.WriteLine($"      Warning: Could not process method {method.Name ?? "unknown"}: {methodEx.Message}");
                            }
                        }
                    }
                    catch (Exception methodsEx)
                    {
                        System.Console.WriteLine($"    Warning: Could not process methods: {methodsEx.Message}");
                    }
                }
            }

            // Finally parse the nested classes
#if false   // Deactivated with the un-nesting - now sub-types are ordered on their own...
            ITypeDeclarationCollection nestedTypes;
            try
            {
                // In some cases, like generic interface in mscorlib, this is going to throw an exception
                // So handle gracefully the exception
                nestedTypes = typeDeclaration.NestedTypes;
            }
            catch
            {
                nestedTypes = null;
            }
            if (nestedTypes != null)
            {
                foreach (ITypeDeclaration nestedClass in nestedTypes)
                {
                    ITypeInfo nestedTypeInfo = TypeInfoManager.GetTypeInfo(nestedClass);
                    DetectDependencies(topOwner, nestedTypeInfo);
                }
            }
#endif
        }

        private void AddDependency(ITypeInfo typeInfoToAdd, bool forced)
        {
            if (typeInfoToAdd == null)
            {
                // No type provided, nothing to add
                return;
            }

            if (mDependencies == null)
            {
                mDependencies = new Dictionary<ITypeInfo, object>();
            }
            
            if (mDependencies.ContainsKey(typeInfoToAdd))
            {
                // If it has been already added, don't add it again...
                // This is the most efficient with standard value types (void, int, float, etc...),
                // so 90% of the time we are not doing the full lookup...

                // We maybe could improve a bit more by passing the values that we skipped as well?
                return;
            }

            bool isValue = false;
            try
            {
                isValue = typeInfoToAdd.IsValueType;
            }
            catch
            {
                // If IsValueType throws, assume false
                isValue = false;
            }

            // Handle the generic parameters (recursively)
            var typeSymbol = typeInfoToAdd.GetTypeSymbol();
            if (typeSymbol != null && typeSymbol is INamedTypeSymbol namedType && namedType.IsGenericType)
            {
                foreach (ITypeSymbol genericArg in namedType.TypeArguments)
                {
                    if (genericArg != null)
                    {
                        ITypeInfo typeInfo = TypeInfoManager.GetTypeInfo(genericArg);
                        if (typeInfo != null)
                        {
                            try
                            {
                                AddDependency(typeInfo, forced);
                            }
                            catch (Exception genEx)
                            {
                                System.Console.WriteLine($"      Warning: Could not add generic parameter dependency: {genEx.Message}");
                            }
                        }
                    }
                }
                
                // Then the corresponding generic type definition
                if (namedType.OriginalDefinition != null)
                {
                    try
                    {
                        ITypeInfo originalTypeInfo = TypeInfoManager.GetTypeInfo(namedType.OriginalDefinition);
                        if (originalTypeInfo != null)
                        {
                            typeInfoToAdd = originalTypeInfo;
                        }
                    }
                    catch (Exception origEx)
                    {
                        System.Console.WriteLine($"      Warning: Could not get original definition: {origEx.Message}");
                    }
                }
            }

#if false   // Disabled with un-nesting... We don't need the top owner anymore...
            // Get the top owner
            // Use the generic type to make sure it points to the exact same instance...
            ITypeReference owner = typeInfoToAdd.TypeReference.GenericType;
            if (owner == null)
            {
                // If it doesn't exist (i.e. it's not a generic), use the standard type reference
                owner = typeInfoToAdd.TypeReference;
            }
            bool wasTopOwner = true;
            for ( ; ; )
            {
                ITypeReference tempOwner = owner.Owner as ITypeReference;
                if (tempOwner == null)
                {
                    break;
                }
                owner = tempOwner;
                wasTopOwner = false;
            }

            if (object.ReferenceEquals(this.TypeReference, owner))
            {
                // Pointing to the same top owner, we don't want to add it... Even if it is forced...
                // Note: there might be some cases, where this code won't actually work...
                // We could have classes within the same owner, with one depending of the other
                // In that case, we would need to have a proper ordering...
                // See how we can improve this for later...
                return;
            }

            if (forced == false)
            {
                if (wasTopOwner && (isValue == false))
                {
                    // If it was a class, and is a top owner, it means that we were able to forward declare it...
                    // So no dependencies here...
                    return;
                }
            }

            // We actually add the owner and not the sub-class...
            typeInfoToAdd = TypeInfoManager.GetTypeInfo(owner);
            if (object.ReferenceEquals(this, typeInfoToAdd))
            {
                // We do the check another time, as we could have the same value here as well
                // It did happen, it could be related to generic like code...
                // TODO: Investigate...
                return;
            }
#else
            if ((forced == false) && (isValue == false))
            {
                // It's a not by value and not forced we were able to use the forward declaration
                return;
            }
            if (object.ReferenceEquals(this, typeInfoToAdd))
            {
                // Trying to add the same type
                return;
            }
#endif

            if (mDependencies == null)
            {
                mDependencies = new Dictionary<ITypeInfo, object>();
            }
            if (mDependencies.ContainsKey(typeInfoToAdd) == false)
            {
                // We change the dictionary (and thus create a new key value pair) only if necessary...
                mDependencies[typeInfoToAdd] = null;
            }
        }

        public bool RemoveSolvedDependencies()
        {
            if (mDependencies == null)
            {
                return (false);
            }
            Stack<ITypeInfo> toRemove = null;
            foreach (ITypeInfo dependency in mDependencies.Keys)
            {
                if (dependency.DependencyCleared)
                {
                    // Dependency cleared, so we can remove it...
                    if (toRemove == null)
                    {
                        toRemove = new Stack<ITypeInfo>();
                    }
                    toRemove.Push(dependency);
                }
            }

            if (toRemove != null)
            {
                while (toRemove.Count != 0)
                {
                    ITypeInfo keyToremove = toRemove.Pop();
                    mDependencies.Remove(keyToremove);
                }

                if (mDependencies.Count == 0)
                {
                    // Everything has been removed, set the member to null to free up some memory
                    // We use it as check as well to make sure we progressively remove types...
                    mDependencies = null;
                }

                // Retunr true as the internal state changed
                return (true);
            }

            // Nothing changed for this type
            return (false);
        }

        public override int GetHashCode()
        {
            return (FullName.GetHashCode());
        }

        public override bool Equals(object obj)
        {
            ITypeInfo other = obj as ITypeInfo;
            if (other == null)
            {
                return (false);
            }
            return (FullName == other.FullName);
        }

        public override string ToString()
        {
            return (mFullName);
        }

        private string mName;
        private string mFullName;
        private string mNamespace;
        private ObjectType mType;
        private ITypeInfo mBaseType;
        private IList<ITypeInfo> mUnionOfInterfaces;
        private IList<ITypeInfo> mExclusiveInterfaces;
/*
        private IList<IMethodDeclaration> mOperators = new List<IMethodDeclaration>();
        private IList<IMethodDeclaration> mMethods = new List<IMethodDeclaration>();
 */
        // NOTE: Commented out during Roslyn migration - ITypeReference and ITypeDeclaration don't exist in Roslyn
        /*
        private ITypeReference mTypeReference;
        private ITypeDeclaration mTypeDeclaration;
        */
        private SyntaxNode mTypeNode = null;
        private ITypeSymbol mTypeSymbol = null;
        private LocalType mLocalType = null;
        private IDictionary<ITypeInfo, object> mDependencies = null;
        private bool mDependencyCleared = true;

        private string mWrapperName = null;

        private static Dictionary<Key, string> sWrapperNameFromFullName = new Dictionary<Key, string>();
        private static Dictionary<Key, int> sWrapperCount = new Dictionary<Key, int>();
    }
}