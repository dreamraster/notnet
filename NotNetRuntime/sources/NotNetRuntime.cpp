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

#include "NotNetRuntime/NotNetRuntime.h"
#include "NotNetRuntime/System/IDisposable.h"
#include "NotNetRuntime/System/Delegate.h"
#include "NotNetRuntime/System/MulticastDelegate.h"
#include "NotNetRuntime/System/CharEnumerator.h"
#include "NotNetRuntime/System/Text/StringBuilder.h"
#include "NotNetRuntime/Internal/Box.h"
#include "NotNetRuntime/Internal/__Math__.h"
#include "NotNetRuntime/External/gc/gc.h"
#include <math.h>
#include <stdlib.h>
#include <stdarg.h>

NotNetRuntime::InitOptions NotNetRuntime::InitOptions::sOptions;

System::String * NotNetRuntime::BaseTypeWrapper<bool>::FalseString;
System::String * NotNetRuntime::BaseTypeWrapper<bool>::TrueString;

const System::Single NotNetRuntime::BaseTypeWrapper<System::Single>::Epsilon = FLT_EPSILON;
const System::Single NotNetRuntime::BaseTypeWrapper<System::Single>::MaxValue = FLT_MAX;
const System::Single NotNetRuntime::BaseTypeWrapper<System::Single>::MinValue = -FLT_MAX;
// Those values don't exist in limits.h...
const System::Single NotNetRuntime::BaseTypeWrapper<System::Single>::NaN = FLT_MAX;                   // TODO:    Update this
const System::Single NotNetRuntime::BaseTypeWrapper<System::Single>::NegativeInfinity = -FLT_MAX;     // TODO:    Update this
const System::Single NotNetRuntime::BaseTypeWrapper<System::Single>::PositiveInfinity = +FLT_MAX;     // TODO:    Update this

const System::Double NotNetRuntime::BaseTypeWrapper<System::Double>::Epsilon = DBL_EPSILON;
const System::Double NotNetRuntime::BaseTypeWrapper<System::Double>::MaxValue = DBL_MAX;
const System::Double NotNetRuntime::BaseTypeWrapper<System::Double>::MinValue = -DBL_MAX;
// Those values don't exist in limits.h...
const System::Double NotNetRuntime::BaseTypeWrapper<System::Double>::NaN = DBL_MAX;                   // TODO:    Update this
const System::Double NotNetRuntime::BaseTypeWrapper<System::Double>::NegativeInfinity = -DBL_MAX;     // TODO:    Update this
const System::Double NotNetRuntime::BaseTypeWrapper<System::Double>::PositiveInfinity = +DBL_MAX;     // TODO:    Update this

const System::Decimal NotNetRuntime::BaseTypeWrapper<System::Decimal>::MaxValue = +DBL_MAX;           // TODO:    Update this
const System::Decimal NotNetRuntime::BaseTypeWrapper<System::Decimal>::MinValue = -DBL_MAX;           // TODO:    Update this
const System::Decimal NotNetRuntime::BaseTypeWrapper<System::Decimal>::MinusOne = -1.0f;              // TODO:    Update this
const System::Decimal NotNetRuntime::BaseTypeWrapper<System::Decimal>::One = +1.0f;                   // TODO:    Update this
const System::Decimal NotNetRuntime::BaseTypeWrapper<System::Decimal>::Zero = +0.0f;                  // TODO:    Update this

void * * System::__Void__::s__InterfaceMap__ = NULL;

void * * NotNetRuntime::BaseTypeWrapper<System::Boolean>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::SByte>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Byte>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Int16>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::UInt16>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Char>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Int32>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::UInt32>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Int64>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::UInt64>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Single>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Double>::s__InterfaceMap__ = NULL;
void * * NotNetRuntime::BaseTypeWrapper<System::Decimal>::s__InterfaceMap__ = NULL;

void NotNetRuntime__PopulateInterfaceMaps()
{
    // Basic objects
    System::Object::__RegisterId__();
    System::__Void__::__RegisterId__();

    // Basic interfaces first so primitive objects can be registered
    System::IComparable::__RegisterId__();
    System::IFormattable::__RegisterId__();
    System::IDisposable::__RegisterId__();
    System::ICloneable::__RegisterId__();
    System::Collections::IEnumerator::__RegisterId__();
    System::Collections::IEnumerable::__RegisterId__();
    System::Collections::ICollection::__RegisterId__();
    System::Collections::IList::__RegisterId__();

    // Register string before NotNetRuntime::BaseTypeWrapper<System::Boolean>
    //  As it registers False and True string but the interface map was not already set up correctly...
    System::String::__RegisterId__();

    NotNetRuntime::BaseTypeWrapper<System::Boolean>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::SByte>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Byte>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Int16>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::UInt16>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Char>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Int32>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::UInt32>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Int64>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::UInt64>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Single>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Double>::__RegisterId__();
    NotNetRuntime::BaseTypeWrapper<System::Decimal>::__RegisterId__();

    // Then more complex base types
    System::Delegate::__RegisterId__();
    System::MulticastDelegate::__RegisterId__();

    // Finally the more complex types
    System::CharEnumerator::__RegisterId__();
    System::Text::StringBuilder::__RegisterId__();
}

