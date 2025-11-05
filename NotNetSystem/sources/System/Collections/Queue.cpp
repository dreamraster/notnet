/*
 * NotNetSystem
 * .NET API Copyrighted by Microsoft
 */

#include "NotNetSystem/System/Collections/Queue.h"

#ifndef CN_NO_SYSTEM_COLLECTIONS_QUEUE
namespace System
{
namespace Collections
{

void * * Queue::s__InterfaceMap__ = NULL;
//void * * Queue::QueueEnumerator::s__InterfaceMap__ = NULL;

void Queue::__RegisterId__()
{
    s__InterfaceMap__ = NotNetRuntime::InterfaceMapper::RegisterObject(sizeof(Queue));
}

/*
void Queue::QueueEnumerator::__RegisterId__()
{
    NotNetRuntime::InterfaceInfo info[] = 
    {
        CN_IMPLEMENT(Wrapper__IEnumerator),
    };

    // TODO: Finish
    s__InterfaceMap__ = NotNetRuntime::InterfaceMapper::RegisterObject(sizeof(QueueEnumerator), info, sizeof(info) / sizeof(info[0]), NULL);
}
*/

Queue::Queue()
{
    // Do nothing...
}

Object * Queue::Clone()
{
    NOTNET_NOT_IMPLEMENTED();
    return (NULL);
}

}
}

#endif

