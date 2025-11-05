using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NotNet.Interfaces;

namespace NotNet.Common
{
    public enum MethodType
    {
        NORMAL,
        OPERATOR,
        OPERATOR_TRUE,
        OPERATOR_FALSE,
        OPERATOR_IMPLICIT,
        OPERATOR_EXPLICIT,
    }

    public enum PropertyType
    {
        NONE,
        ENABLE_GET,
        ENABLE_SET,
        SET_USED,
    };

    public enum VariableMode
    {
        NORMAL,
        REF,
        OUT,
        // Don't do the PARAMS yet...
    }

    public class VariableInfo
    {
        public VariableInfo(string type, string name, VariableMode mode)
        {
            Type = type;
            Name = name;
            Mode = mode;
        }

        public string Type;
        public string Name;
        public VariableMode Mode;
    }

    public class ParsingInfo
    {
        public bool UnsafeMethod = false;
        // Changed from IType to ITypeSymbol
        public Stack<ITypeSymbol> CurrentCast = null;
        public bool InStackAlloc = false;
        public bool ParsingField = false;
        // Changed from IType to ITypeSymbol
        public Stack<ITypeSymbol> CurrentGenericArgument = null;
        public MethodType MethodType;
        public string MethodName;
        // Changed from IType to ITypeSymbol
        public ITypeSymbol DeclaringType;
        // Changed from ITypeDeclaration to TypeDeclarationSyntax (Roslyn syntax node)
        public TypeDeclarationSyntax BaseDeclaringType;
        // Changed from IMethodReference to IMethodSymbol
        public IMethodSymbol MethodReference;
        public bool InExtern = false;
        public bool InRefOrOut = false;
        public LocalType ReturnedType;
        public Stack<LocalType> CurrentSwitch = null;
        public Stack<PropertyType> CurrentPropertyType = null;
        public IDictionary<string, VariableInfo> Parameters = null;
        public int ArrayInitializerLevel = 0;
        public StringData FieldInitialization = null;
        public StringData StaticFieldInitialization = null;
        public bool InAssign = false;
        public bool InStructVariableDeclaration = false;
        public string ForcedReturnValue = null;
        public IDictionary<string, string> Labels = null;
        public bool InCase = false;
        public bool CombineStatementEnabled = true;
        public bool EnableTypenameForCodeType = true;
        // SemanticModel for Roslyn-based type analysis
        public SemanticModel SemanticModel = null;

        // Code for anonymous variables
        public bool WithinAnonymousMethod = false;
        public string AnonymousMethodObject = null;
        public string AnonymousMethodClass = null;
        public bool AtLeastOneAnonymousMethod = false;

        public IDictionary<string, AnonymousVariable> Variables
        {
            get
            {
                return (mVariablesUsedInAnonymousMethods);
            }
        }

        public void UsePredefinedMember(string membername, Kind kind)
        {
            Debug.Assert((kind == Kind.This) || (kind == Kind.Base));

            if (WithinAnonymousMethod == false)
            {
                return;
            }

            if (mVariablesUsedInAnonymousMethods == null)
            {
                mVariablesUsedInAnonymousMethods = new Dictionary<string, AnonymousVariable>();
            }

            AnonymousVariable var;
            if (mVariablesUsedInAnonymousMethods.TryGetValue(membername, out var) == false)
            {
                // If it has not been declared already, that means it is declared outside
                var = new AnonymousVariable(membername, Declared.Outside, kind);
                mVariablesUsedInAnonymousMethods.Add(membername, var);
            }
        }

        // Changed from IVariableDeclaration to ILocalSymbol
        public void UseVariable(string variableName, ILocalSymbol localSymbol)
        {
            if (WithinAnonymousMethod == false)
            {
                return;
            }

            if (mVariablesUsedInAnonymousMethods == null)
            {
                mVariablesUsedInAnonymousMethods = new Dictionary<string, AnonymousVariable>();
            }

            AnonymousVariable var;
            if (mVariablesUsedInAnonymousMethods.TryGetValue(variableName, out var) == false)
            {
                // If it has not been declared already, that means it is declared outside
                var = new AnonymousVariable(variableName, Declared.Outside, localSymbol);
                mVariablesUsedInAnonymousMethods.Add(variableName, var);
            }
        }

        // Changed from IParameterDeclaration to IParameterSymbol
        public void UseParameter(string parameterName, IParameterSymbol parameterSymbol)
        {
            if (WithinAnonymousMethod == false)
            {
                return;
            }

            if (mVariablesUsedInAnonymousMethods == null)
            {
                mVariablesUsedInAnonymousMethods = new Dictionary<string, AnonymousVariable>();
            }

            AnonymousVariable var;
            if (mVariablesUsedInAnonymousMethods.TryGetValue(parameterName, out var) == false)
            {
                // If it has not been declared already, that means it is declared outside
                var = new AnonymousVariable(parameterName, Declared.Outside, parameterSymbol);
                mVariablesUsedInAnonymousMethods.Add(parameterName, var);
            }
        }

