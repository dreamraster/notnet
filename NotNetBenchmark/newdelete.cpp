/*
    NotNetBenchmark
*/

#include <stdlib.h>

void * __CRTDECL operator new(size_t size)
{
    return (malloc(size));
}

void __CRTDECL operator delete(void * buffer)
{
    free(buffer);
}

void * __CRTDECL operator new[](size_t size)
{
    return (malloc(size));
}

void __CRTDECL operator delete[](void * buffer)
{
    free(buffer);
}
