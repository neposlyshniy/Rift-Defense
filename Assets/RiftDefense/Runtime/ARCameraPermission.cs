using System.Runtime.InteropServices;
namespace RiftDefense.AR
{
    /// <summary>AVAuthorizationStatus: not determined=0, restricted=1, denied=2, authorized=3.
    /// Fresh AR frames prove access; a pending prompt is not a denial.</summary>
    public static class ARCameraPermission
    {
        public static bool IsMissing(int nativeStatus,bool providerGranted,bool recentCameraFrame)
            => !recentCameraFrame && ((nativeStatus==1||nativeStatus==2) || (nativeStatus<0&&!providerGranted));
        public static int NativeStatus
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return RiftCameraAuthorizationStatus();
#else
                return 0;
#endif
            }
        }
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int RiftCameraAuthorizationStatus();
#endif
    }
}
