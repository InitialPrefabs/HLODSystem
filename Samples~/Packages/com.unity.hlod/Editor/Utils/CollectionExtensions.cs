using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.HLODSystem.Utils
{
    public static class CollectionExtensions
    {
        public static unsafe T* GetTypePointer<T>(this NativeArray<T> collection) where T : unmanaged
        {
            return (T*)collection.GetUnsafePtr();
        }
    }
}