void NotNetRuntime::BaseTypeWrapper<System::Boolean>::__RegisterId__()
{
    NotNetRuntime::InterfaceInfo info[] =
    {
        CN_IMPLEMENT(Wrapper__IComparable),
        //CN_IMPLEMENT(Wrapper__IConvertible),
        CN_IMPLEMENT(Wrapper__IComparable__G1),
        CN_IMPLEMENT(Wrapper__IEquatable__G1),
    };
    s__InterfaceMap__ = NotNetRuntime::InterfaceMapper::RegisterObject(sizeof(NotNetRuntime::BoxedObject<NotNetRuntime::BaseTypeWrapper<System::Boolean> >), info, sizeof(info) / sizeof(info[0]), NULL);

    FalseString = NotNetRuntime::StringPooler::GetOrCreateString(L"False");
    TrueString = NotNetRuntime::StringPooler::GetOrCreateString(L"True");
}

#define IMPLEMENT_REGISTER_ID(type)                                                 \
void NotNetRuntime::BaseTypeWrapper<type>::__RegisterId__()                   \
{                                                                                   \
    NotNetRuntime::InterfaceInfo info[] =                                         \
    {                                                                               \
        CN_IMPLEMENT(Wrapper__IComparable),                                         \
        CN_IMPLEMENT(Wrapper__IFormattable),                                        \
        /*CN_IMPLEMENT(Wrapper__IConvertible),*/                                    \
        CN_IMPLEMENT(Wrapper__IComparable__G1),                                     \
        CN_IMPLEMENT(Wrapper__IEquatable__G1),                                      \
    };                                                                              \
    s__InterfaceMap__ = NotNetRuntime::InterfaceMapper::RegisterObject(sizeof(NotNetRuntime::BoxedObject<NotNetRuntime::BaseTypeWrapper<type> >), info, sizeof(info) / sizeof(info[0]), NULL);   \
}

IMPLEMENT_REGISTER_ID(System::Byte)
IMPLEMENT_REGISTER_ID(System::SByte)
IMPLEMENT_REGISTER_ID(System::Char)
IMPLEMENT_REGISTER_ID(System::Int16)
IMPLEMENT_REGISTER_ID(System::UInt16)
IMPLEMENT_REGISTER_ID(System::Int32)
IMPLEMENT_REGISTER_ID(System::UInt32)
IMPLEMENT_REGISTER_ID(System::Int64)
IMPLEMENT_REGISTER_ID(System::UInt64)
IMPLEMENT_REGISTER_ID(System::Single)
IMPLEMENT_REGISTER_ID(System::Double)
IMPLEMENT_REGISTER_ID(System::Decimal)

namespace NotNetRuntime
{

    template <> System::String * CommonBaseTypeWrapper<System::Int32>::ToString()
    {
        System::Char  text[16];
        NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%d", mValue);
        return (System::String::__Create__(text));
    }

    template <> System::String * CommonBaseTypeWrapper<System::Single>::ToString()
    {
        System::Char  text[16];
        NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%f", mValue);
        return (System::String::__Create__(text));
    }

    template <> System::String * CommonBaseTypeWrapper<System::Double>::ToString()
    {
        System::Char  text[16];
        NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%f", mValue);
        return (System::String::__Create__(text));
    }

    //template <>       //  The class is already specialized, so we just need to define the method (don't define it as specialized)
                    //  Also because that's a specialization, if it is not inlined, this should not be defined in a header...
    System::String * BaseTypeWrapper<System::Int32>::ToString(System::String * format)
    {
        // Partially supported... Currently only so the unit-test can run...
        const System::Char * buffer = format->__ToCString__();
        if (format->get_Length() == 1)
        {
            System::Char  text[16];
            if (buffer[0] == L'X')
            {
                NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%X", mValue);
                return (System::String::__Create__(text));
            }
            else if (buffer[0] == L'x')
            {
                NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%x", mValue);
                return (System::String::__Create__(text));
            }
        }
        return (ToString());
    }

    System::String * BaseTypeWrapper<System::Char>::ToString(System::String * /*format*/, System::IFormatProvider * /*formatProvider*/)
    {
        NOTNET_NOT_IMPLEMENTED();
        return (NULL);
    }

    System::Double __Math__::Modulo(System::Double a, System::Double b)
    {
        // Something like that...
        double  f = a / b;
        f = floor(f) * b;
        return (a - f);
    }

    System::Int32 BaseTypeWrapper<System::Int32>::Parse(System::String * value)
    {
        int integer = wcstol(value->__ToCString__(), 0, 10);
        // Currently this code doesn't handle exceptions correctly if the conversion is incorrect...
        // TODO:    Manage exceptions accordingly...
        return (integer);
    }

    System::Int16 BaseTypeWrapper<System::Int16>::Parse(System::String * value)
    {
        int integer = wcstol(value->__ToCString__(), 0, 10);
        // Currently this code doesn't handle exceptions correctly if the conversion is incorrect...
        // TODO:    Manage exceptions accordingly...
        return (System::Int16)(integer);
    }