        // Changed from IVariableDeclaration to ILocalSymbol
        public void DeclareVariable(string variableName, ILocalSymbol localSymbol)
        {
            if (WithinAnonymousMethod == false)
            {
                return;
            }
            if (mVariablesUsedInAnonymousMethods == null)
            {
                mVariablesUsedInAnonymousMethods = new Dictionary<string, AnonymousVariable>();
            }
            AnonymousVariable var = new AnonymousVariable(variableName, Declared.Inside, localSymbol);
            // When the variable is declared the first time, it should not be already used ;)
            // So Add() should be safe...
            mVariablesUsedInAnonymousMethods[variableName] = var;
        }

        // Changed from IParameterDeclaration to IParameterSymbol
        public void DeclareParameter(string parameterName, IParameterSymbol parameterSymbol)
        {
            if (WithinAnonymousMethod == false)
            {
                return;
            }
            if (mVariablesUsedInAnonymousMethods == null)
            {
                mVariablesUsedInAnonymousMethods = new Dictionary<string, AnonymousVariable>();
            }
            AnonymousVariable var = new AnonymousVariable(parameterName, Declared.Inside, parameterSymbol);
            mVariablesUsedInAnonymousMethods[parameterName] = var;
        }

        public void ClearAnonymousVariables()
        {
            if (mVariablesUsedInAnonymousMethods != null)
            {
                mVariablesUsedInAnonymousMethods.Clear();
            }
            AnonymousMethodObject = null;
            AnonymousMethodClass = null;
        }

        // Code for finally statements
#if DISABLED    // Doesn't handle completely finally
        private Stack<StringData> mFinallyStatements = null;

        public void PushFinallyStatement(StringData finallyStatement)
        {
            if (mFinallyStatements == null)
            {
                mFinallyStatements = new Stack<StringData>();
            }
            mFinallyStatements.Push(finallyStatement);
        }

        public void PopFinallyStatement()
        {
            mFinallyStatements.Pop();
        }

        public StringData RetrieveCurrentFinallyStatement
#endif

        //#if DEBUG
        public string DebugTypeFullName;
        public string DebugMethodName;
        //#endif

        // Changed from IType to ITypeSymbol
        public ParsingInfo(ITypeSymbol declaringType)
        {
            DeclaringType = declaringType;

            // In Roslyn, you typically need the syntax node separately
            // If you have access to the syntax tree, you can find the declaration:
            // BaseDeclaringType = declaringType.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as TypeDeclarationSyntax;

            // For now, we leave it null and set it separately when available
            BaseDeclaringType = null;

            //#if DEBUG
            ITypeInfo type = TypeInfoManager.GetTypeInfo(declaringType);
            if (type != null)
            {
                DebugTypeFullName = type.FullName;
            }
            //#endif
        }

        public void ResetBetweenStatements()
        {
            // Make sure that everything local is reset correctly...
            if (CurrentCast != null)
            {
                Debug.Assert(CurrentCast.Count == 0);
            }
            Debug.Assert(InStackAlloc == false);
            Debug.Assert(ParsingField == false);
            if (CurrentGenericArgument != null)
            {
                Debug.Assert(CurrentGenericArgument.Count == 0);
            }

            MethodType = MethodType.NORMAL;
            MethodName = "";
            InAssign = false;
            InStructVariableDeclaration = false;

            if (mStackOfInterfaceCalls != null)
            {
                Debug.Assert(mStackOfInterfaceCalls.Count == 0);
            }
            if (mStackOfPropertyIndexerTarget != null)
            {
                Debug.Assert(mStackOfPropertyIndexerTarget.Count == 0);
            }

            /*
             * See if this is a valid assertion...
             * 
                        if (CurrentPropertyType != null)
                        {
                            Debug.Assert(CurrentPropertyType.Count == 0);
                        }
             */
        }

        public void AddToPreStatements(StringData data)
        {
            if (mExpressionPreStatements == null)
            {
                mExpressionPreStatements = new List<StringData>();
            }
            mExpressionPreStatements.Add(data);
        }

        private void AddToPreStatements(ICollection<StringData> data)
        {
            if ((data == null) || (data.Count == 0))
            {
                return;
            }
            if (mExpressionPreStatements == null)
            {
                mExpressionPreStatements = new List<StringData>();
            }
            mExpressionPreStatements.AddRange(data);
        }

        public void AddToPostStatements(StringData data)
        {
            if (mExpressionPostStatements == null)
            {
                mExpressionPostStatements = new List<StringData>();
            }
            mExpressionPostStatements.Add(data);
        }

        private void AddToPostStatements(ICollection<StringData> data)
        {
            if ((data == null) || (data.Count == 0))
            {
                return;
            }
            if (mExpressionPostStatements == null)
            {
                mExpressionPostStatements = new List<StringData>();
            }
            mExpressionPostStatements.AddRange(data);
        }

