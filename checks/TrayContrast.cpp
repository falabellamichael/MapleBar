// Pixel checks for the standalone GPL-3.0-only Windhawk mod.
#include <vector>
#include <cassert>
#include <cstdint>
#include <cstdio>
#include "tray-pixels.inc"

int main() {
    std::vector<uint8_t> a(3);
    uint8_t p[] = {0,0,0,0, 0,0,0,255, 0,0,0,80};
    assert(TrayInk(p,a)==0);
    const auto expected = a;
    PaintInputPixels(p,a,true);
    assert(TrayInk(p,a)==1 && a==expected && p[8]==80);
    PaintInputPixels(p,a,false);
    assert(TrayInk(p,a)==0 && a==expected && !p[8]);
    p[4]=255;
    assert(TrayInk(p,a)==-1); // colored badge
    p[5]=p[6]=255;
    assert(TrayInk(p,a)==-1); // mixed
    p[4]=p[5]=p[6]=0;p[3]=255;
    assert(TrayInk(p,a)==-1); // solid background
    p[3]=p[7]=p[11]=0;
    assert(TrayInk(p,a)==-1); // empty
    for(int alpha=16;alpha<=255;++alpha){
        p[7]=alpha;
        p[4]=p[5]=p[6]=alpha;
        assert(TrayInk(p,a)==1);
        p[5]=0;
        assert(TrayInk(p,a)==-1);
        p[4]=p[6]=0;
        assert(TrayInk(p,a)==0);
    }
    std::puts("PASS black, white, both transitions, mixed, badge, empty, solid, and alpha 16..255");
}