    System::UInt16 BaseTypeWrapper<System::UInt16>::Parse(System::String * value)
    {
        int integer = wcstol(value->__ToCString__(), 0, 10);
        // Currently this code doesn't handle exceptions correctly if the conversion is incorrect...
        // TODO:    Manage exceptions accordingly...
        return (System::UInt16)(integer);
    }

    System::Decimal BaseTypeWrapper<System::Decimal>::Parse(System::String * value, System::IFormatProvider * /* formatProvider */)
    {
        double d = wcstof(value->__ToCString__(), 0);
        // Currently this code doesn't handle exceptions correctly if the conversion is incorrect...
        // TODO:    Manage exceptions accordingly...
        return (d);
    }

}

// If you change this code, make sure that the parser is updated accoordingly...
// And the other way around too
//  Search for CppUtil.GetStringHashCode in NotNet assembly
System::Int32 NotNetRuntime::GetHashCode(void * bufferToCrc, System::Int32 length)
{
    // The assumption is that the hashcode is calculated during parsing with FNV1
    // We certainly want to implement a simpler / faster algorithm with some other optimizations... like loop unrolling, etc...
    const System::UInt32    OFFSET_BASIS = 2166136261;
    const System::UInt32    FNV_PRIME = 16777619;

    System::UInt32 hashCode = OFFSET_BASIS;
    char * buffer = (char *)bufferToCrc;
    char * endBuffer = buffer + length;
    while (buffer < endBuffer)
    {
        hashCode ^= (System::UInt32)(*buffer++);
        System::UInt64 result = (System::UInt64)hashCode * (System::UInt64)FNV_PRIME;
        hashCode = (System::UInt32)result;
    }
    return (System::Int32)(hashCode);
}

System::Int32 NotNetRuntime::GetHashCodeForString(System::Char * textToCrc, System::Int32 length)
{
    // The assumption is that the hashcode is calculated during parsing with FNV1
    // We certainly want to implement a simpler / faster algorithm with some other optimizations... like loop unrolling, etc...
    const System::UInt32    OFFSET_BASIS = 2166136261;
    const System::UInt32    FNV_PRIME = 16777619;

    System::UInt32 hashCode = OFFSET_BASIS;
    System::Char * buffer = textToCrc;
    System::Char * endBuffer = buffer + length;
    while (buffer < endBuffer)
    {
        hashCode ^= (System::UInt32)(*buffer++);
        System::UInt64 result = (System::UInt64)hashCode * (System::UInt64)FNV_PRIME;
        hashCode = (System::UInt32)result;
    }
    return (System::Int32)(hashCode);
}

void NotNetRuntime::Setup(const NotNetRuntime::InitOptions & options)
{
    NotNetRuntime::InitOptions::sOptions = options;
    GC_INIT();

    NotNetRuntime::InterfaceMapper::Setup(options);
    NotNetRuntime__PopulateInterfaceMaps();
}

void NotNetRuntime::Teardown()
{
    NotNetRuntime::InterfaceMapper::Teardown();
    GC_win32_free_heap();
}

const NotNetRuntime::InitOptions & NotNetRuntime::GetOptions()
{
    return (NotNetRuntime::InitOptions::sOptions);
}

void NotNetRuntime::Trace(unsigned char currentMark)
{
    // Trace the types...
    InterfaceMapper::Trace(currentMark);

    // Trace pooled strings
    StringPooler::Trace(currentMark);

    // Trace static members
    // This is actually already traced by the string pooler
    //GCManager::Trace(System::String::Empty, currentMark);
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Boolean>::ToString()
{
    if (mValue == true)
    {
        return (TrueString);
    }
    else
    {
        return (FalseString);
    }
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Byte>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%c", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::SByte>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%c", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Char>::ToString()
{
    // Don't use _snwprintf_s, as in some cases (like \xffff), the buffer won't be incorrectly filled...
    System::Char  text[2];
    text[0] = mValue;
    text[1] = '\0';
    // TODO: We might want to use the stringpooler instead
    return (System::String::__CreateWithLengthKnown__(text, 1));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Int16>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%d", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Int16>::ToString(System::String * /* format */)
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%d", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::UInt16>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%u", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::UInt16>::ToString(System::String * /* format */)
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%d", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::UInt32>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%d", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::UInt32>::ToString(System::String * /* format */)
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%d", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Int64>::ToString()
{
    System::Char  text[32];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%ld", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::UInt64>::ToString()
{
    System::Char  text[32];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%lu", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Int64>::ToString(System::String * /*format*/)
{
    System::Char  text[32];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%ld", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::UInt64>::ToString(System::String * /*format*/)
{
    System::Char  text[32];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%lu", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Single>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%f", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Double>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%f", mValue);
    return (System::String::__Create__(text));
}

System::String * NotNetRuntime::BaseTypeWrapper<System::Decimal>::ToString()
{
    System::Char  text[16];
    NOTNET_SNWPRINTF(text, CN_ARRAY_SIZE(text), CN_ARRAY_SIZE(text), L"%f", (System::Int32)(mValue));
    return (System::String::__Create__(text));
}