        public StringData[] GetPreStatements()
        {
            if (mExpressionPreStatements == null)
            {
                return (null);
            }
            if (mExpressionPreStatements.Count == 0)
            {
                return (null);
            }
            return (mExpressionPreStatements.ToArray());
        }

        public StringData[] GetPostStatements()
        {
            if (mExpressionPostStatements == null)
            {
                return (null);
            }
            if (mExpressionPostStatements.Count == 0)
            {
                return (null);
            }
            return (mExpressionPostStatements.ToArray());
        }

        public StatementState RetrieveStatementState()
        {
            return (new StatementState(RetrievePreStatements(), RetrievePostStatements()));
        }

        public void AddStatementState(StatementState state)
        {
            AddToPreStatements(state.PreStatements);
            AddToPreStatements(state.PostStatements);
        }

        private StringData[] RetrievePreStatements()
        {
            StringData[] data = GetPreStatements();
            ClearPreStatements();
            return (data);
        }

        private StringData[] RetrievePostStatements()
        {
            StringData[] data = GetPostStatements();
            ClearPostStatements();
            return (data);
        }

        public void ClearPreStatements()
        {
            if (mExpressionPreStatements != null)
            {
                mExpressionPreStatements.Clear();
            }
        }

        public void ClearPostStatements()
        {
            if (mExpressionPostStatements != null)
            {
                mExpressionPostStatements.Clear();
            }
        }

        public void PushLazyPropertyGet()
        {
            if (CurrentPropertyType == null)
            {
                return;
            }
            CurrentPropertyType.Push(PropertyType.ENABLE_GET);
        }

        public void PopLazyPropertyGet()
        {
            if (CurrentPropertyType == null)
            {
                return;
            }
            PropertyType usedProperty = CurrentPropertyType.Pop();
            Debug.Assert(usedProperty == PropertyType.ENABLE_GET);
        }

        public void PushInterfaceCall(bool value)
        {
            if (mStackOfInterfaceCalls == null)
            {
                mStackOfInterfaceCalls = new Stack<bool>();
            }
            mStackOfInterfaceCalls.Push(value);
        }

        public bool PopInterfaceCall()
        {
            return (mStackOfInterfaceCalls.Pop());
        }

        public void PushPropertyIndexerTarget(string indexerTarget)
        {
            if (mStackOfPropertyIndexerTarget == null)
            {
                mStackOfPropertyIndexerTarget = new Stack<string>();
            }
            mStackOfPropertyIndexerTarget.Push(indexerTarget);
        }

        public string PopPropertyIndexerTarget()
        {
            return (mStackOfPropertyIndexerTarget.Pop());
        }

        private List<StringData> mExpressionPreStatements = null;
        private List<StringData> mExpressionPostStatements = null;
        private Stack<bool> mStackOfInterfaceCalls = null;
        private Stack<string> mStackOfPropertyIndexerTarget = null;
        private IDictionary<string, AnonymousVariable> mVariablesUsedInAnonymousMethods = null;
    }

    public struct StatementState
    {
        public StatementState(StringData[] preStatements, StringData[] postStatements)
        {
            PreStatements = preStatements;
            PostStatements = postStatements;
        }

        public StringData[] PreStatements;
        public StringData[] PostStatements;
    }

    public enum Declared
    {
        Inside,
        Outside,
    }

    public enum Kind
    {
        LocalVariable,
        Parameter,
        This,
        Base,
    }

    public class AnonymousVariable
    {
        // Changed from IParameterDeclaration to IParameterSymbol
        public AnonymousVariable(string name, Declared declared, IParameterSymbol parameterSymbol)
        {
            OldName = NewName = name;
            mDeclared = declared;
            mKind = Kind.Parameter;
            UsedInside = true;
            ParameterSymbol = parameterSymbol;
        }

        // Changed from IVariableDeclaration to ILocalSymbol
        public AnonymousVariable(string name, Declared declared, ILocalSymbol localSymbol)
        {
            OldName = NewName = name;
            mDeclared = declared;
            mKind = Kind.LocalVariable;
            UsedInside = true;
            LocalSymbol = localSymbol;
        }

        public AnonymousVariable(string name, Declared declared, Kind kind)
        {
            OldName = NewName = name;
            mDeclared = declared;
            mKind = kind;
            UsedInside = true;
        }

        public Declared Declared
        {
            get
            {
                return (mDeclared);
            }
        }

        public Kind Kind
        {
            get
            {
                return (mKind);
            }
        }

        public bool UsedInside;
        public string OldName;
        public string NewName;
        // Changed from IVariableDeclaration to ILocalSymbol
        public ILocalSymbol LocalSymbol;
        // Changed from IParameterDeclaration to IParameterSymbol
        public IParameterSymbol ParameterSymbol;

        private Declared mDeclared;
        private Kind mKind;
    }
}