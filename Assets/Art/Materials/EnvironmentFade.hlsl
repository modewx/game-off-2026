#ifndef ENVIRONMENT_FADE_INCLUDED
#define ENVIRONMENT_FADE_INCLUDED

// Opacity for SG_EnvironmentTrimFade. Clip comes from ClipZone: 0 = untouched, 1 = fully faded.
// Alpha is Color.a * BaseColor.a, the opacity the object keeps at Clip 1 (0 = gone).

void EnvironmentFade_float(float Clip, float Alpha, out float Out)
{
    // TODO(human): go from opaque (1) at Clip 0 down to Alpha at Clip 1.
    Out = 1.0;
}

#endif
