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

#ifndef __NotNetRUNTIME_H__
#define __NotNetRUNTIME_H__

#include "NotNetRuntime/Internal/__Math__.h"
#include "NotNetRuntime/Internal/BaseStruct.h"
#include "NotNetRuntime/Internal/BaseTypes.h"
#include "NotNetRuntime/Internal/Box.h"
#include "NotNetRuntime/Internal/Cast.h"
#include "NotNetRuntime/Internal/EnumWrapper.h"
#include "NotNetRuntime/Internal/IInterface.h"
#include "NotNetRuntime/Internal/PointerWrapper.h"
#include "NotNetRuntime/Internal/Primitives.h"
#include "NotNetRuntime/Internal/Typeof.h"
#include "NotNetRuntime/Internal/Tracer.h"

#include "NotNetRuntime/System/Object.h"
#include "NotNetRuntime/System/Array.h"
#include "NotNetRuntime/System/CharEnumerator.h"
#include "NotNetRuntime/System/StringComparison.h"
#include "NotNetRuntime/System/ValueType.h"
#include "NotNetRuntime/System/Text/StringBuilder.h"
#include "NotNetRuntime/System/MulticastDelegate.h"
#include "NotNetRuntime/InterfaceMapper.h"
#include "NotNetRuntime/InitOptions.h"

// NotNet uses float macros for some of the float constants.
#include <float.h>
// Same for Int32 and Int64 min as some compiler have some issues with the constant as is. For example VC++ will issue a warning...
#include <limits.h>

void NotNetRuntime__PopulateInterfaceMaps();

namespace NotNetRuntime
{
    struct InitOptions;

    void Setup(const InitOptions & options);
    void Teardown();

    void Trace(unsigned char currentMark);

    System::Int32 GetHashCode(void * bufferToCrc, System::Int32 length);
    System::Int32 GetHashCodeForString(System::Char * textToCrc, System::Int32 length);

    NOTNET_FINLINE
    void SetFixed(void * /*ptr*/, System::Boolean /*fix*/)
    {
        // Do nothing...
        // TODO: Implement
    }
}

// Common Functions.
#define NOTNET_SNWPRINTF( str, size, count, format, ... ) swprintf( str, size, format, __VA_ARGS__ )

// Pooler.
#include "NotNetRuntime/StringPooler.h"

#endif

