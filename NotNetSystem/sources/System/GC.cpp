/*
 * NotNetSystem
 * .NET API Copyrighted by Microsoft
 */

#include "NotNetSystem/System/GC.h"
#include "NotNetRuntime/External/gc/gc.h"

#ifndef CN_NO_SYSTEM_GC
namespace System
{
    void GC::Collect(int numGenerations)
    {
        GC_collect_a_little();
    }
}
#endif
