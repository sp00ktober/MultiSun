// The suns' functions that every edit set's prelude includes: how many suns there are, and rule 3 of docs/shader-edits.md. Sun 0
// is the brightest; each direction carries its sun's weight in .w, its flux relative to sun 0's. With one sun of weight 1 every
// rule gives the game's single-sun expression. The includer defines MAX_SUNS and declares the inputs (_Global_SunCount,
// _Global_SunDirs, _Global_SunsetColors0 to 2); an edit set does it with SunPrelude.Declare.
#ifndef MULTISUN_SUNS
#define MULTISUN_SUNS

int SunCount() { return min(_Global_SunCount, MAX_SUNS); }

// Rule 3: a sun's dot product d with an up or view vector as the state terms (night, ambient, sky) see it: a dimmer sun
// counts as lower, by the square root of its weight so that a sun of 0.3 at 40 degrees still gives twilight; one of
// weight 0 counts as straight down. Each state term takes the largest over the suns.
float StateDot(float d, float w) { return lerp(-1, d, sqrt(w)); }

// Rule 3 for a vector v (the up, a normal, a view): the highest StateDot over a direction array with weights in .w
// (_SunDirs, _Global_SunDirs, _LocalSunDirections). Entries past the suns weigh 0 and give -1. With one sun of weight 1
// this is dot(v, dir), the game's elevation.
float StateUp(float3 v, float4 dirs[MAX_SUNS]) {
    float up = -1;
    for (int k = 0; k < MAX_SUNS; k++)
        up = max(up, StateDot(dot(v, dirs[k].xyz), dirs[k].w));
    return up;
}

// The sun a directional light comes from, by its direction l (an extra light's pass knows nothing else of it).
int SunOf(float3 l) {
    int sun = 0;
    float best = -2;
    for (int k = 0; k < MAX_SUNS; k++) {
        float d = _Global_SunDirs[k].w > 0 ? dot(l, _Global_SunDirs[k].xyz) : -2;
        if (d > best) {
            best = d;
            sun = k;
        }
    }
    return sun;
}
#endif
