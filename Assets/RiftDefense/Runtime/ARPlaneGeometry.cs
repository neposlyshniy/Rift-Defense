using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace RiftDefense.AR
{
    /// <summary>Boundary checks use plane-local XZ coordinates, never extents or an infinite plane.</summary>
    public static class ARPlaneGeometry
    {
        const float Epsilon = 0.00001f;
        public const float SurfaceHeightTolerance = 0.04f;

        public static bool IsTrackedSurface(ARPlane plane)
        {
            // Placement must depend on native data, never on a renderer's cached visibility.
            return IsObservedSurface(plane) && plane.trackingState == TrackingState.Tracking;
        }

        public static bool IsObservedSurface(ARPlane plane) => plane != null && plane.subsumedBy == null &&
            plane.trackingState != TrackingState.None && Area(plane.boundary) > .0001f;

        public static bool IsHorizontalPlacementSurface(ARPlane plane) => IsTrackedSurface(plane) &&
            plane.alignment == PlaneAlignment.HorizontalUp && Vector3.Dot(plane.transform.up,Vector3.up)>=Mathf.Cos(10f*Mathf.Deg2Rad);

        public static float Area(NativeArray<Vector2> polygon)
        {
            if (!polygon.IsCreated || polygon.Length < 3) return 0f;
            float area = 0f;
            for (int i = 0; i < polygon.Length; i++)
            {
                var a = polygon[i];
                var b = polygon[(i + 1) % polygon.Length];
                if (!float.IsFinite(a.x) || !float.IsFinite(a.y)) return 0f;
                area += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(area) * 0.5f;
        }

        public static bool ContainsPoint(NativeArray<Vector2> polygon, Vector2 point, float margin = 0f)
        {
            if (!polygon.IsCreated || polygon.Length < 3 || !float.IsFinite(point.x) || !float.IsFinite(point.y)) return false;
            bool inside = false;
            bool onEdge = false;
            float minDistanceSquared = float.PositiveInfinity;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[j];
                var b = polygon[i];
                if (!float.IsFinite(a.x) || !float.IsFinite(a.y) || !float.IsFinite(b.x) || !float.IsFinite(b.y)) return false;
                float distanceSquared = DistanceToSegmentSquared(point, a, b);
                minDistanceSquared = Mathf.Min(minDistanceSquared, distanceSquared);
                onEdge |= distanceSquared <= Epsilon * Epsilon;
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return (inside || onEdge) && minDistanceSquared + Epsilon * Epsilon >= margin * margin;
        }

        public static bool ContainsFootprint(NativeArray<Vector2> polygon, Vector2 center, Vector2 halfRight, Vector2 halfForward, float margin)
        {
            if (!ContainsPoint(polygon, center, margin)) return false;
            var a = center - halfRight - halfForward;
            var b = center + halfRight - halfForward;
            var c = center + halfRight + halfForward;
            var d = center - halfRight + halfForward;
            return ContainsPoint(polygon, a, margin) && ContainsPoint(polygon, b, margin) &&
                   ContainsPoint(polygon, c, margin) && ContainsPoint(polygon, d, margin) &&
                   SegmentIsInside(polygon, a, b, margin) && SegmentIsInside(polygon, b, c, margin) &&
                   SegmentIsInside(polygon, c, d, margin) && SegmentIsInside(polygon, d, a, margin);
        }

        static bool SegmentIsInside(NativeArray<Vector2> polygon, Vector2 a, Vector2 b, float margin)
        {
            // ARCore boundaries are convex. The extra edge checks also reject crossings in concave test polygons.
            for (int i = 0; i < polygon.Length; i++)
            {
                var c = polygon[i];
                var d = polygon[(i + 1) % polygon.Length];
                if (Cross(b - a, c - a) * Cross(b - a, d - a) < -Epsilon * Epsilon &&
                    Cross(d - c, a - c) * Cross(d - c, b - c) < -Epsilon * Epsilon) return false;
                if (DistanceToSegmentSquared(c, a, b) + Epsilon * Epsilon < margin * margin) return false;
            }
            return true;
        }

        public static bool FitsOnSurface(ARPlane plane, Pose worldPose, float halfExtent, float margin)
        {
            if (!IsHorizontalPlacementSurface(plane) || Area(plane.boundary) <= .0001f) return false;
            var local = plane.transform.InverseTransformPoint(worldPose.position);
            if (Mathf.Abs(local.y) > SurfaceHeightTolerance) return false;
            var right = plane.transform.InverseTransformVector(worldPose.rotation * Vector3.right * halfExtent);
            var forward = plane.transform.InverseTransformVector(worldPose.rotation * Vector3.forward * halfExtent);
            return ContainsFootprint(plane.boundary, new Vector2(local.x, local.z),
                new Vector2(right.x, right.z), new Vector2(forward.x, forward.z), margin);
        }

        public static bool HasPlacementArea(ARPlane plane, float halfExtent, float margin)
        {
            if (!IsHorizontalPlacementSurface(plane)) return false;
            return HasFootprintArea(plane.boundary,halfExtent,margin);
        }

        public static bool HasFootprintArea(NativeArray<Vector2> polygon,float halfExtent,float margin)
        {
            if(!polygon.IsCreated||polygon.Length<3)return false;
            Vector2 weighted=Vector2.zero,mean=Vector2.zero,min=new(float.MaxValue,float.MaxValue),max=new(float.MinValue,float.MinValue);float signedAreaTwice=0;
            for(int i=0;i<polygon.Length;i++)
            {
                var a=polygon[i];var b=polygon[(i+1)%polygon.Length];float cross=Cross(a,b);
                signedAreaTwice+=cross;weighted+=(a+b)*cross;mean+=a;min=Vector2.Min(min,a);max=Vector2.Max(max,a);
            }
            if(Mathf.Abs(signedAreaTwice)<.0002f||max.x-min.x<2*(halfExtent+margin)-Epsilon||max.y-min.y<2*(halfExtent+margin)-Epsilon)return false;
            // A vertex average can lie near an edge when boundary samples are unevenly distributed.
            // Prefer the area centroid, then a few bounded candidates; every candidate uses the exact footprint test.
            Vector2 right=Vector2.right*halfExtent,forward=Vector2.up*halfExtent;
            if(ContainsFootprint(polygon,weighted/(3*signedAreaTwice),right,forward,margin)||ContainsFootprint(polygon,mean/polygon.Length,right,forward,margin))return true;
            for(int x=1;x<=4;x++)for(int y=1;y<=4;y++)
                if(ContainsFootprint(polygon,new Vector2(Mathf.Lerp(min.x,max.x,x/5f),Mathf.Lerp(min.y,max.y,y/5f)),right,forward,margin))return true;
            return false;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static float DistanceToSegmentSquared(Vector2 point, Vector2 a, Vector2 b)
        {
            var edge = b - a;
            float t = edge.sqrMagnitude > Epsilon * Epsilon ? Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude) : 0f;
            return (point - (a + edge * t)).sqrMagnitude;
        }
    }
}
