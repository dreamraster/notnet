/*
 * NotNetSystem
 * .NET API Copyrighted by Microsoft
 */

#ifndef __NotNetSYSTEM_H__
#define __NotNetSYSTEM_H__

// System by default include Runtime, so the user doesn't have to include it...
#include "NotNetRuntime/NotNetRuntime.h"
#include "NotNetSystem/SystemForward.h"
#include "NotNetSystem/DisabledTypes.h"

void NotNetSystem__Setup();
void NotNetSystem__Teardown();

#ifndef CN_NO_SYSTEM_ATTRIBUTE
#include "NotNetSystem/System/Attribute.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_SPECIALIZED_STRINGCOLLECTION
#include "NotNetSystem/System/Collections/Specialized/StringCollection.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_SPECIALIZED_STRINGENUMERATOR
#include "NotNetSystem/System/Collections/Specialized/StringEnumerator.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_SPECIALIZED_BITVECTOR32
#include "NotNetSystem/System/Collections/Specialized/BitVector32.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_SPECIALIZED_LISTDICTIONARY
#include "NotNetSystem/System/Collections/Specialized/ListDictionary.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_ARRAYLIST
#include "NotNetSystem/System/Collections/ArrayList.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_QUEUE
#include "NotNetSystem/System/Collections/Queue.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_DICTIONARYENTRY
#include "NotNetSystem/System/Collections/DictionaryEntry.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_IDICTIONARYENUMERATOR
#include "NotNetSystem/System/Collections/IDictionaryEnumerator.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_IDICTIONARY
#include "NotNetSystem/System/Collections/IDictionary.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_HASHTABLE
#include "NotNetSystem/System/Collections/Hashtable.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_GENERIC_IDICTIONARY__G2
#include "NotNetSystem/System/Collections/Generic/IDictionary__G2.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_GENERIC_LIST__G1
#include "NotNetSystem/System/Collections/Generic/List__G1.h"
#endif

#ifndef CN_NO_SYSTEM_INTPTR
#include "NotNetSystem/System/IntPtr.h"
#endif

#ifndef CN_NO_SYSTEM_UINTPTR
#include "NotNetSystem/System/UIntPtr.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_COLLECTIONBASE
#include "NotNetSystem/System/Collections/CollectionBase.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_READONLYCOLLECTIONBASE
#include "NotNetSystem/System/Collections/ReadOnlyCollectionBase.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_DICTIONARYBASE
#include "NotNetSystem/System/Collections/DictionaryBase.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_SORTEDLIST
#include "NotNetSystem/System/Collections/SortedList.h"
#endif

#ifndef CN_NO_SYSTEM_IO_STREAM
#include "NotNetSystem/System/IO/Stream.h"
#endif

#ifndef CN_NO_SYSTEM_IO_FILEMODE
#include "NotNetSystem/System/IO/FileMode.h"
#endif

#ifndef CN_NO_SYSTEM_IO_FILEACCESS
#include "NotNetSystem/System/IO/FileAccess.h"
#endif

#ifndef CN_NO_SYSTEM_IO_FILESTREAM
#include "NotNetSystem/System/IO/FileStream.h"
#endif

#ifndef CN_NO_SYSTEM_IO_STREAMREADER
#include "NotNetSystem/System/IO/StreamReader.h"
#endif

#ifndef CN_NO_SYSTEM_IO_TEXTWRITER
#include "NotNetSystem/System/IO/TextWriter.h"
#endif

#ifndef CN_NO_SYSTEM_IO_TEXTREADER
#include "NotNetSystem/System/IO/TextReader.h"
#endif

#ifndef CN_NO_SYSTEM_MARSHALBYREFOBJECT
#include "NotNetSystem/System/MarshalByRefObject.h"
#endif

#ifndef CN_NO_SYSTEM_XML_XMLTEXTWRITER
#include "NotNetSystem/System/Xml/XmlTextWriter.h"
#endif

#ifndef CN_NO_SYSTEM_XML_SCHEMA_VALIDATIONEVENTARGS
#include "NotNetSystem/System/Xml/Schema/ValidationEventArgs.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_SERIALIZATION_ISERIALIZATIONSURROGATE
#include "NotNetSystem/System/Runtime/Serialization/ISerializationSurrogate.h"
#endif

#ifndef CN_NO_SYSTEM_GLOBALIZATION_UNICODECATEGORY
#include "NotNetSystem/System/Globalization/UnicodeCategory.h"
#endif

