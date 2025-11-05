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

#ifndef __SYSTEM_DELEGATE_H__
#define __SYSTEM_DELEGATE_H__

#include "NotNetRuntime/System/Object.h"

namespace System
{
    namespace Reflection
    {
        class MethodInfo;
    }

    template <typename T>
    class Array__G;

    class MulticastDelegate;

    class Delegate : public System::Object
    {
    public:
        CN_DYNAMIC_ID()

        static System::Delegate * Combine(System::Delegate * a, System::Delegate * b);
        static System::Delegate * Combine(System::Array__G< System::Delegate * > *);
        static System::Delegate * Remove(System::Delegate * source, System::Delegate * value);

        static System::Delegate * InternalCreateDelegate(System::Type * type, System::Object * firstArgument, System::Reflection::MethodInfo * method);

        System::Array__G<System::Delegate *> * GetInvocationList();
        System::Reflection::MethodInfo * get_Method();
        System::Object * get_Target();
        System::Object * Clone();

        System::Object * DynamicInvoke(System::Array__G< System::Object * > *);

    protected:
        virtual System::Delegate * CombineImpl(System::Delegate * other);
        virtual System::Delegate * RemoveImpl(System::Delegate * other);

        // An interesting C++ feature - it seems that MulticastDelegate that derives publicly from Delegate
        // Can't access protected methods of Delegate
        // Make it friend for the moment
        // TODO: See why friend is needed!
        friend class MulticastDelegate;
    };

}
#endif
