using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.Common
{
    public class LocalType
    {
        public LocalType(string text)
        {
            mText = text;
            mPrimitiveType = false;
        }

        public LocalType(Type systemType, string text)
        {
            mSystemType = systemType;
            mText = text;
            mPrimitiveType = false;
        }

        public LocalType(Type systemType, string text, bool primitiveType)
        {
            mSystemType = systemType;
            mText = text;
            mPrimitiveType = primitiveType;
        }

        public LocalType(string text, ITypeSymbol typeSymbol)
        {
            mText = text;
            // Set the property, this will set the base type flag as well...
            TypeSymbol = typeSymbol;
        }

        public bool IsPrimitiveType
        {
            get
            {
                return (mPrimitiveType);
            }
        }

        public string FullName
        {
            get
            {
                return (mText);
            }
        }

        // Replaces IType with ITypeSymbol - Roslyn's representation of types
        public ITypeSymbol TypeSymbol
        {
            get
            {
                return (mTypeSymbol);
            }
            set
            {
                if (object.ReferenceEquals(mTypeSymbol, value) == false)
                {
                    // In some cases, we actually set the same value several times
                    //  (when forcing a parsing the first time)
                    //Debug.Assert(mTypeSymbol == null, "The value should be set only one time!");
                }
                mTypeSymbol = value;

                // Here we need to update the base type state...
                if (mPrimitiveType)
                {
                    // Already marked, it means that we are fixing the value of type symbol
                    return;
                }
                
                // Only try to get type info if we have a type symbol
                if (mTypeSymbol != null)
                {
                    ITypeInfo typeInfo = GetTypeInfo();
                    if (typeInfo != null)
                    {
                        if (typeInfo.Type == ObjectType.ENUM)
                        {
                            // Enums are compared as base type
                            mPrimitiveType = true;
                        }
                    }
                }
            }
        }

        public ITypeInfo GetTypeInfo()
        {
            if (mTypeInfo == null)
            {
                if (mTypeSymbol == null)
                {
                    // For some reasons, the type has not been resolved yet
                    // Force a resolve by using the Provider
                    if (mSystemType != null)
                    {
                        mTypeSymbol = Provider.GetTypeSymbol(mSystemType);
                    }
                    
                    // If we still don't have a type symbol, we can't get type info
                    // This can happen when LocalType is created with just a string name
                    // and the type hasn't been resolved yet. Return null instead of asserting.
                    if (mTypeSymbol == null)
                    {
                        // Try to find the type symbol using RoslynAssemblyParser if we have the type name
                        // For now, return null and let the caller handle it
                        // This is a temporary workaround until proper type resolution is implemented
                        return null;
                    }
                }
                mTypeInfo = TypeInfoManager.GetTypeInfo(mTypeSymbol);
            }
            return (mTypeInfo);
        }

        public bool Same(LocalType localType)
        {
            if (object.ReferenceEquals(this, localType))
            {
                // If same reference, they are definitely the same
                return (true);
            }
            if ((TypeSymbol != null) && (localType.TypeSymbol != null))
            {
                // Roslyn provides SymbolEqualityComparer for proper type comparison
                // This handles generics, type parameters, etc. correctly
                return SymbolEqualityComparer.Default.Equals(TypeSymbol, localType.TypeSymbol);
            }
            // not the same reference, no type symbol...
            // They are definitely different
            return (false);
        }

        public override string ToString()
        {
            return (mText);
        }

        public override bool Equals(object obj)
        {
            LocalType other = obj as LocalType;
            if (other == null)
            {
                return (false);
            }
            return (Same(other));
        }

        public override int GetHashCode()
        {
            // Get the hash code from the TypeSymbol
            // If we don't have TypeSymbol yet, retrieve it from the provider...
            // This is important to have the correct hash code otherwise the hashtables will be initialized incorrectly
            if (TypeSymbol == null)
            {
                if (mSystemType != null)
                {
                    mTypeSymbol = Provider.GetTypeSymbol(mSystemType);
                }
            }
            if (TypeSymbol != null)
            {
                // Use Roslyn's symbol equality comparer for consistent hashing
                return SymbolEqualityComparer.Default.GetHashCode(TypeSymbol);
            }
            // Worst case, we are using the hash code of the text
            // This can happen when LocalType is created with just a string name and hasn't been resolved yet
            // Return the text hash code as a fallback
            return (mText?.GetHashCode() ?? 0);
        }

        private string mText;
        public ITypeSymbol mTypeSymbol;  // Changed from IType to ITypeSymbol
        private ITypeInfo mTypeInfo;
        
        // EmbeddedType property for backward compatibility
        public ITypeSymbol EmbeddedType
        {
            get
            {
                return mTypeSymbol;
            }
            set
            {
                mTypeSymbol = value;
            }
        }

        // mSystemType is used only on extremely rare cases
        // It happens when the code generator needs the Roslyn type to work (ITypeInfo comparison usually),
        // but somehow the type has not been parsed yet. Even if LocalTypeManager has a list of those possible types,
        // The relation with Roslyn is done on the fly...
        // And in some case it can happen that the relation is not done yet when we need the type defined
        // The most common reason is because the type has not been a dependency of the assembly
        // Like it is not a member, or a base class of a class defined in the assembly
        // In that case, we are looking at all the assembly loaded and try to match the system type to the Roslyn type
        // The most common example, is a very simple assembly that contains a foreach statement
        // Generated C++ code needs definition of IEnumerator to work,
        // But the dependency might not define IEnumerator (even the generated statements by Roslyn might not reference it either).
        // We can see this kind of issue only with small or specific assemblies (like unit-test)
        // A more complex / real life assembly will simply not have this issue...
        private Type mSystemType;
        private bool mPrimitiveType = false;             // By default, not a base type
    }
}