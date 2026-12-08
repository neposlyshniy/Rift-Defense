using UnityEngine;
namespace RiftDefense.Game
{
    public static class RiftArenaGeometry
    {
        // Horizontal frame captured once at core confirmation, independent of later camera rotation.
        public static bool InForwardZone(Vector3 point,Vector3 initialPlayer,Vector3 core,Vector3 forward)
        {
            forward=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
            return forward.sqrMagnitude>.9f && Vector3.Dot(point-initialPlayer,forward)>.25f && Vector3.Dot(point-core,forward)>=0;
        }
    }
}
