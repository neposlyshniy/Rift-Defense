#import <AVFoundation/AVFoundation.h>
extern "C" int RiftCameraAuthorizationStatus()
{
    return (int)[AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo];
}