#ifndef CN_NO_SYSTEM_RANDOM
#include "NotNetSystem/System/Random.h"
#endif

#ifndef CN_NO_SYSTEM_CONSOLE
#include "NotNetSystem/System/Console.h"
#endif

#ifndef CN_NO_SYSTEM_CONVERT
#include "NotNetSystem/System/Convert.h"
#endif

#ifndef CN_NO_SYSTEM_DATETIME
#include "NotNetSystem/System/DateTime.h"
#endif

#ifndef CN_NO_SYSTEM_TIMESPAN
#include "NotNetSystem/System/TimeSpan.h"
#endif

#ifndef CN_NO_SYSTEM_ENVIRONMENT
#include "NotNetSystem/System/Environment.h"
#endif

#ifndef CN_NO_SYSTEM_DBNULL
#include "NotNetSystem/System/DbNull.h"
#endif

#ifndef CN_NO_SYSTEM_TYPECODE
#include "NotNetSystem/System/TypeCode.h"
#endif

#ifndef CN_NO_SYSTEM_THREADING_THREAD
#include "NotNetSystem/System/Threading/Thread.h"
#endif

#ifndef CN_NO_SYSTEM_THREADING_THREADSTART
#include "NotNetSystem/System/Threading/ThreadStart.h"
#endif

#ifndef CN_NO_SYSTEM_GC
#include "NotNetSystem/System/GC.h"
#endif

#ifndef CN_NO_SYSTEM_REFLECTION_MISSING
#include "NotNetSystem/System/Reflection/Missing.h"
#endif

#ifndef CN_NO_SYSTEM_TEXT_ENCODING
#include "NotNetSystem/System/Text/Encoding.h"
#endif

#ifndef CN_NO_SYSTEM_GLOBALIZATION_NUMBERFORMATINFO
#include "NotNetSystem/System/Globalization/NumberFormatInfo.h"
#endif

#ifndef CN_NO_SYSTEM_SYSTEMEXCEPTION
#include "NotNetSystem/System/SystemException.h"
#endif

#ifndef CN_NO_SYSTEM_ARITHMETICEXCEPTION
#include "NotNetSystem/System/ArithmeticException.h"
#endif

#ifndef CN_NO_SYSTEM_OVERFLOWEXCEPTION
#include "NotNetSystem/System/OverflowException.h"
#endif

#ifndef CN_NO_SYSTEM_ARGUMENTEXCEPTION
#include "NotNetSystem/System/ArgumentException.h"
#endif

#ifndef CN_NO_SYSTEM_NOTIMPLEMENTEDEXCEPTION
#include "NotNetSystem/System/NotImplementedException.h"
#endif

#ifndef CN_NO_SYSTEM_ARGUMENTNULLEXCEPTION
#include "NotNetSystem/System/ArgumentNullException.h"
#endif

#ifndef CN_NO_SYSTEM_ARGUMENTOUTOFRANGEEXCEPTION
#include "NotNetSystem/System/ArgumentOutOfRangeException.h"
#endif

#ifndef CN_NO_SYSTEM_BITCONVERTER
#include "NotNetSystem/System/BitConverter.h"
#endif

#ifndef CN_NO_SYSTEM_ICONVERTIBLE
#include "NotNetSystem/System/IConvertible.h"
#endif

#ifndef CN_NO_SYSTEM_MATH
#include "NotNetSystem/System/Math.h"
#endif

#ifndef CN_NO_SYSTEM_ACTIVATOR
#include "NotNetSystem/System/Activator.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_INTEROPSERVICES__THREAD
#include "NotNetSystem/System/Runtime/InteropServices/_Thread.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_INTEROPSERVICES_GCHANDLE
#include "NotNetSystem/System/Runtime/InteropServices/GCHandle.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_INTEROPSERVICES_GCHANDLETYPE
#include "NotNetSystem/System/Runtime/InteropServices/GCHandleType.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_INTEROPSERVICES_UNMANAGEDTYPE
#include "NotNetSystem/System/Runtime/InteropServices/UnmanagedType.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_SPECIALIZED_HYBRIDDICTIONARY
#include "NotNetSystem/System/Collections/Specialized/HybridDictionary.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_GENERIC_DICTIONARY__G2
#include "NotNetSystem/System/Collections/Generic/Dictionary__G2.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_GENERIC_KEYVALUEPAIR__G2
#include "NotNetSystem/System/Collections/Generic/KeyValuePair__G2.h"
#endif

