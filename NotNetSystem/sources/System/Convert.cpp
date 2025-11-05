/*
 * NotNetSystem
 * .NET API Copyrighted by Microsoft
 */

#include "NotNetSystem/System/Convert.h"
#include "NotNetRuntime/System/String.h"

#ifndef CN_NO_SYSTEM_CONVERT

namespace System
{

Int32 Convert::ToInt32(System::String * str)
{
    return (wcstol(str->__ToCString__(), 0, 10));
}

}

#endif
