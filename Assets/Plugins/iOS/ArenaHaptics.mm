#import <UIKit/UIKit.h>

// 0 = light, 1 = medium, 2 = heavy.
extern "C" void ArenaHaptic(int strength)
{
    static UIImpactFeedbackGenerator* generators[3];
    if (strength < 0 || strength > 2) return;
    if (generators[strength] == nil)
    {
        UIImpactFeedbackStyle styles[3] = { UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy };
        generators[strength] = [[UIImpactFeedbackGenerator alloc] initWithStyle:styles[strength]];
    }
    [generators[strength] impactOccurred];
    [generators[strength] prepare];
}
