#ifndef ENVIRONMENT_FADE_INCLUDED
#define ENVIRONMENT_FADE_INCLUDED

// clip comes from ClipZone (0 untouched, 1 faded), alphaMin is the opacity left at clip 1

void EnvironmentFade_float(float Clip, float AlphaMin, out float Out)
{
    Out = lerp(1.0, saturate(AlphaMin), saturate(Clip));
}

// clipping at threshold * fade keeps the sprite cutout at any fade; the 1e-3 floor drops it all when fully faded
void SpriteFade_float(float Clip, float AlphaMin, float SpriteAlpha, float Threshold, out float Alpha, out float AlphaClip)
{
    float fade;
    EnvironmentFade_float(Clip, AlphaMin, fade);
#if defined(SHADERPASS) && defined(SHADERPASS_SHADOWCASTER) && SHADERPASS == SHADERPASS_SHADOWCASTER
    fade = 1.0; // shadows stay whole
#endif
    Alpha = SpriteAlpha * fade;
    AlphaClip = Threshold * max(fade, 1e-3);
}

#endif
