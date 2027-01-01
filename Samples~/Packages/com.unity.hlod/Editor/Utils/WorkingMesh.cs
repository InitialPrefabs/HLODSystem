using System;
using System.Linq;
using System.Text;
using Evergine.Bindings.MeshOptimizer;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unity.HLODSystem.Utils
{
    public static class MeshExtensions
    {
        public static WorkingMesh ToWorkingMesh(this Mesh mesh, Allocator allocator)
        {
            var bindposes = mesh.bindposes;
            WorkingMesh wm = new WorkingMesh(allocator, mesh.vertexCount, mesh.triangles.Length, mesh.subMeshCount, bindposes.Length);
            mesh.ApplyToWorkingMesh(ref wm, bindposes);

            return wm;
        }

        // Taking bindposes optional parameter is ugly, but saves an additional array allocation if it was already
        // accessed to get the length
        public static void ApplyToWorkingMesh(this Mesh mesh, ref WorkingMesh wm, Matrix4x4[] bindposes = null)
        {
            wm.indexFormat = mesh.indexFormat;
            wm.vertices = mesh.vertices;
            wm.normals = mesh.normals;
            wm.tangents = mesh.tangents;
            wm.uv = mesh.uv;
            wm.uv2 = mesh.uv2;
            wm.uv3 = mesh.uv3;
            wm.uv4 = mesh.uv4;
            wm.colors = mesh.colors;
            wm.boneWeights = mesh.boneWeights;
            wm.bindposes = bindposes ?? mesh.bindposes;
            wm.subMeshCount = mesh.subMeshCount;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                wm.SetTriangles(mesh.GetTriangles(i), i);
            }
            wm.name = mesh.name;
            wm.bounds = mesh.bounds;
        }
    }

    public class WorkingMesh : IDisposable
    {
        private NativeArray<int> m_detector = new NativeArray<int>(1, Allocator.Persistent);
        private static readonly Channel[] VertexChannels =
        {
            Channel.Vertices,
            Channel.Normals,
            Channel.Tangents,
            Channel.UV,
            Channel.UV2,
            Channel.UV3,
            Channel.UV4,
            Channel.Colors,
            Channel.BoneWeights
        };

        public enum Channel
        {
            Vertices,
            Normals,
            Tangents,
            UV,
            UV2,
            UV3,
            UV4,
            Colors,
            BoneWeights,
            Bindposes,
            Triangles,
            SubmeshOffset
        }

        const int k_MaxNameSize = 128;

        public Vector3[] vertices
        {
            get
            {
                return m_Vertices.Slice(0, vertexCount).ToArray();
            }
            set
            {
                vertexCount = value.Length;
                m_Vertices.Slice(0, vertexCount).CopyFrom(value);
            }
        }
        NativeArray<Vector3> m_Vertices;

        public int vertexCount
        {
            get { return m_Counts[(int)Channel.Vertices]; }
            private set { m_Counts[(int)Channel.Vertices] = value; }
        }

        public int[] triangles
        {
            get { return m_Triangles.Slice(0, trianglesCount).ToArray(); }
            set
            {
                subMeshCount = 1;
                trianglesCount = value.Length;
                SetTriangles(value, 0);
            }
        }
        NativeArray<int> m_Triangles;

        int trianglesCount
        {
            get { return m_Counts[(int)Channel.Triangles]; }
            set { m_Counts[(int)Channel.Triangles] = value; }
        }

        public Vector3[] normals
        {
            get { return m_Normals.Slice(0, normalsCount).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    normalsCount = 0;
                }
                else
                {
                    normalsCount = value.Length;
                    m_Normals.Slice(0, normalsCount).CopyFrom(value);
                }
            }
        }
        NativeArray<Vector3> m_Normals;

        int normalsCount
        {
            get { return m_Counts[(int)Channel.Normals]; }
            set { m_Counts[(int)Channel.Normals] = value; }
        }

        public Vector4[] tangents
        {
            get { return m_Tangents.Slice(0, tangentsCount).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    tangentsCount = 0;
                }
                else
                {
                    tangentsCount = value.Length;
                    m_Tangents.Slice(0, tangentsCount).CopyFrom(value);
                }
            }
        }
        NativeArray<Vector4> m_Tangents;

        int tangentsCount
        {
            get { return m_Counts[(int)Channel.Tangents]; }
            set { m_Counts[(int)Channel.Tangents] = value; }
        }

        public Vector2[] uv
        {
            get { return m_UV.Slice(0, uvCount).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    uvCount = 0;
                }
                else
                {
                    uvCount = value.Length;
                    m_UV.Slice(0, uvCount).CopyFrom(value);
                }
            }
        }
        NativeArray<Vector2> m_UV;

        int uvCount
        {
            get { return m_Counts[(int)Channel.UV]; }
            set { m_Counts[(int)Channel.UV] = value; }
        }

        public Vector2[] uv2
        {
            get { return m_UV2.Slice(0, uv2Count).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    uv2Count = 0;
                }
                else
                {
                    uv2Count = value.Length;
                    m_UV2.Slice(0, uv2Count).CopyFrom(value);
                }
            }
        }
        NativeArray<Vector2> m_UV2;

        int uv2Count
        {
            get { return m_Counts[(int)Channel.UV2]; }
            set { m_Counts[(int)Channel.UV2] = value; }
        }

        public Vector2[] uv3
        {
            get { return m_UV3.Slice(0, uv3Count).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    uv3Count = 0;
                }
                else
                {
                    uv3Count = value.Length;
                    m_UV3.Slice(0, uv3Count).CopyFrom(value);
                }
            }
        }
        NativeArray<Vector2> m_UV3;

        int uv3Count
        {
            get { return m_Counts[(int)Channel.UV3]; }
            set { m_Counts[(int)Channel.UV3] = value; }
        }

        public Vector2[] uv4
        {
            get { return m_UV4.Slice(0, uv4Count).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    uv4Count = 0;
                }
                else
                {
                    uv4Count = value.Length;
                    m_UV4.Slice(0, uv4Count).CopyFrom(value);
                }
            }
        }
        NativeArray<Vector2> m_UV4;

        int uv4Count
        {
            get { return m_Counts[(int)Channel.UV4]; }
            set { m_Counts[(int)Channel.UV4] = value; }
        }

        public Color[] colors
        {
            get { return m_Colors.Slice(0, colorsCount).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    colorsCount = 0;
                }
                else
                {
                    colorsCount = value.Length;
                    m_Colors.Slice(0, colorsCount).CopyFrom(value);
                }
            }
        }
        NativeArray<Color> m_Colors;

        int colorsCount
        {
            get { return m_Counts[(int)Channel.Colors]; }
            set { m_Counts[(int)Channel.Colors] = value; }
        }

        public Color32[] colors32
        {
            get { return colors != null ? colors.Select(c => (Color32)c).ToArray() : null; }
            set { colors = value != null ? value.Select(c => (Color)c).ToArray() : null; }
        }

        public BoneWeight[] boneWeights
        {
            get { return m_BoneWeights.Slice(0, boneWeightsCount).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    boneWeightsCount = 0;
                }
                else
                {
                    boneWeightsCount = value.Length;
                    m_BoneWeights.Slice(0, boneWeightsCount).CopyFrom(value);
                }
            }
        }
        NativeArray<BoneWeight> m_BoneWeights;

        int boneWeightsCount
        {
            get { return m_Counts[(int)Channel.BoneWeights]; }
            set { m_Counts[(int)Channel.BoneWeights] = value; }
        }

        public Matrix4x4[] bindposes
        {
            get { return m_Bindposes.Slice(0, bindposesCount).ToArray(); }
            set
            {
                if (value == null || value.Length == 0)
                {
                    bindposesCount = 0;
                }
                else
                {
                    bindposesCount = value.Length;
                    m_Bindposes.Slice(0, bindposesCount).CopyFrom(value);
                }
            }
        }
        NativeArray<Matrix4x4> m_Bindposes;

        int bindposesCount
        {
            get { return m_Counts[(int)Channel.Bindposes]; }
            set { m_Counts[(int)Channel.Bindposes] = value; }
        }

        public int subMeshCount
        {
            get { return submeshOffsetCount; }
            set
            {
                if (submeshOffsetCount == value)
                    return;

                int previousCount = submeshOffsetCount;
                submeshOffsetCount = value;
                for (int i = previousCount; i < submeshOffsetCount; i++)
                {
                    // Initialize these offsets to be invalid, so we don't use stale values
                    m_SubmeshOffset[i] = -1;
                }
            }
        }
        NativeArray<int> m_SubmeshOffset;

        int submeshOffsetCount
        {
            get { return m_Counts[(int)Channel.SubmeshOffset]; }
            set { m_Counts[(int)Channel.SubmeshOffset] = value; }
        }

        public string name
        {
            get { return Encoding.UTF8.GetString(m_Name.ToArray()); }
            set
            {
                if (value == null)
                    value = string.Empty;

                byte[] bytes = Encoding.UTF8.GetBytes(value);
                int length = Mathf.Min(bytes.Length, k_MaxNameSize);
                m_Name.Slice(0, length).CopyFrom(bytes);
            }
        }
        NativeArray<byte> m_Name;

        // This data does not cross the job threshold, so if it needs to be read back, then it will need to be
        // in a NativeArray or some other type of NativeContainer
        public IndexFormat indexFormat { get; set; }
        public UnityEngine.Bounds bounds { get; set; }

        NativeArray<int> m_Counts;

        // These are stubbed out for API completeness, but obviously don't do anything
        public void RecalculateBounds() { }
        public void RecalculateNormals() { }
        public void RecalculateTangents() { }

        public void SetTriangles(int[] triangles, int submesh)
        {
            if (submesh >= subMeshCount)
                subMeshCount = submesh + 1;

            int preSliceLength = m_SubmeshOffset[submesh];
            if (preSliceLength < 0)
            {
                if (submesh > 0)
                {
                    m_SubmeshOffset[submesh] = trianglesCount;
                    preSliceLength = trianglesCount;
                }
                else
                {
                    m_SubmeshOffset[submesh] = 0;
                    preSliceLength = 0;
                }
            }
            int totalCount = preSliceLength; // count prior to submesh
            totalCount += triangles.Length; // new submesh triangle count

            int postSliceOffset = 0;
            int postSliceLength = 0;
            if (submesh < subMeshCount - 2) // count of all triangles after submesh
            {
                postSliceOffset = m_SubmeshOffset[submesh + 1];
                if (postSliceOffset >= 0)
                {
                    postSliceLength = trianglesCount - postSliceOffset;
                    totalCount += postSliceLength;
                }
            }

            trianglesCount = totalCount;

            // Shift other following triangles up/down
            if (postSliceOffset > 0)
            {
                int offset = preSliceLength + triangles.Length;
                m_SubmeshOffset[submesh + 1] = offset;
                NativeSlice<int> sourceSlice = new NativeSlice<int>(m_Triangles, postSliceOffset, postSliceLength);
                NativeSlice<int> destSlice = new NativeSlice<int>(m_Triangles, offset, postSliceLength);
                destSlice.CopyFrom(sourceSlice);
            }

            m_Triangles.Slice(preSliceLength, triangles.Length).CopyFrom(triangles);
        }

        public int[] GetTriangles(int submesh)
        {
            if (submesh < m_SubmeshOffset.Length)
            {
                int start = 0;
                int stop = 0;
                GetTriangleRange(submesh, out start, out stop);
                int length = stop - start;

                NativeSlice<int> slice = new NativeSlice<int>(m_Triangles, start, length);
                return slice.ToArray();
            }

            return new int[0];
        }

        void GetTriangleRange(int submesh, out int start, out int stop)
        {
            if (submesh < m_SubmeshOffset.Length)
            {
                start = m_SubmeshOffset[submesh];
                stop = trianglesCount;
                if (submesh < m_SubmeshOffset.Length - 1)
                    stop = m_SubmeshOffset[submesh + 1];

                return;
            }

            start = -1;
            stop = -1;
            return;
        }

        public WorkingMesh(Allocator allocator, int maxVertices, int maxTriangles, int maxSubmeshes, int maxBindposes)
        {
            m_Counts = new NativeArray<int>(Enum.GetValues(typeof(Channel)).Length, allocator);
            m_Vertices = new NativeArray<Vector3>(maxVertices, allocator);
            m_Normals = new NativeArray<Vector3>(maxVertices, allocator);
            m_Tangents = new NativeArray<Vector4>(maxVertices, allocator);
            m_UV = new NativeArray<Vector2>(maxVertices, allocator);
            m_UV2 = new NativeArray<Vector2>(maxVertices, allocator);
            m_UV3 = new NativeArray<Vector2>(maxVertices, allocator);
            m_UV4 = new NativeArray<Vector2>(maxVertices, allocator);
            m_Colors = new NativeArray<Color>(maxVertices, allocator);
            m_BoneWeights = new NativeArray<BoneWeight>(maxVertices, allocator);
            m_Bindposes = new NativeArray<Matrix4x4>(maxBindposes, allocator);
            m_Name = new NativeArray<byte>(k_MaxNameSize, allocator);
            m_SubmeshOffset = new NativeArray<int>(maxSubmeshes, allocator);
            for (var i = 0; i < m_SubmeshOffset.Length; i++)
            {
                m_SubmeshOffset[i] = -1;
            }
            m_Triangles = new NativeArray<int>(maxTriangles, allocator);
        }

        public void Dispose()
        {
            if (m_Counts.IsCreated)
                m_Counts.Dispose();

            if (m_Vertices.IsCreated)
                m_Vertices.Dispose();

            if (m_Normals.IsCreated)
                m_Normals.Dispose();

            if (m_Tangents.IsCreated)
                m_Tangents.Dispose();

            if (m_UV.IsCreated)
                m_UV.Dispose();

            if (m_UV2.IsCreated)
                m_UV2.Dispose();

            if (m_UV3.IsCreated)
                m_UV3.Dispose();

            if (m_UV4.IsCreated)
                m_UV4.Dispose();

            if (m_Colors.IsCreated)
                m_Colors.Dispose();

            if (m_BoneWeights.IsCreated)
                m_BoneWeights.Dispose();

            if (m_Bindposes.IsCreated)
                m_Bindposes.Dispose();

            if (m_Name.IsCreated)
                m_Name.Dispose();

            if (m_SubmeshOffset.IsCreated)
                m_SubmeshOffset.Dispose();

            if (m_Triangles.IsCreated)
                m_Triangles.Dispose();

            m_detector.Dispose();
        }

        public Mesh ToMesh()
        {
            Mesh mesh = new Mesh();
            ApplyToMesh(mesh);
            return mesh;
        }

        unsafe int BuildStreams(Stream* streams)
        {
            int count = 0;

            void Add(void* data, int size)
            {
                if (data == null)
                    return;

                streams[count++] = new Stream
                {
                    Data = data,
                    Size = (nuint)(vertexCount * size),
                    Stride = (nuint)size
                };
            }

            Add(m_Vertices.GetUnsafePtr(), UnsafeUtility.SizeOf<Vector3>());

            if (normalsCount > 0)
            {
                Add(m_Normals.GetUnsafePtr(), UnsafeUtility.SizeOf<Vector3>());
            }

            if (tangentsCount > 0)
            {
                Add(m_Tangents.GetUnsafePtr(), UnsafeUtility.SizeOf<Vector4>());
            }

            if (uvCount > 0)
            {
                Add(m_UV.GetUnsafePtr(), UnsafeUtility.SizeOf<Vector2>());
            }

            if (uv2Count > 0)
            {
                Add(m_UV2.GetUnsafePtr(), UnsafeUtility.SizeOf<Vector2>());
            }

            if (uv3Count > 0)
            {
                Add(m_UV3.GetUnsafePtr(), UnsafeUtility.SizeOf<Vector2>());
            }

            if (uv4Count > 0)
            {
                Add(m_UV4.GetUnsafePtr(), UnsafeUtility.SizeOf<Vector2>());
            }

            if (colorsCount > 0)
            {
                Add(m_Colors.GetUnsafePtr(), UnsafeUtility.SizeOf<Color>());
            }

            if (boneWeightsCount > 0)
            {
                Add(m_BoneWeights.GetUnsafePtr(), UnsafeUtility.SizeOf<BoneWeight>());
            }
            return count;
        }

        unsafe void RemapChannel_OLD<T>(NativeArray<T> channel, int channelCount, uint* remap, int uniqueCount) where T : unmanaged
        {
            if (channelCount > 0)
            {
                NativeArray<T> compacted = new NativeArray<T>(
                    uniqueCount,
                    Allocator.Temp,
                    NativeArrayOptions.UninitializedMemory
                );

                try
                {
                    MeshOptimizer.RemapVertexBuffer(
                        compacted.GetUnsafePtr(),
                        channel.GetUnsafeReadOnlyPtr(),
                        (nuint)channelCount,
                        (nuint)UnsafeUtility.SizeOf<T>(),
                        remap
                    );

                    channel.Slice(0, uniqueCount).CopyFrom(compacted);
                }
                finally
                {
                    compacted.Dispose();
                }
            }
        }

        private unsafe void OptimizeVertexCache()
        {
            using NativeArray<int> optimizedIndices = new NativeArray<int>(trianglesCount, Allocator.Temp);
            for (int submesh = 0; submesh < subMeshCount; submesh++)
            {
                GetTriangleRange(submesh, out int start, out int stop);
                int count = stop - start;
                if (count > 0)
                {
                    MeshOptimizer.OptimizeVertexCache(
                        (uint*)optimizedIndices.GetUnsafePtr() + start,
                        (uint*)m_Triangles.GetUnsafeReadOnlyPtr() + start,
                        (nuint)count,
                        (nuint)vertexCount
                    );
                }
            }
            m_Triangles.Slice(0, trianglesCount).CopyFrom(optimizedIndices);
        }

        private unsafe void OptimizeOverDraw(float threshold = 1.05f)
        {
            for (int submesh = 0; submesh < subMeshCount; submesh++)
            {
                GetTriangleRange(submesh, out int start, out int stop);
                int count = stop - start;
                if (count > 0)
                {
                    uint* head = (uint*)m_Triangles.GetUnsafePtr() + start;
                    MeshOptimizer.OptimizeOverdraw(
                        head,
                        head,
                        (nuint)count,
                        (float*)m_Vertices.GetUnsafePtr(),
                        (nuint)vertexCount,
                        (nuint)UnsafeUtility.SizeOf<Vector3>(),
                        threshold);
                }
            }
        }

        private (int flags, int validChannelCount) ScanVertexLayout()
        {
            var flags = 0;
            var channelCount = 0;
            foreach (Channel channel in VertexChannels)
            {
                if (m_Counts[(int)channel] > 0)
                {
                    Debug.Log($"Successfully counted for: {channel} because of count: {m_Counts[(int)channel]}");
                    flags |= 1 << (int)channel;
                    channelCount++;
                }
            }
            return (flags, channelCount);
        }

        private unsafe bool TryBuildStream(ref Span<Stream> streams, ref Span<Channel> channels, (int flags, int validChannelCount) layoutInfo)
        {
            int it = 0;
            foreach (Channel channel in VertexChannels)
            {
                int ch = (int)channel;
                if ((layoutInfo.flags & (1 << ch)) > 0)
                {
                    nuint size = (nuint)m_Counts[ch];
                    channels[it] = channel;
                    streams[it] = channel switch
                    {
                        Channel.Vertices => new Stream
                        {
                            Data = m_Vertices.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Vector3>()
                        },
                        Channel.Normals => new Stream
                        {
                            Data = m_Normals.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Vector3>()
                        },
                        Channel.Tangents => new Stream
                        {
                            Data = m_Tangents.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Vector4>()
                        },
                        Channel.UV => new Stream
                        {
                            Data = m_UV.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Vector2>()
                        },
                        Channel.UV2 => new Stream
                        {
                            Data = m_UV2.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Vector2>()
                        },
                        Channel.UV3 => new Stream
                        {
                            Data = m_UV3.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Vector2>()
                        },
                        Channel.UV4 => new Stream
                        {
                            Data = m_UV4.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Vector2>()
                        },
                        Channel.Colors => new Stream
                        {
                            Data = m_Colors.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<Color>()
                        },
                        Channel.BoneWeights => new Stream
                        {
                            Data = m_BoneWeights.GetUnsafePtr(),
                            Size = size,
                            Stride = (nuint)UnsafeUtility.SizeOf<BoneWeight>()
                        },
                        _ => throw new InvalidOperationException($"The Channel: {channel} is not part of the vertex stream!")
                    };
                    it++;
                }
            }
            return it == layoutInfo.validChannelCount;
        }

        private unsafe void OptimizeVertices()
        {
            if (vertexCount == 0 || trianglesCount == 0)
            {
                UnityEngine.Debug.LogError("There is no valid mesh to optimize.");
                return;
            }

            if (trianglesCount % 3 != 0)
            {
                throw new InvalidOperationException("Triangle index count must be divisible by 3.");
            }

            // Validate populated channels.
            if ((normalsCount != 0 && normalsCount != vertexCount) ||
                (tangentsCount != 0 && tangentsCount != vertexCount) ||
                (uvCount != 0 && uvCount != vertexCount) ||
                (uv2Count != 0 && uv2Count != vertexCount) ||
                (uv3Count != 0 && uv3Count != vertexCount) ||
                (uv4Count != 0 && uv4Count != vertexCount) ||
                (colorsCount != 0 && colorsCount != vertexCount) ||
                (boneWeightsCount != 0 && boneWeightsCount != vertexCount))
            {
                throw new InvalidOperationException("Vertex channel count mismatch.");
            }

            int originalVertexCount = vertexCount;
            NativeArray<uint> remap = new NativeArray<uint>(originalVertexCount, Allocator.Temp);

            // Up to 9 streams in this WorkingMesh.
            Stream* streams = stackalloc Stream[16];
            int streamCount = BuildStreams(streams);

            // Generate remap using every populated vertex attribute.
            nuint uniqueCount = MeshOptimizer.GenerateVertexRemapMulti(
                (uint*)remap.GetUnsafePtr(),
                (uint*)m_Triangles.GetUnsafeReadOnlyPtr(),
                (nuint)trianglesCount,
                (nuint)originalVertexCount,
                streams,
                (nuint)streamCount
            );

            int newCount = (int)uniqueCount;

            // Remap all vertex channels.
            RemapChannel_OLD(m_Vertices, vertexCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_Normals, normalsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_Tangents, tangentsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV, uvCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV2, uv2Count, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV3, uv3Count, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV4, uv4Count, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_Colors, colorsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_BoneWeights, boneWeightsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);

            // Remap combined index buffer.
            NativeArray<uint> newIndices = new NativeArray<uint>(trianglesCount, Allocator.Temp);

            MeshOptimizer.RemapIndexBuffer(
                (uint*)newIndices.GetUnsafePtr(),
                (uint*)m_Triangles.GetUnsafeReadOnlyPtr(),
                (nuint)trianglesCount,
                (uint*)remap.GetUnsafeReadOnlyPtr()
            );

            for (int i = 0; i < trianglesCount; i++)
            {
                m_Triangles[i] = (int)newIndices[i];
            }

            // Update populated channel counts.
            vertexCount = newCount;

            if (normalsCount > 0) { normalsCount = newCount; }
            if (tangentsCount > 0) { tangentsCount = newCount; }
            if (uvCount > 0) { uvCount = newCount; }
            if (uv2Count > 0) { uv2Count = newCount; }
            if (uv3Count > 0) { uv3Count = newCount; }
            if (uv4Count > 0) { uv4Count = newCount; }
            if (colorsCount > 0) { colorsCount = newCount; }
            if (boneWeightsCount > 0) { boneWeightsCount = newCount; }

            newIndices.Dispose();
            remap.Dispose();
        }

        private unsafe void OptimizeVertexFetch()
        {
            NativeArray<uint> remap = new NativeArray<uint>(vertexCount, Allocator.Temp);
            nuint uniqueCount = MeshOptimizer.OptimizeVertexFetchRemap(
                (uint*)remap.GetUnsafePtr(),
                (uint*)m_Triangles.GetUnsafeReadOnlyPtr(),
                (nuint)trianglesCount,
                (nuint)vertexCount
            );

            int newCount = (int)uniqueCount;
            RemapChannel_OLD(m_Vertices, vertexCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_Normals, normalsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_Tangents, tangentsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV, uvCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV2, uv2Count, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV3, uv3Count, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_UV4, uv4Count, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_Colors, colorsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);
            RemapChannel_OLD(m_BoneWeights, boneWeightsCount, (uint*)remap.GetUnsafeReadOnlyPtr(), newCount);

            NativeArray<uint> newIndices = new NativeArray<uint>(trianglesCount, Allocator.Temp);
            MeshOptimizer.RemapIndexBuffer(
                (uint*)newIndices.GetUnsafePtr(),
                (uint*)m_Triangles.GetUnsafeReadOnlyPtr(),
                (nuint)trianglesCount,
                (uint*)remap.GetUnsafeReadOnlyPtr()
            );

            for (int i = 0; i < trianglesCount; i++)
            {
                m_Triangles[i] = (int)newIndices[i];
            }
            vertexCount = newCount;
            if (normalsCount > 0) { normalsCount = newCount; }
            if (tangentsCount > 0) { tangentsCount = newCount; }
            if (uvCount > 0) { uvCount = newCount; }
            if (uv2Count > 0) { uv2Count = newCount; }
            if (uv3Count > 0) { uv3Count = newCount; }
            if (uv4Count > 0) { uv4Count = newCount; }
            if (colorsCount > 0) { colorsCount = newCount; }
            if (boneWeightsCount > 0) { boneWeightsCount = newCount; }
            newIndices.Dispose();
            remap.Dispose();
        }

        private unsafe void QuantizeVertices(int mantissa = 16)
        {
            for (int i = 0; i < vertexCount; i++)
            {
                Vector3 position = m_Vertices[i];
                position.x = MeshOptimizer.QuantizeFloat(position.x, mantissa);
                position.y = MeshOptimizer.QuantizeFloat(position.y, mantissa);
                position.z = MeshOptimizer.QuantizeFloat(position.z, mantissa);
            }
        }

        private unsafe static void RemapChannel<T>(NativeArray<T> source, NativeArray<uint> remap, nuint uniqueVertexCount, nuint originalVertexCount) where T : unmanaged
        {
            using NativeArray<T> temp = new NativeArray<T>((int)uniqueVertexCount, Allocator.Temp);
            MeshOptimizer.RemapVertexBuffer(temp.GetUnsafePtr(), source.GetUnsafePtr(), originalVertexCount, (nuint)UnsafeUtility.SizeOf<T>(), remap.GetTypePointer());
            source.Slice(0, (int)uniqueVertexCount).CopyFrom(temp);
        }

        private void RemapChannels(ReadOnlySpan<Channel> validChannels, NativeArray<uint> remap, nuint uniqueVertexCount)
        {
            // Since there are multiple channels, have to remap all of them
            foreach (Channel channel in validChannels)
            {
                switch (channel)
                {
                    case Channel.Vertices:
                        RemapChannel(m_Vertices, remap, uniqueVertexCount, (nuint)vertexCount);
                        vertexCount = (int)uniqueVertexCount;
                        break;
                    case Channel.Normals:
                        RemapChannel(m_Normals, remap, uniqueVertexCount, (nuint)normalsCount);
                        normalsCount = (int)uniqueVertexCount;
                        break;
                    case Channel.Tangents:
                        RemapChannel(m_Tangents, remap, uniqueVertexCount, (nuint)tangentsCount);
                        break;
                    case Channel.UV:
                        RemapChannel(m_UV, remap, uniqueVertexCount, (nuint)uvCount);
                        break;
                    case Channel.UV2:
                        RemapChannel(m_UV2, remap, uniqueVertexCount, (nuint)uv2Count);
                        break;
                    case Channel.UV3:
                        RemapChannel(m_UV3, remap, uniqueVertexCount, (nuint)uv3Count);
                        break;
                    case Channel.UV4:
                        RemapChannel(m_UV4, remap, uniqueVertexCount, (nuint)uv4Count);
                        break;
                    case Channel.Colors:
                        RemapChannel(m_Colors, remap, uniqueVertexCount, (nuint)colorsCount);
                        break;
                    case Channel.BoneWeights:
                        RemapChannel(m_BoneWeights, remap, uniqueVertexCount, (nuint)boneWeightsCount);
                        break;
                }
            }
        }

        public unsafe void OptimizeMesh()
        {
            var layoutInfo = ScanVertexLayout();
            Span<Stream> streams = stackalloc Stream[VertexChannels.Length];
            Span<Channel> channels = stackalloc Channel[VertexChannels.Length];
            if (TryBuildStream(ref streams, ref channels, layoutInfo))
            {
                // Since the vertex stream is built, I can pass this to mesh optimizer and then reapply the counts.
                int originalVertexCount = vertexCount;
                using NativeArray<uint> remap = new NativeArray<uint>(originalVertexCount, Allocator.Temp);
                fixed (Stream* streamsPtr = streams)
                {
                    nuint uniqueVertexCount = MeshOptimizer.GenerateVertexRemapMulti(
                        remap.GetTypePointer(),
                        (uint*)m_Triangles.GetUnsafeReadOnlyPtr(),
                        (nuint)trianglesCount,
                        (nuint)originalVertexCount,
                        streamsPtr,
                        (nuint)layoutInfo.validChannelCount);

                    // TODO: Only remap the index and vertex buffers if the uniqueVertexCount < originalVertexCount?
                    using NativeArray<uint> newIndices = new NativeArray<uint>(trianglesCount, Allocator.Temp);
                    MeshOptimizer.RemapIndexBuffer(
                        (uint*)newIndices.GetUnsafePtr(),
                        (uint*)m_Triangles.GetUnsafeReadOnlyPtr(),
                        (nuint)trianglesCount,
                        (uint*)remap.GetUnsafeReadOnlyPtr()
                    );

                    RemapChannels(channels, remap, uniqueVertexCount);

                    // Perform vertex cache optimizations per submesh
                    OptimizeVertexCache();
                    OptimizeOverDraw();
                }
            }
        }

        public void ApplyToMesh(Mesh mesh)
        {
            mesh.indexFormat = indexFormat;
            if (vertices.Length > 65535)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = uv;
            mesh.uv2 = uv2;
            mesh.uv3 = uv3;
            mesh.uv4 = uv4;
            mesh.colors = colors;
            mesh.boneWeights = boneWeights;
            mesh.bindposes = bindposes;
            mesh.subMeshCount = subMeshCount;
            for (int i = 0; i < subMeshCount; i++)
            {
                mesh.SetTriangles(GetTriangles(i), i);
            }
            mesh.name = name;
            mesh.bounds = bounds;

            mesh.RecalculateBounds();
        }
    }
}
