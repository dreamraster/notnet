/*
    NotNetBenchmark
*/

#include "stdafx.h"
#include <conio.h>

// Warnings related to using switch with flag based enums
#pragma warning (disable: 4063)     //  warning C4063: case '3' is not a valid value for switch of enum 'NotNetUnitTestData::Flow::TestSwitch::Foo'
// Warnings related to unused variables
#pragma warning (disable: 4100)     //  warning C4100: 'b' : unreferenced formal parameter
#pragma warning (disable: 4101)     //  warning C4101: 'exception1' : unreferenced local variable
#pragma warning (disable: 4189)     //  warning C4189: 'obj2' : local variable is initialized but not referenced
// Warnings related to unreferenced method / code
#pragma warning (disable: 4505)     //  warning C4505: 'NotNetUnitTestData::Generic::Predicate2__G<U,V>::__Cast__' : unreferenced local function has been removed
#pragma warning (disable: 4702)     //  warning C4702: unreachable code

#include "NotNetSystem/NotNetSystem.h"

namespace System
{
    class Type : public System::Object  // Bare minimum needed for the benchmark
    {
    public:
        CN_DYNAMIC_ID()

        static Type * Create()
        {
            Type * type = new Type();
            type->m__InterfaceMap__ = __GetInterfaceMap__();
            return (type);
        }
    };
    void * * Type::s__InterfaceMap__ = NULL;
}

#include "..\Output\notnetraytrace_method_definition.cpp"


void    RegisterSystemType()
{
    ::System::Type::s__InterfaceMap__ = NotNetRuntime::InterfaceMapper::RegisterObject(sizeof(::System::Type));

    //  The System::Type of System::Type has been created before its m__InterfaceMap__ was set correctly
    //  Fixup the pointer here
    ::System::Type * type = NotNetRuntime::InterfaceMapper::GetType(::System::Type::s__InterfaceMap__);
    type->m__InterfaceMap__ = ::System::Type::s__InterfaceMap__;
}

void MainTrace(unsigned char currentMark)
{
    notnetraytrace__AssemblyTrace(currentMark);
}

void *  UnmanagedAlloc(size_t size)        // Currently just used for the interface wrappers
{
    return (malloc(size));
}

void    UnmanagedFree(void * pointer)
{
    free(pointer);
}

void *  AllocateAfterGC(size_t size)
{
    __asm int 3;          // Detect if the buffer has been filled even after a GC
    return (NULL);
}

int __cdecl _tmain(int argc, _TCHAR* argv[])
{
    NotNetRuntime::InitOptions initOptions;
    initOptions.mInterfaceMapSize = 1 * 1024 * 1024;
    initOptions.mInterfaceMapBuffer = (char*)malloc(initOptions.mInterfaceMapSize);
    initOptions.mMainBufferSize = 128 * 1024 * 1024;
    void * buffer = malloc(initOptions.mMainBufferSize + 15);
    initOptions.mMainBuffer = (void *)((int)(buffer) & 0xfffffff0); // Make sure it is aligned properly

    initOptions.mUnmanagedAllocateCallback = UnmanagedAlloc;
    initOptions.mUnmanagedFreeCallback = UnmanagedFree;
    initOptions.mRegisterSystemTypeCallback = RegisterSystemType;
    initOptions.mDestructGCObjectCallback = NULL;
    initOptions.mAllocateAfterGCCallback = AllocateAfterGC;
    initOptions.mMainTrace = MainTrace;

    NotNetRuntime::Setup(initOptions);
    NotNetSystem__Setup();                        // Initialize BCL

    notnetraytrace__Setup();                       // Populate the interface map and call the static constructors
    RayTraceBenchmark::BenchmarkMain::Start();
    notnetraytrace__Teardown();

    NotNetSystem__Teardown();
    NotNetRuntime::Teardown();

    _getch();
	return 0;
}

System::Type * NotNetRuntime::InterfaceMapper::CreateSystemType()
{
    return (System::Type::Create());
}

void    NotNetRuntime::InterfaceMapper::TraceSystemType(System::Type * type, unsigned char currentMark)
{
    // Trace
}
