using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Threading;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;
using NotNet.Net;

namespace NotNet.Common
{
    class LocalTypeManager
    {
        public static LocalType GetLocalType(ITypeSymbol typeSymbol)
        {
            LocalType localType;
            bool found = mAllLocalTypes.TryGetValue(typeSymbol, out localType);
            if (found)
            {
                return (localType);
            }

            // Get type name from symbol - use ToDisplayString for proper formatting
            // Convert to C++ style namespace separators
            string typeName = typeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) ?? "Unknown";
            typeName = typeName.Replace(".", "::");
            // Remove global:: prefix if present
            if (typeName.StartsWith("global::"))
            {
                typeName = typeName.Substring(8);
            }

            foreach (LocalType onePredefinedType in PredefinedTypes)
            {
                if (onePredefinedType.ToString() == typeName)
                {
                    localType = onePredefinedType;
                    break;
                }
            }

            if (localType == null)
            {
                // Not predefined, create it...
                localType = new LocalType(typeName, typeSymbol);
            }
            else
            {
                // Set the type symbol on the pre-defined local type
                if (object.ReferenceEquals(typeSymbol, localType))
                {
                    // Should not be here, but it happens...
                    // TODO: Fix this...
                    return (localType);
                }
                if (localType.TypeSymbol == null)
                {
                    // Only if not set, otherwise we could point the localtype on itself in some cases...
                    localType.TypeSymbol = typeSymbol;
                }
            }
            mAllLocalTypes[typeSymbol] = localType;
            return (localType);
        }

        public static LocalType GetLocalType(ITypeSymbol typeSymbol, string typeName)
        {
            LocalType localType;
            bool found = mAllLocalTypes.TryGetValue(typeSymbol, out localType);
            if (found)
            {
                return (localType);
            }

            foreach (LocalType onePredefinedType in PredefinedTypes)
            {
                if (onePredefinedType.ToString() == typeName)
                {
                    localType = onePredefinedType;
                    break;
                }
            }

            if (localType == null)
            {
                // Not predefined, create it...
                localType = new LocalType(typeName, typeSymbol);
            }
            else
            {
                // Set the type symbol on the pre-defined local type
                if (object.ReferenceEquals(typeSymbol, localType))
                {
                    // Should not be here, but it happens...
                    // TODO: Fix this...
                    return (localType);
                }
                if (localType.TypeSymbol == null)
                {
                    // Only if not set, otherwise we could point the localtype on itself in some cases...
                    localType.TypeSymbol = typeSymbol;
                }
            }
            mAllLocalTypes[typeSymbol] = localType;
            return (localType);
        }

        public static string DoesNeedCast(LocalType destinationType, LocalType sourceType)
        {
            Debug.Assert(destinationType != null);
            Debug.Assert(sourceType != null);

            if (destinationType.Same(sourceType) == false)
            {
                // The types are not the same! Do we have to fix?

                if (LocalTypeManager.TypeChar.Same(destinationType)
                    && LocalTypeManager.TypeInt.Same(sourceType))
                {
                    // Force the cast from int to char
                    // TODO: The best would be to convert the value ;)
                    return ("(System::Char)");
                }
                else
                {
                    INamedTypeSymbol namedTypeSrc = sourceType.TypeSymbol as INamedTypeSymbol;
                    TypeInfo typeInfoSrc = null;
                    INamedTypeSymbol namedTypeDst = destinationType.TypeSymbol as INamedTypeSymbol;
                    TypeInfo typeInfoDst = null;
                    string typeToCast = destinationType.ToString();

                    if (namedTypeSrc != null)
                    {
                        typeInfoSrc = TypeInfoManager.GetTypeInfo(namedTypeSrc) as TypeInfo;
                    }
                    if (namedTypeDst != null)
                    {
                        typeInfoDst = TypeInfoManager.GetTypeInfo(namedTypeDst) as TypeInfo;
                    }

                    if ((typeInfoDst == null) || (typeInfoSrc == null))
                    {
                        /*
                                                            // One type is not a simple type, just do an unsafe cast for the moment...
                                                            data = new StringData("(NotNet_unsafecast<");
                                                            data.AppendSameLine(typeToCast);
                                                            data.AppendSameLine(">");
                                                            casted = true;
                         */
                    }
                    else
                    {
                        // We found both types directly
                        bool valueTypeSrc = typeInfoSrc.IsValueType;
                        bool valueTypeDst = typeInfoDst.IsValueType;

                        if (valueTypeSrc && valueTypeDst)
                        {
                            // struct to struct -> unsafe cast
                            return ("NotNet_unsafecast<" + typeToCast + ">");
                        }
                        else if ((valueTypeSrc | valueTypeDst) == false)
                        {
                            // object to object -> standard cast
                            // There is no need to cast if the destination type is base type for the source type
                            if (typeInfoSrc.IsBaseType(typeInfoDst) == false)
                            {
                                // Dst is not a base type, we have to cast...

                                return ("NotNet_cast<" + typeToCast + ">");
                            }
                        }
                        else if (valueTypeSrc && (valueTypeDst == false))
                        {
                            // struct to object -> Box
                            return ("NotNet_box<" + typeToCast + ">");
                        }
                        else
                        {
                            Debug.Assert(valueTypeDst);
                            Debug.Assert(valueTypeSrc == false);

                            // object to struct -> Unbox
                            return ("NotNet_unbox<" + typeToCast + ">");
                        }
                    }
                }
            }

            return ("");
        }

