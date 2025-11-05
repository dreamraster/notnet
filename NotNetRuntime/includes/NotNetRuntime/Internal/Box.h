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

#ifndef __NOTNET_BOX_H__
#define __NOTNET_BOX_H__

#include "NotNetRuntime/System/Object.h"
#include "NotNetRuntime/Internal/Cast.h"

namespace NotNetRuntime
{

    template <typename U>
    class BoxedObject : public System::Object
    {
    public:
        // This is a particular type, by itself it doesn't have any ID, it just forwards the boxed object ID

        static BoxedObject * __Create__(const U & value)
        {
            return (new BoxedObject(value));
        }

        NOTNET_FINLINE
        operator U()
        {
            return (mBoxedObject);
        }

        NOTNET_FINLINE
        U * GetUnboxedAddress()
        {
            return (&mBoxedObject);
        }

        virtual System::String *    ToString()
        {
            return (mBoxedObject.ToString());
        }

        virtual bool    Equals(System::Object * other)
        {
            return (mBoxedObject.Equals(other));
        }

        virtual System::Int32       GetHashCode()
        {
            return (mBoxedObject.GetHashCode());
        }

        U & get_Value()
        {
            return (mBoxedObject);
        }

    private:
        BoxedObject(const U & value)
            :   mBoxedObject(value)
        {
            m__InterfaceMap__ = U::__GetInterfaceMap__();

            // When boxing an object, make sure that the size is set correctly
            // We could do it during boxing but try to avoid the cost of writing to the interface map for each boxed object
            // We won't detect the issue at compile time, nor at boot, but only when boxing the type
            // Worst case scenario: If we detect the issue, later we could put the correct value back while still having the assert
            NOTNET_ASSERT(NotNetRuntime::InterfaceMapper::GetSize(m__InterfaceMap__) == sizeof(BoxedObject), "");
        }

        U   mBoxedObject;
    };

    template <typename U>
    class TypeParser
    {
    public:
        static U   Unbox(System::Object * instance)
        {
            NOTNET_FATAL(instance->__Cast__(U::__GetId__()) != NULL, STRINGIFY3("Could not unbox the instance to the structure type ", U, "!"));
            BoxedObject<U> * boxedObject = static_cast<BoxedObject<U> * >(instance);
            return (*boxedObject);
        }
    };

    // I believe this is the only place in NotNet that we are doing partial specialization
    // This is used to determine the real type when unboxing an object that is actually a reference object...
    // The main cases are for the arrays (when converting object item to the real case), or with generics...
    // Just cross the finger that your compiler is supporting this otherwise you'll have to deactivate some features...
    // There is probably other ways to do the same but it seems this one is the simplest...
    // Also you can see that the partial specialization is very simple, just one item,
    // so chances are that your compiler supports this without any issue...

    // Also we have to use an intermediate class as partial specialization doesn't work on templated functions
    template <typename U>
    class TypeParser<U *>
    {
    public:
        static U * Unbox(System::Object * instance)
        {
            if (instance != NULL)
            {
                NOTNET_FATAL(instance->__Cast__(U::__GetId__()) != NULL,
                    STRINGIFY3("Could not unbox the instance to the class type ", U, "!"));
            }
            return (U *)(instance);
        }
    };

    template <typename U>
    NOTNET_FINLINE
    U Unbox(System::Object * instance)
    {
        return (TypeParser<U>::Unbox(instance));
    }

    template <typename U>
    NOTNET_FINLINE
    U Unbox(NotNetRuntime::IInterface * instance)
    {
        return (TypeParser<U>::Unbox((System::Object *)instance));
    }
}

#endif
