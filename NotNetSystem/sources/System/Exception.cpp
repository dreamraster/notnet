/*
 * NotNetSystem
 * .NET API Copyrighted by Microsoft
 */

#include "NotNetSystem/System/Exception.h"

#ifndef CN_NO_SYSTEM_EXCEPTION

namespace System
{
void * * Exception::s__InterfaceMap__ = NULL;

void Exception::__RegisterId__()
{
    NotNetRuntime::InterfaceInfo info[] = 
    {
        {	Wrapper__ISerializable::__GetId__(),    new Wrapper__ISerializable   },
        {	Wrapper___Exception::__GetId__(),       new Wrapper___Exception     },
    };
    void * * interfaceMap = NotNetRuntime::InterfaceMapper::RegisterObject(sizeof(System::Exception), info, sizeof(info) / sizeof(info[0]), NULL);
    s__InterfaceMap__ = interfaceMap;
}

System::String * Exception::ToString()
{
    NOTNET_NOT_IMPLEMENTED();
    return (NULL);
}

int Exception::GetHashCode()
{
    NOTNET_NOT_IMPLEMENTED();
    return (0);
}

System::Type * Exception::GetType()
{
    NOTNET_NOT_IMPLEMENTED();
    return (NULL);
}

bool Exception::Equals(System::Object *)
{
    NOTNET_NOT_IMPLEMENTED();
    return (false);
}

System::String * Exception::get_Message()
{
    NOTNET_NOT_IMPLEMENTED();
    return (ToString());
}

System::Exception * Exception::GetBaseException()
{
    NOTNET_NOT_IMPLEMENTED();
    return (this);
}

System::String * Exception::get_StackTrace()
{
    NOTNET_NOT_IMPLEMENTED();
    return (NULL);
}

System::String * Exception::get_HelpLink()
{
    NOTNET_NOT_IMPLEMENTED();
    return (NULL);
}

void Exception::set_HelpLink(System::String *)
{
    NOTNET_NOT_IMPLEMENTED();
}

System::String * Exception::get_Source()
{
    NOTNET_NOT_IMPLEMENTED();
    return (NULL);
}

void Exception::set_Source(System::String *)
{
    NOTNET_NOT_IMPLEMENTED();
}

void Exception::GetObjectData(System::Runtime::Serialization::SerializationInfo *, System::Runtime::Serialization::StreamingContext)
{
    NOTNET_NOT_IMPLEMENTED();
}

System::Exception * Exception::get_InnerException()
{
    NOTNET_NOT_IMPLEMENTED();
    return (this);
}

System::Reflection::MethodBase * Exception::get_TargetSite()
{
    NOTNET_NOT_IMPLEMENTED();
    return (NULL);
}

}

#endif