        private static ParsingInfo mUnusedParsingInfo;
        // Changed to use SymbolEqualityComparer for proper ITypeSymbol comparison in dictionary
        private static IDictionary<ITypeSymbol, LocalType> mAllLocalTypes;

        public static readonly LocalType TypeUInt;
        public static readonly LocalType TypeUInt16;
        public static readonly LocalType TypeInt16;
        public static readonly LocalType TypeInt64;
        public static readonly LocalType TypeUInt64;
        public static readonly LocalType TypeByte;
        public static readonly LocalType TypeSByte;
        public static readonly LocalType TypeBool;
        public static readonly LocalType TypeFloat;
        public static readonly LocalType TypeDouble;
        public static readonly LocalType TypeChar;
        public static readonly LocalType TypeInt;
        public static readonly LocalType TypeString;
        public static readonly LocalType TypeCharPointer;
        public static readonly LocalType TypeObject;

        // Fake type symbol implementation for special/error types
        // Note: Cannot implement ISymbol directly due to RS1009, so we only implement ITypeSymbol
#pragma warning disable RS1009 // Type cannot implement ISymbol publicly
        internal class TypeSymbolFake : ITypeSymbol
#pragma warning restore RS1009
        {
            private static int _nextId = 0;
            private readonly int _id;

            public TypeSymbolFake()
            {
                _id = _nextId++;
            }

            // Implement minimal ITypeSymbol interface
            public TypeKind TypeKind => TypeKind.Error;
            public string Name => $"FakeType{_id}";
            public string MetadataName => Name;
            public INamedTypeSymbol ContainingType => null;
            public INamespaceSymbol ContainingNamespace => null;
            public IAssemblySymbol ContainingAssembly => null;
            public IModuleSymbol ContainingModule => null;
            public ISymbol ContainingSymbol => null;
            public INamedTypeSymbol BaseType => null;
            public ImmutableArray<INamedTypeSymbol> Interfaces => ImmutableArray<INamedTypeSymbol>.Empty;
            public ImmutableArray<INamedTypeSymbol> AllInterfaces => ImmutableArray<INamedTypeSymbol>.Empty;
            public bool IsReferenceType => false;
            public bool IsValueType => false;
            public bool IsAnonymousType => false;
            public bool IsTupleType => false;
            public bool IsNativeIntegerType => false;
            public SpecialType SpecialType => SpecialType.None;
            public bool IsRefLikeType => false;
            public bool IsUnmanagedType => false;
            public bool IsReadOnly => false;
            public bool IsRecord => false;
            public NullableAnnotation NullableAnnotation => NullableAnnotation.None;

            // Minimal ISymbol implementation
            public SymbolKind Kind => SymbolKind.ErrorType;
            public string Language => LanguageNames.CSharp;
            public ImmutableArray<Location> Locations => ImmutableArray<Location>.Empty;
            public ImmutableArray<SyntaxReference> DeclaringSyntaxReferences => ImmutableArray<SyntaxReference>.Empty;
            public Accessibility DeclaredAccessibility => Accessibility.NotApplicable;
            public bool IsStatic => false;
            public bool IsVirtual => false;
            public bool IsOverride => false;
            public bool IsAbstract => false;
            public bool IsSealed => false;
            public bool IsDefinition => true;
            public bool IsExtern => false;
            public bool IsImplicitlyDeclared => false;
            public bool CanBeReferencedByName => false;
            // Note: OriginalDefinition is inherited from ITypeSymbol which inherits from ISymbol
            // Cannot explicitly implement ISymbol.OriginalDefinition due to RS1009, but must return ISymbol
            ISymbol ISymbol.OriginalDefinition => this;
            public ITypeSymbol OriginalDefinition => this;
            public bool HasUnsupportedMetadata => false;
            
            // INamespaceOrTypeSymbol members
            public bool IsNamespace => false;
            public bool IsType => true;

            // Other required methods
            public void Accept(SymbolVisitor visitor) { }
            public TResult Accept<TResult>(SymbolVisitor<TResult> visitor) => default(TResult);
            public TResult Accept<TArgument, TResult>(SymbolVisitor<TArgument, TResult> visitor, TArgument argument) => default(TResult);
            public string ToDisplayString(SymbolDisplayFormat? format = null) => Name;
            public string ToDisplayString(NullableFlowState nullableFlowState, SymbolDisplayFormat? format = null) => Name;
            public ImmutableArray<SymbolDisplayPart> ToDisplayParts(SymbolDisplayFormat? format = null)
                => ImmutableArray<SymbolDisplayPart>.Empty;
            public ImmutableArray<SymbolDisplayPart> ToDisplayParts(NullableFlowState nullableFlowState, SymbolDisplayFormat? format = null)
                => ImmutableArray<SymbolDisplayPart>.Empty;
            public string ToMinimalDisplayString(SemanticModel semanticModel, int position, SymbolDisplayFormat? format = null) => Name;
            public string ToMinimalDisplayString(SemanticModel semanticModel, NullableFlowState nullableFlowState, int position, SymbolDisplayFormat? format = null) => Name;
            public ImmutableArray<SymbolDisplayPart> ToMinimalDisplayParts(SemanticModel semanticModel, int position, SymbolDisplayFormat? format = null)
                => ImmutableArray<SymbolDisplayPart>.Empty;
            public ImmutableArray<SymbolDisplayPart> ToMinimalDisplayParts(SemanticModel semanticModel, NullableFlowState nullableFlowState, int position, SymbolDisplayFormat? format = null)
                => ImmutableArray<SymbolDisplayPart>.Empty;
            public string GetDocumentationCommentId() => null;
            public string GetDocumentationCommentXml(System.Globalization.CultureInfo? preferredCulture = null, bool expandIncludes = false, CancellationToken cancellationToken = default) => null;
            public ImmutableArray<AttributeData> GetAttributes() => ImmutableArray<AttributeData>.Empty;
            public ITypeSymbol WithNullableAnnotation(NullableAnnotation nullableAnnotation) => this;
            ImmutableArray<ISymbol> INamespaceOrTypeSymbol.GetMembers() => ImmutableArray<ISymbol>.Empty;
            ImmutableArray<ISymbol> INamespaceOrTypeSymbol.GetMembers(string name) => ImmutableArray<ISymbol>.Empty;
            ImmutableArray<INamedTypeSymbol> INamespaceOrTypeSymbol.GetTypeMembers() => ImmutableArray<INamedTypeSymbol>.Empty;
            ImmutableArray<INamedTypeSymbol> INamespaceOrTypeSymbol.GetTypeMembers(string name) => ImmutableArray<INamedTypeSymbol>.Empty;
            ImmutableArray<INamedTypeSymbol> INamespaceOrTypeSymbol.GetTypeMembers(string name, int arity) => ImmutableArray<INamedTypeSymbol>.Empty;
            
            // ISymbol.GetMembers implementations
            public ImmutableArray<ISymbol> GetMembers() => ImmutableArray<ISymbol>.Empty;
            public ImmutableArray<ISymbol> GetMembers(string name) => ImmutableArray<ISymbol>.Empty;
            public ImmutableArray<INamedTypeSymbol> GetTypeMembers() => ImmutableArray<INamedTypeSymbol>.Empty;
            public ImmutableArray<INamedTypeSymbol> GetTypeMembers(string name) => ImmutableArray<INamedTypeSymbol>.Empty;
            public ImmutableArray<INamedTypeSymbol> GetTypeMembers(string name, int arity) => ImmutableArray<INamedTypeSymbol>.Empty;
            public ISymbol FindImplementationForInterfaceMember(ISymbol interfaceMember) => null;
            public int MetadataToken => 0;

            public bool Equals(ISymbol? other, SymbolEqualityComparer equalityComparer)
            {
                return ReferenceEquals(this, other);
            }

            // Note: IEquatable<ISymbol?> is inherited from ITypeSymbol which inherits from ISymbol
            // Must implement IEquatable<ISymbol?> explicitly
            bool IEquatable<ISymbol?>.Equals(ISymbol? other)
            {
                return ReferenceEquals(this, other);
            }

            public override bool Equals(object? obj)
            {
                return ReferenceEquals(this, obj);
            }

            public override int GetHashCode()
            {
                return _id;
            }
        }

