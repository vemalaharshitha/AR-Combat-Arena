#import <AVFoundation/AVFoundation.h>

// Unity compiles its own camera permission code out unless the project uses WebCamTexture,
// and then reports "denied" even when the player allowed the camera.
// 0 = not asked yet, 1 = allowed, 2 = refused or restricted.
extern "C" int ArenaCameraPermission(void)
{
    switch ([AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo])
    {
        case AVAuthorizationStatusNotDetermined: return 0;
        case AVAuthorizationStatusAuthorized: return 1;
        default: return 2;
    }
}

extern "C" void ArenaRequestCamera(void)
{
    [AVCaptureDevice requestAccessForMediaType:AVMediaTypeVideo completionHandler:^(BOOL granted) {}];
}