#ifndef CN_NO_SYSTEM_XML_XMLNODETYPE
#include "NotNetSystem/System/Xml/XmlNodeType.h"
#endif

#ifndef CN_NO_SYSTEM_DIAGNOSTICS_DEBUG
#include "NotNetSystem/System/Diagnostics/Debug.h"
#endif

#ifndef CN_NO_SYSTEM_DIAGNOSTICS_TRACE
#include "NotNetSystem/System/Diagnostics/Trace.h"
#endif

#ifndef CN_NO_SYSTEM_GLOBALIZATION_CULTUREINFO
#include "NotNetSystem/System/Globalization/CultureInfo.h"
#endif

#ifndef CN_NO_SYSTEM_PREDICATE__G1
#include "NotNetSystem/System/Predicate__G1.h"
#endif

#ifndef CN_NO_SYSTEM_NOTSUPPORTEDEXCEPTION
#include "NotNetSystem/System/NotSupportedException.h"
#endif

#ifndef CN_NO_SYSTEM_NULLABLE__G1
#include "NotNetSystem/System/Nullable__G1.h"
#endif

#ifndef CN_NO_SYSTEM_THREADING_INTERLOCKED
#include "NotNetSystem/System/Threading/Interlocked.h"
#endif

#ifndef CN_NO_SYSTEM_URI
#include "NotNetSystem/System/Uri.h"
#endif

#ifndef CN_NO_SYSTEM_GUID
#include "NotNetSystem/System/Guid.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_ICOMPARER
#include "NotNetSystem/System/Collections/IComparer.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_IHASHCODEPROVIDER
#include "NotNetSystem/System/Collections/IHashCodeProvider.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_BITARRAY
#include "NotNetSystem/System/Collections/BitArray.h"
#endif

#ifndef CN_NO_SYSTEM_COLLECTIONS_COMPARER
#include "NotNetSystem/System/Collections/Comparer.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_SERIALIZATION_SERIALIZATIONINFO
#include "NotNetSystem/System/Runtime/Serialization/SerializationInfo.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_SERIALIZATION_SERIALIZATIONENTRY
#include "NotNetSystem/System/Runtime/Serialization/SerializationEntry.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_SERIALIZATION_SERIALIZATIONINFOENUMERATOR
#include "NotNetSystem/System/Runtime/Serialization/SerializationInfoEnumerator.h"
#endif

#ifndef CN_NO_SYSTEM_RUNTIME_SERIALIZATION_FORMATTERCONVERTER
#include "NotNetSystem/System/Runtime/Serialization/FormatterConverter.h"
#endif

#ifndef CN_NO_SYSTEM_IO_DIRECTORYINFO
#include "NotNetSystem/System/IO/DirectoryInfo.h"
#endif

#ifndef CN_NO_SYSTEM_IO_DIRECTORY
#include "NotNetSystem/System/IO/Directory.h"
#endif

#ifndef CN_NO_SYSTEM_IO_FILE
#include "NotNetSystem/System/IO/File.h"
#endif

#ifndef CN_NO_SYSTEM_IO_FILEINFO
#include "NotNetSystem/System/IO/FileInfo.h"
#endif

#ifndef CN_NO_SYSTEM_IO_FILESYSTEMINFO
#include "NotNetSystem/System/IO/FileSystemInfo.h"
#endif

#ifndef CN_NO_SYSTEM_IO_STREAMWRITER
#include "NotNetSystem/System/IO/StreamWriter.h"
#endif

#ifndef CN_NO_SYSTEM_IO_BINARYREADER
#include "NotNetSystem/System/IO/BinaryReader.h"
#endif

#ifndef CN_NO_SYSTEM_IO_BINARYWRITER
#include "NotNetSystem/System/IO/BinaryWriter.h"
#endif

#ifndef CN_NO_SYSTEM_IO_MEMORYSTREAM
#include "NotNetSystem/System/IO/MemoryStream.h"
#endif

#ifndef CN_NO_SYSTEM_REFLECTION_BINDINGFLAGS
#include "NotNetSystem/System/Reflection/BindingFlags.h"
#endif

#ifndef CN_NO_SYSTEM_REFLECTION_METHODBASE
#include "NotNetSystem/System/Reflection/MethodBase.h"
#endif

#ifndef CN_NO_SYSTEM_REFLECTION_METHODINFO
#include "NotNetSystem/System/Reflection/MethodInfo.h"
#endif

#ifndef CN_NO_SYSTEM_NET_VARIOUS
#include "NotNetSystem/System/Net/Various.h"
#endif


#endif