        static LocalTypeManager()
        {
            mUnusedParsingInfo = new ParsingInfo(null);
            // Use SymbolEqualityComparer for proper symbol comparison in dictionary
            mAllLocalTypes = new Dictionary<ITypeSymbol, LocalType>(SymbolEqualityComparer.Default);

            TypeUInt = new LocalType("System::UInt32");
            TypeUInt16 = new LocalType("System::UInt16");
            TypeInt16 = new LocalType("System::Int16");
            TypeInt64 = new LocalType("System::Int64");
            TypeUInt64 = new LocalType("System::UInt64");
            TypeByte = new LocalType("System::Byte");
            TypeSByte = new LocalType("System::SByte");
            TypeBool = new LocalType("System::Boolean");
            TypeFloat = new LocalType("System::Float");
            TypeDouble = new LocalType("System::Double");
            TypeChar = new LocalType("System::Char");
            TypeInt = new LocalType("System::Int32");
            TypeString = new LocalType("System::String");
            TypeCharPointer = new LocalType("System::Char *");
            TypeObject = new LocalType("System::Object");

            TypeSymbolFake typeFake1 = new TypeSymbolFake();
            TypeSymbolFake typeFake2 = new TypeSymbolFake();
            TypeSymbolFake typeFake3 = new TypeSymbolFake();
            TypeSymbolFake typeFake4 = new TypeSymbolFake();
            TypeSymbolFake typeFake5 = new TypeSymbolFake();
            TypeSymbolFake typeFake6 = new TypeSymbolFake();

            TypeNull = new LocalType("!ERROR-NULL!", typeFake1);
            TypeUnknown = new LocalType("!ERROR-UNKNOWN!", typeFake2);
            TypeArray = new LocalType("!ERROR-ARRAY!", typeFake3);
            TypePointer = new LocalType("!ERROR-POINTER!", typeFake4);
            TypeOfType = new LocalType("!ERROR-TYPE!", typeFake5);
            TypeDelegate = new LocalType("!ERROR-DELEGATE!", typeFake6);

            PredefinedTypes = new LocalType[]
            {
                TypeUInt,
                TypeUInt16,
                TypeInt16,
                TypeInt64,
                TypeUInt64,
                TypeByte,
                TypeSByte,
                TypeBool,
                TypeFloat,
                TypeDouble,
                TypeChar,
                TypeInt,
                TypeString,
                TypeCharPointer,
                TypeObject,

                TypeNull,
                TypeArray,
                TypeUnknown,
                TypePointer,
                TypeOfType,
                TypeDelegate,
            };
        }

        public static readonly LocalType TypeNull;
        public static readonly LocalType TypeUnknown;
        // TODO: Differentiate the different kind of arrays
        public static readonly LocalType TypeArray;
        // TODO: Differentiate the different kind of pointers
        public static readonly LocalType TypePointer;
        public static readonly LocalType TypeOfType;
        public static readonly LocalType TypeDelegate;

        public static readonly LocalType[] PredefinedTypes;
    }
}