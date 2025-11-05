using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.Common
{
    public class TypeInfo : ITypeInfo
    {
        internal TypeInfo(string name, string fullName)
        {
            Name = name;
            FullName = fullName;
        }

        public string Name { get; set; }
        public string FullName { get; set; }
        public string Namespace { get; set; }
        public ObjectType Type { get; set; }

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

        public TypeInfo BaseType;
        public IList<TypeInfo> UnionOfInterfaces;
        public IList<TypeInfo> ExclusiveInterfaces;
        
        // ITypeInfo interface properties
        ITypeInfo ITypeInfo.BaseType => BaseType;
        IList<ITypeInfo> ITypeInfo.UnionOfInterfaces
        {
            get
            {
                var result = new List<ITypeInfo>();
                if (UnionOfInterfaces != null)
                {
                    foreach (var item in UnionOfInterfaces)
                    {
                        result.Add(item);
                    }
                }
                return result;
            }
        }
        IList<ITypeInfo> ITypeInfo.ExclusiveInterfaces
        {
            get
            {
                var result = new List<ITypeInfo>();
                if (ExclusiveInterfaces != null)
                {
                    foreach (var item in ExclusiveInterfaces)
                    {
                        result.Add(item);
                    }
                }
                return result;
            }
        }
        SyntaxNode ITypeInfo.TypeNode => TypeDeclaration;
        public bool IsPrimitiveType => false;
        public string PointerToMember => "";
        public bool IsGeneric => TypeSymbol is INamedTypeSymbol named && named.IsGenericType;
        public int NumGenericArguments => TypeSymbol is INamedTypeSymbol named ? named.TypeArguments.Length : 0;
        public bool IsFirstLevelGeneric => IsGeneric;
        public int RemainingDependencies { get; set; }
        public bool DependencyCleared { get; set; }
        public string FullNameWithoutGeneric => FullName;
        public string DotNetFullName => TypeSymbol?.ToDisplayString() ?? FullName;
        public string NonScopedFullName => FullName;
        
        public string GetWrapperName(string declaringType) => "Wrapper__" + Name;
        public string GetFullName(ParsingInfo info) => FullName;
        public string GetInstanceText(ParsingInfo info) => Name;
        bool ITypeInfo.IsBaseType(ITypeInfo baseType) => baseType is TypeInfo ti && IsBaseType(ti);
        void ITypeInfo.FillInfo(SyntaxNode typeNode)
        {
            if (typeNode is TypeDeclarationSyntax tds)
            {
                TypeDeclaration = tds;
            }
        }
        public void DetectDependencies() { }
        public bool RemoveSolvedDependencies() => true;
        public ITypeSymbol TypeSymbol = null;
        public TypeDeclarationSyntax TypeDeclaration = null;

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

        public LocalType LocalType
        {
            get
            {
                if (mLocalType != null)
                {
                    return (mLocalType);
                }
                mLocalType = LocalTypeManager.GetLocalType(TypeSymbol);
                return (mLocalType);
            }
        }

        public bool CanImplicityCast(TypeInfo dstType)
        {
            if (IsBaseType(dstType))
            {
                return (true);
            }

            // Look for the interfaces...
            if (dstType.Type != ObjectType.INTERFACE)
            {
                // The destination is not an interface, no implicit cast possible
                return (false);
            }

            foreach (TypeInfo oneInterface in UnionOfInterfaces)
            {
                if (oneInterface == dstType)
                {
                    // The destination is one of the base interface
                    return (true);
                }
            }
            // Not one of the base interface...
            return (false);
        }

        public bool IsBaseType(TypeInfo baseType)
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

            TypeInfo current = this;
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

        internal void FillInfo(ITypeSymbol typeSymbol)
        {
            if (TypeDeclaration != null)
            {
                return;
            }
            TypeSymbol = typeSymbol;
            
            // Get the type declaration from the type symbol
            // In Roslyn, we need to resolve the syntax from the type symbol
            if (typeSymbol is INamedTypeSymbol namedTypeSymbol)
            {
                // We can access the syntax node through the type symbol
                // For now, we'll leave this as null and handle it properly elsewhere
                // This would typically be set when we parse the syntax tree
                TypeDeclaration = null;
                
                // Check TypeKind FIRST before checking base types
                // This is more reliable than inferring from base type
                switch (namedTypeSymbol.TypeKind)
                {
                    case TypeKind.Class:
                        Type = ObjectType.CLASS;
                        break;
                    case TypeKind.Struct:
                        Type = ObjectType.STRUCT;
                        break;
                    case TypeKind.Interface:
                        Type = ObjectType.INTERFACE;
                        break;
                    case TypeKind.Enum:
                        Type = ObjectType.ENUM;
                        break;
                    case TypeKind.Delegate:
                        Type = ObjectType.DELEGATE;
                        break;
                    default:
                        // Fallback to base type checking if TypeKind is unknown
                        break;
                }
            }
            
            // We have now to parse the various information

            // Type and baseType discovered
            string baseTypeFullName = "";
            BaseType = null;
            
            // Only use base type checking if Type wasn't already set by TypeKind
            if (Type == ObjectType.CLASS || Type == 0) // 0 means uninitialized
            {
                if (typeSymbol.BaseType != null)
                {
                    baseTypeFullName = typeSymbol.BaseType.ToString().Replace(".", "::");
                    if (baseTypeFullName == "System::MulticastDelegate")
                    {
                        Type = ObjectType.DELEGATE;
                    }
                    else if (baseTypeFullName == "System::ValueType")
                    {
                        Type = ObjectType.STRUCT;
                    }
                    else if (baseTypeFullName == "System::Enum")
                    {
                        Type = ObjectType.ENUM;
                    }
                    else if (baseTypeFullName == "System::Object")
                    {
                        Type = ObjectType.CLASS;
                    }
                    else
                    {
                        // Another class
                        Type = ObjectType.CLASS;

                        // In this case, we have to go resolve the parent type as well
                        BaseType = (TypeInfo)TypeInfoManager.GetTypeInfo(typeSymbol.BaseType);
                    }
                }
            }
            else
            {
                // No base type
                if (typeSymbol.TypeKind == TypeKind.Interface)
                {
                    Type = ObjectType.INTERFACE;
                }
                else
                {
                    Type = ObjectType.CLASS;
                }
            }

            // Now find all the interfaces
            IDictionary<TypeInfo, TypeInfo> interfacesAlreadyIncluded = new Dictionary<TypeInfo, TypeInfo>();

            // Add unique interfaces from the base type
            if (BaseType != null)
            {
                foreach (TypeInfo oneInterface in BaseType.UnionOfInterfaces)
                {
                    interfacesAlreadyIncluded[oneInterface] = oneInterface;
                }
            }

            // Add the interfaces from the passed interface as well
            IList<TypeInfo> baseInterfaces = new List<TypeInfo>();
            if (typeSymbol is INamedTypeSymbol namedType)
            {
                foreach (ITypeSymbol baseInterface in namedType.AllInterfaces)
                {
                    TypeInfo typeInfo = (TypeInfo)TypeInfoManager.GetTypeInfo(baseInterface);
                    baseInterfaces.Add(typeInfo);

                    // And all its parent interfaces...
                    foreach (TypeInfo subInterface in typeInfo.UnionOfInterfaces)
                    {
                        interfacesAlreadyIncluded[subInterface] = subInterface;
                    }
                }
            }

            // Now we can determine what interface is exclusive
            ExclusiveInterfaces = new List<TypeInfo>();
            foreach (TypeInfo baseInterface in baseInterfaces)
            {
                if (interfacesAlreadyIncluded.ContainsKey(baseInterface))
                {
                    // This interface is already part of the tree, skip it
                    continue;
                }
                ExclusiveInterfaces.Add(baseInterface);
            }

            // Now we do the union (that is with the baseInterfaces)
            UnionOfInterfaces = new List<TypeInfo>();
            foreach (TypeInfo baseInterface in baseInterfaces)
            {
                interfacesAlreadyIncluded[baseInterface] = baseInterface;
            }
            foreach (TypeInfo baseInterface in interfacesAlreadyIncluded.Keys)
            {
                UnionOfInterfaces.Add(baseInterface);
            }
        }

        public string GetPrefixedFullName(string prefix)
        {
            return (FullName + "::" + prefix + Name);
        }

        // Find the corresponding method...
        // For the moment, use the number of parameters as signature...
        public IMethodSymbol FindMethod(string name, int numParameters)
        {
            // In Roslyn, we would need to look through the type symbol's members
            if (TypeSymbol is INamedTypeSymbol namedTypeSymbol)
            {
                foreach (ISymbol member in namedTypeSymbol.GetMembers())
                {
                    if (member is IMethodSymbol method && method.Name == name && method.Parameters.Length == numParameters)
                    {
                        return method;
                    }
                }
            }

            // Didn't find it, try the base implementations
            if (BaseType != null)
            {
                IMethodSymbol baseMethod = BaseType.FindMethod(name, numParameters);
                if (baseMethod != null)
                {
                    return (baseMethod);
                }
            }

            // Still not, try now the interfaces
            foreach (TypeInfo oneInterface in UnionOfInterfaces)
            {
                // Potentially here we might parse several time the same interfaces
                // if interfaces are deriving from other interfaces
                IMethodSymbol baseMethod = oneInterface.FindMethod(name, numParameters);
                if (baseMethod != null)
                {
                    return (baseMethod);
                }
            }

            return (null);
        }

        public IPropertySymbol FindProperty(string name, int numParameters)
        {
            // In Roslyn, we would need to look through the type symbol's members
            if (TypeSymbol is INamedTypeSymbol namedTypeSymbol)
            {
                foreach (ISymbol member in namedTypeSymbol.GetMembers())
                {
                    if (member is IPropertySymbol property && property.Name == name && property.Parameters.Length == numParameters)
                    {
                        return property;
                    }
                }
            }

            // Didn't find it, try the base implementations
            if (BaseType != null)
            {
                IPropertySymbol baseProperty = BaseType.FindProperty(name, numParameters);
                if (baseProperty != null)
                {
                    return (baseProperty);
                }
            }

            // Still not, try now the interfaces
            foreach (TypeInfo oneInterface in UnionOfInterfaces)
            {
                // Potentially here we might parse several time the same interfaces
                // if interfaces are deriving from other interfaces
                IPropertySymbol baseProperty = oneInterface.FindProperty(name, numParameters);
                if (baseProperty != null)
                {
                    return (baseProperty);
                }
            }

            return (null);
        }

        public override int GetHashCode()
        {
            return (FullName.GetHashCode());
        }

        public override bool Equals(object obj)
        {
            TypeInfo other = obj as TypeInfo;
            if (other == null)
            {
                return (false);
            }
            return (FullName == other.FullName);
        }

        private LocalType mLocalType = null;
    }
}