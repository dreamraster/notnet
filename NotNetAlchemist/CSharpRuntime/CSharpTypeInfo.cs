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
    public class CSharpTypeInfo : ITypeInfo
    {
        internal CSharpTypeInfo(SyntaxNode typeNode, string fullName)
        {
            mTypeNode = typeNode;
            mFullName = fullName;
            
            // Initialize based on the type node
            if (typeNode is ClassDeclarationSyntax classDecl)
            {
                mName = classDecl.Identifier.ToString();
                mType = ObjectType.CLASS;
            }
            else if (typeNode is StructDeclarationSyntax structDecl)
            {
                mName = structDecl.Identifier.ToString();
                mType = ObjectType.STRUCT;
            }
            else if (typeNode is InterfaceDeclarationSyntax interfaceDecl)
            {
                mName = interfaceDecl.Identifier.ToString();
                mType = ObjectType.INTERFACE;
            }
            else if (typeNode is EnumDeclarationSyntax enumDecl)
            {
                mName = enumDecl.Identifier.ToString();
                mType = ObjectType.ENUM;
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
                throw new NotImplementedException();
            }
        }
        
        public string DotNetFullName
        {
            get
            {
                return (mFullName);
            }
        }
        
        public string NonScopedFullName
        {
            get
            {
                return (mFullName);
            }
        }
        
        public string GetWrapperName(string declaringType)
        {
            return ("Wrapper__" + Name);
        }

        public string Namespace
        {
            get
            {
                throw new NotImplementedException();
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
        
        public SyntaxNode TypeNode
        {
            get
            {
                return (mTypeNode);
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
                return (".");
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
                // In Roslyn, we would get the local type from semantic analysis
                mLocalType = LanguageManager.LocalTypeManager.GetLocalType(TypeNode);
                return (mLocalType);
            }
        }

        public bool IsGeneric
        {
            get
            {
                if (mTypeNode is ClassDeclarationSyntax classDecl)
                    return classDecl.TypeParameterList != null;
                if (mTypeNode is StructDeclarationSyntax structDecl)
                    return structDecl.TypeParameterList != null;
                if (mTypeNode is InterfaceDeclarationSyntax interfaceDecl)
                    return interfaceDecl.TypeParameterList != null;
                return false;
            }
        }

        public int NumGenericArguments
        {
            get
            {
                if (mTypeNode is ClassDeclarationSyntax classDecl)
                    return classDecl.TypeParameterList?.Parameters.Count ?? 0;
                if (mTypeNode is StructDeclarationSyntax structDecl)
                    return structDecl.TypeParameterList?.Parameters.Count ?? 0;
                if (mTypeNode is InterfaceDeclarationSyntax interfaceDecl)
                    return interfaceDecl.TypeParameterList?.Parameters.Count ?? 0;
                return 0;
            }
        }

        public bool IsFirstLevelGeneric
        {
            get
            {
                // In Roslyn, we would determine this from the type hierarchy
                return IsGeneric;
            }
        }

        public int RemainingDependencies
        {
            get
            {
                // This is not needed for C#
                return (0);
            }
#if !STANDARD_DEP
            set
            {
                // Do nothing for C#
            }
#endif
        }

        public bool DependencyCleared
        {
            get
            {
                // Not needed for C#, dependencies are always cleared
                return (true);
            }
            set
            {
                // Not needed for C#
            }
        }

        public string GetFullName(ParsingInfo info)
        {
            return (mFullName);
        }

        public string GetInstanceText(ParsingInfo info)
        {
            return (mFullName);
        }

        public string GetInstancePostFix()
        {
            return ("");
        }

        public bool IsBaseType(ITypeInfo baseType)
        {
            // In Roslyn, we would use semantic model to check type relationships
            return false;
        }

        public void FillInfo(SyntaxNode typeNode)
        {
            if (mTypeNode != null)
            {
                return;
            }
            mTypeNode = typeNode;
            
            // Initialize based on the type node
            if (typeNode is ClassDeclarationSyntax classDecl)
            {
                mName = classDecl.Identifier.ToString();
                mType = ObjectType.CLASS;
                
                // Check base type
                if (classDecl.BaseList != null && classDecl.BaseList.Types.Count > 0)
                {
                    // Would resolve base type with semantic model
                }
            }
            else if (typeNode is StructDeclarationSyntax structDecl)
            {
                mName = structDecl.Identifier.ToString();
                mType = ObjectType.STRUCT;
            }
            else if (typeNode is InterfaceDeclarationSyntax interfaceDecl)
            {
                mName = interfaceDecl.Identifier.ToString();
                mType = ObjectType.INTERFACE;
            }
            else if (typeNode is EnumDeclarationSyntax enumDecl)
            {
                mName = enumDecl.Identifier.ToString();
                mType = ObjectType.ENUM;
            }
        }

        public string GetPrefixedFullName(string prefix)
        {
            return (FullName + "::" + prefix + Name);
        }

        public void DetectDependencies()
        {
            // Not needed for C#
        }

        public bool RemoveSolvedDependencies()
        {
            // Not needed for C#, consider that good things always happened
            return (true);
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

        private string mName;
        private string mFullName;
        private ObjectType mType;
        private ITypeInfo mBaseType;
        private IList<ITypeInfo> mUnionOfInterfaces;
        private IList<ITypeInfo> mExclusiveInterfaces;
        private SyntaxNode mTypeNode;
        private LocalType mLocalType = null;
    }
}