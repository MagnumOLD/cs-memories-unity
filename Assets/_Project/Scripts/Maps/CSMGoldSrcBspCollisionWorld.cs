using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CounterStrikeMemories.Maps
{
    /// <summary>
    /// Source-hash-bound GoldSrc clipnode collision queries for the local de_dust2 map.
    /// Trace inputs are player-hull center positions, not the character's feet/root.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CSMGoldSrcBspCollisionWorld : MonoBehaviour
    {
        private const int FormatVersion = 1;
        private const int SolidContents = -2;
        private const int EmptyContents = -1;
        private const float GoldSrcDistanceEpsilon = 0.03125f;
        private const float GoldSrcUnitsToMeters = 0.0254f;
        private const int MaximumPlaneCount = 65536;
        private const int MaximumClipNodeCount = 65536;
        private const int MaximumCollisionModelCount = 64;
        private const int MaximumRecursionDepth = 256;
        private const string ExpectedSourceSha256 =
            "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286";

        [SerializeField] private TextAsset collisionData;

        private PlaneRecord[] planes;
        private ClipNodeRecord[] clipNodes;
        private CollisionModelRecord[] collisionModels;
        private bool[] collisionModelEnabled;
        private readonly Dictionary<int, Bounds> entityLocalBounds = new Dictionary<int, Bounds>();

        public bool IsInitialized { get; private set; }
        public string InitializationError { get; private set; }

        [Serializable]
        private struct PlaneRecord
        {
            public Vector3 normal;
            public float distance;
        }

        private struct ClipNodeRecord
        {
            public int planeIndex;
            public int frontChild;
            public int backChild;
        }

        private struct CollisionModelRecord
        {
            public int modelIndex;
            public int standingRoot;
            public int crouchedRoot;
            public int entityIndex;
            public int flags;
        }

        public struct TraceResult
        {
            public float Fraction;
            public Vector3 EndPosition;
            public Vector3 PlaneNormal;
            public float PlaneDistance;
            public bool AllSolid;
            public bool StartSolid;
            public bool InOpen;
            public bool InWater;
            public int HitModelIndex;
        }

        public bool Configure(TextAsset data)
        {
            collisionData = data;
            IsInitialized = false;
            InitializationError = null;
            entityLocalBounds.Clear();
            return Initialize();
        }

        public bool Initialize()
        {
            if (IsInitialized)
                return true;

            if (collisionData == null)
                return FailInitialization("Collision data TextAsset is not assigned.");

            try
            {
                using (MemoryStream stream = new MemoryStream(collisionData.bytes, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    byte[] magic = reader.ReadBytes(8);
                    if (magic.Length != 8 || Encoding.ASCII.GetString(magic) != "CSMDHUL1")
                        return FailInitialization("Collision data magic does not match CSMDHUL1.");

                    int version = reader.ReadInt32();
                    if (version != FormatVersion)
                        return FailInitialization("Unsupported collision data version: " + version);

                    byte[] sourceHash = reader.ReadBytes(32);
                    string sourceSha256 = BitConverter.ToString(sourceHash).Replace("-", "").ToLowerInvariant();
                    if (sourceHash.Length != 32 || sourceSha256 != ExpectedSourceSha256)
                        return FailInitialization("Collision data does not match the approved de_dust2 BSP SHA-256.");

                    int planeCount = reader.ReadInt32();
                    int clipNodeCount = reader.ReadInt32();
                    int collisionModelCount = reader.ReadInt32();
                    if (planeCount <= 0 || planeCount > MaximumPlaneCount ||
                        clipNodeCount <= 0 || clipNodeCount > MaximumClipNodeCount ||
                        collisionModelCount <= 0 || collisionModelCount > MaximumCollisionModelCount)
                    {
                        return FailInitialization("Collision data contains invalid record counts.");
                    }

                    planes = new PlaneRecord[planeCount];
                    for (int i = 0; i < planeCount; i++)
                    {
                        Vector3 normal = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        float distance = reader.ReadSingle();
                        if (!IsFinite(normal.x) || !IsFinite(normal.y) || !IsFinite(normal.z) ||
                            !IsFinite(distance) || normal.sqrMagnitude < 0.000001f)
                        {
                            return FailInitialization("Collision plane " + i + " is invalid.");
                        }

                        planes[i] = new PlaneRecord { normal = normal, distance = distance };
                    }

                    clipNodes = new ClipNodeRecord[clipNodeCount];
                    for (int i = 0; i < clipNodeCount; i++)
                    {
                        int planeIndex = reader.ReadInt32();
                        int frontChild = reader.ReadInt32();
                        int backChild = reader.ReadInt32();
                        if (planeIndex < 0 || planeIndex >= planeCount ||
                            !IsValidChild(frontChild, clipNodeCount) ||
                            !IsValidChild(backChild, clipNodeCount))
                        {
                            return FailInitialization("Collision clipnode " + i + " contains an invalid reference.");
                        }

                        clipNodes[i] = new ClipNodeRecord
                        {
                            planeIndex = planeIndex,
                            frontChild = frontChild,
                            backChild = backChild
                        };
                    }

                    collisionModels = new CollisionModelRecord[collisionModelCount];
                    collisionModelEnabled = new bool[collisionModelCount];
                    bool hasWorldModel = false;
                    for (int i = 0; i < collisionModelCount; i++)
                    {
                        CollisionModelRecord model = new CollisionModelRecord
                        {
                            modelIndex = reader.ReadInt32(),
                            standingRoot = reader.ReadInt32(),
                            crouchedRoot = reader.ReadInt32(),
                            entityIndex = reader.ReadInt32(),
                            flags = reader.ReadInt32()
                        };

                        if (model.modelIndex < 0 || model.standingRoot < 0 ||
                            model.standingRoot >= clipNodeCount || model.crouchedRoot < 0 ||
                            model.crouchedRoot >= clipNodeCount)
                        {
                            return FailInitialization("Collision model " + i + " has an invalid model or hull root.");
                        }

                        if (model.modelIndex == 0 && (model.flags & 1) != 0)
                            hasWorldModel = true;

                        collisionModels[i] = model;
                        collisionModelEnabled[i] = true;
                    }

                    if (!hasWorldModel)
                        return FailInitialization("Collision data does not contain the world model.");

                    if (stream.Position != stream.Length)
                        return FailInitialization("Collision data contains unexpected trailing bytes.");
                }

                IsInitialized = true;
                InitializationError = null;
                RegisterSerializedBreakableBounds();
                return true;
            }
            catch (Exception exception)
            {
                return FailInitialization("Could not read collision data: " + exception.Message);
            }
        }

        private void RegisterSerializedBreakableBounds()
        {
            CSMGoldSrcBrushEntityMetadata[] entities =
                GetComponentsInChildren<CSMGoldSrcBrushEntityMetadata>(true);
            foreach (CSMGoldSrcBrushEntityMetadata entity in entities)
            {
                if (entity == null || !entity.IsTriggerOnlyBreakable ||
                    !entity.TryGetSourceBounds(out Bounds localBounds))
                    continue;

                RegisterEntityBounds(entity.EntityIndex, localBounds);
            }
        }

        public bool TryTracePlayerCenter(
            Vector3 startCenterWorld,
            Vector3 endCenterWorld,
            bool crouched,
            out TraceResult result)
        {
            result = default;
            if (!Initialize())
                return false;

            Vector3 startLocal = transform.InverseTransformPoint(startCenterWorld);
            Vector3 endLocal = transform.InverseTransformPoint(endCenterWorld);
            Vector3 startGoldSrc = UnityLocalToGoldSrc(startLocal);
            Vector3 endGoldSrc = UnityLocalToGoldSrc(endLocal);

            TraceResult combined = new TraceResult
            {
                Fraction = 1f,
                EndPosition = endCenterWorld,
                AllSolid = false,
                HitModelIndex = -1
            };

            for (int i = 0; i < collisionModels.Length; i++)
            {
                if (!collisionModelEnabled[i])
                    continue;

                CollisionModelRecord model = collisionModels[i];
                if (model.entityIndex >= 0 &&
                    entityLocalBounds.TryGetValue(model.entityIndex, out Bounds localBounds) &&
                    !SegmentIntersectsExpandedBounds(startLocal, endLocal, localBounds, crouched))
                    continue;

                int root = crouched ? model.crouchedRoot : model.standingRoot;
                TraceResult hit = TraceSingleModel(model.modelIndex, root, startGoldSrc, endGoldSrc);

                combined.StartSolid |= hit.StartSolid;
                combined.AllSolid |= hit.AllSolid;
                combined.InOpen |= hit.InOpen;
                combined.InWater |= hit.InWater;

                if (hit.Fraction < combined.Fraction)
                {
                    combined.Fraction = hit.Fraction;
                    combined.EndPosition = transform.TransformPoint(GoldSrcToUnityLocal(hit.EndPosition));
                    combined.PlaneNormal = transform.TransformDirection(GoldSrcNormalToUnity(hit.PlaneNormal)).normalized;
                    combined.PlaneDistance = hit.PlaneDistance * GoldSrcUnitsToMeters;
                    combined.HitModelIndex = model.modelIndex;
                }
                else if (hit.StartSolid && combined.HitModelIndex < 0)
                {
                    combined.HitModelIndex = model.modelIndex;
                }
            }

            result = combined;
            return true;
        }

        public bool IsPlayerCenterSolid(Vector3 centerWorld, bool crouched, out bool isSolid)
        {
            isSolid = false;
            if (!Initialize())
                return false;

            Vector3 local = transform.InverseTransformPoint(centerWorld);
            Vector3 point = UnityLocalToGoldSrc(local);
            for (int i = 0; i < collisionModels.Length; i++)
            {
                if (!collisionModelEnabled[i])
                    continue;

                CollisionModelRecord model = collisionModels[i];
                if (model.entityIndex >= 0 &&
                    entityLocalBounds.TryGetValue(model.entityIndex, out Bounds localBounds) &&
                    !ExpandedBoundsContains(localBounds, local, crouched))
                    continue;

                int root = crouched ? model.crouchedRoot : model.standingRoot;
                if (PointContents(root, point) == SolidContents)
                {
                    isSolid = true;
                    break;
                }
            }

            return true;
        }

        public bool RegisterEntityBounds(int entityIndex, Bounds localBounds)
        {
            if (!Initialize() || entityIndex < 0 ||
                !IsFinite(localBounds.center.x) || !IsFinite(localBounds.center.y) || !IsFinite(localBounds.center.z) ||
                !IsFinite(localBounds.size.x) || !IsFinite(localBounds.size.y) || !IsFinite(localBounds.size.z) ||
                localBounds.size.x < 0f || localBounds.size.y < 0f || localBounds.size.z < 0f)
                return false;

            for (int i = 0; i < collisionModels.Length; i++)
            {
                if (collisionModels[i].entityIndex != entityIndex || (collisionModels[i].flags & 1) != 0)
                    continue;

                entityLocalBounds[entityIndex] = localBounds;
                return true;
            }

            return false;
        }

        private static bool SegmentIntersectsExpandedBounds(Vector3 start, Vector3 end, Bounds bounds, bool crouched)
        {
            Bounds expanded = ExpandForPlayerHull(bounds, crouched);
            Vector3 delta = end - start;
            float distance = delta.magnitude;
            if (distance < 0.000001f)
                return expanded.Contains(start);

            return expanded.IntersectRay(new Ray(start, delta / distance), out float hitDistance) &&
                   hitDistance <= distance;
        }

        private static bool ExpandedBoundsContains(Bounds bounds, Vector3 point, bool crouched)
        {
            return ExpandForPlayerHull(bounds, crouched).Contains(point);
        }

        private static Bounds ExpandForPlayerHull(Bounds bounds, bool crouched)
        {
            float halfWidth = GoldSrcUnitsToMeters * 16f;
            float halfHeight = GoldSrcUnitsToMeters * (crouched ? 18f : 36f);
            float margin = GoldSrcUnitsToMeters;
            bounds.Expand(new Vector3(
                (halfWidth + margin) * 2f,
                (halfHeight + margin) * 2f,
                (halfWidth + margin) * 2f));
            return bounds;
        }

        public bool SetEntityCollisionEnabled(int entityIndex, bool enabled)
        {
            if (!Initialize())
                return false;

            for (int i = 0; i < collisionModels.Length; i++)
            {
                if (collisionModels[i].entityIndex != entityIndex)
                    continue;
                if ((collisionModels[i].flags & 1) != 0)
                    return false;

                collisionModelEnabled[i] = enabled;
                return true;
            }

            return false;
        }

        private TraceResult TraceSingleModel(int modelIndex, int root, Vector3 start, Vector3 end)
        {
            TraceResult trace = new TraceResult
            {
                Fraction = 1f,
                EndPosition = end,
                AllSolid = true,
                HitModelIndex = modelIndex
            };

            RecursiveHullCheck(root, root, 0f, 1f, start, end, ref trace, 0);
            if (trace.Fraction >= 1f && !trace.StartSolid)
                trace.HitModelIndex = -1;
            return trace;
        }

        private bool RecursiveHullCheck(
            int root,
            int nodeIndex,
            float startFraction,
            float endFraction,
            Vector3 start,
            Vector3 end,
            ref TraceResult trace,
            int depth)
        {
            if (depth > MaximumRecursionDepth)
                return false;

            if (nodeIndex < 0)
            {
                if (nodeIndex != SolidContents)
                {
                    trace.AllSolid = false;
                    if (nodeIndex == EmptyContents)
                        trace.InOpen = true;
                    else
                        trace.InWater = true;
                }
                else
                {
                    trace.StartSolid = true;
                }

                return true;
            }

            ClipNodeRecord node = clipNodes[nodeIndex];
            PlaneRecord plane = planes[node.planeIndex];
            float startDistance = Vector3.Dot(plane.normal, start) - plane.distance;
            float endDistance = Vector3.Dot(plane.normal, end) - plane.distance;

            if (startDistance >= 0f && endDistance >= 0f)
            {
                return RecursiveHullCheck(root, node.frontChild, startFraction, endFraction,
                    start, end, ref trace, depth + 1);
            }

            if (startDistance < 0f && endDistance < 0f)
            {
                return RecursiveHullCheck(root, node.backChild, startFraction, endFraction,
                    start, end, ref trace, depth + 1);
            }

            float fraction = (startDistance < 0f
                ? startDistance + GoldSrcDistanceEpsilon
                : startDistance - GoldSrcDistanceEpsilon) / (startDistance - endDistance);
            fraction = Mathf.Clamp01(fraction);

            float middleFraction = startFraction + (endFraction - startFraction) * fraction;
            Vector3 middle = start + fraction * (end - start);
            int side = startDistance < 0f ? 1 : 0;
            int nearChild = side == 1 ? node.backChild : node.frontChild;
            int farChild = side == 1 ? node.frontChild : node.backChild;

            if (!RecursiveHullCheck(root, nearChild, startFraction, middleFraction,
                start, middle, ref trace, depth + 1))
            {
                return false;
            }

            if (PointContents(farChild, middle) != SolidContents)
            {
                return RecursiveHullCheck(root, farChild, middleFraction, endFraction,
                    middle, end, ref trace, depth + 1);
            }

            if (trace.AllSolid)
                return false;

            trace.PlaneNormal = side == 1 ? -plane.normal : plane.normal;
            trace.PlaneDistance = side == 1 ? -plane.distance : plane.distance;

            while (PointContents(root, middle) == SolidContents)
            {
                fraction -= 0.1f;
                if (fraction < 0f)
                {
                    trace.Fraction = middleFraction;
                    trace.EndPosition = middle;
                    return false;
                }

                middleFraction = startFraction + (endFraction - startFraction) * fraction;
                middle = start + fraction * (end - start);
            }

            trace.Fraction = middleFraction;
            trace.EndPosition = middle;
            return false;
        }

        private int PointContents(int root, Vector3 point)
        {
            int nodeIndex = root;
            while (nodeIndex >= 0)
            {
                ClipNodeRecord node = clipNodes[nodeIndex];
                PlaneRecord plane = planes[node.planeIndex];
                float distance = Vector3.Dot(plane.normal, point) - plane.distance;
                nodeIndex = distance >= 0f ? node.frontChild : node.backChild;
            }

            return nodeIndex;
        }

        private static Vector3 UnityLocalToGoldSrc(Vector3 point)
        {
            return new Vector3(
                point.x / GoldSrcUnitsToMeters,
                point.z / GoldSrcUnitsToMeters,
                point.y / GoldSrcUnitsToMeters);
        }

        private static Vector3 GoldSrcToUnityLocal(Vector3 point)
        {
            return new Vector3(
                point.x * GoldSrcUnitsToMeters,
                point.z * GoldSrcUnitsToMeters,
                point.y * GoldSrcUnitsToMeters);
        }

        private static Vector3 GoldSrcNormalToUnity(Vector3 normal)
        {
            return new Vector3(normal.x, normal.z, normal.y);
        }

        private bool FailInitialization(string message)
        {
            IsInitialized = false;
            InitializationError = message;
            Debug.LogError("CSMGoldSrcBspCollisionWorld: " + message, this);
            return false;
        }

        private static bool IsValidChild(int child, int clipNodeCount)
        {
            return child < 0 || child < clipNodeCount;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
