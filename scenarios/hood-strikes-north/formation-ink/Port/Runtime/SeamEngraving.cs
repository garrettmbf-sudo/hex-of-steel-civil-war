using System;
using System.Collections.Generic;

namespace GatesOfGeorgia.Field;

/// <summary>Visual strokes only. Positive Along follows the link; Across offsets its local normal.</summary>
public static class SeamEngraving
{
    public readonly struct Stroke
    {
        public readonly float Along, Across, Width, Height, Tilt;
        public Stroke(float along, float across, float width, float height, float tilt=0)
        { Along=along; Across=across; Width=width; Height=height; Tilt=tilt; }
    }

    // Grade 0: a continuous arm with fine end caps. Grade 1: three stitches.
    // Grade 2: broken ends and an empty center, readable even without hue.
    static readonly IReadOnlyList<Stroke> Firm = Array.AsReadOnly(new[] {
        new Stroke(0,0,1.45f,.18f),new Stroke(-.75f,0,.12f,.34f),new Stroke(.75f,0,.12f,.34f)
    });
    static readonly IReadOnlyList<Stroke> Strained = Array.AsReadOnly(new[] {
        new Stroke(-.55f,0,.29f,.22f),new Stroke(0,0,.29f,.22f),new Stroke(.55f,0,.29f,.22f)
    });
    static readonly IReadOnlyList<Stroke> Split = Array.AsReadOnly(new[] {
        new Stroke(-.54f,0,.39f,.23f,-24),new Stroke(.54f,0,.39f,.23f,-24)
    });
    public static IReadOnlyList<Stroke> Shape(int grade)=>grade==2?Split:grade==1?Strained:Firm;
    public const float Outline = .12f;
    public const int SteelBlue = 0x9CC5D6, Bone = 0xEED8AD, Brass = 0xE4BA67, Rust = 0xE59371, Ink = 0x28251F;
    public static int Pigment(int grade,bool blue)=>grade==2?Rust:grade==1?Brass:blue?SteelBlue:Bone;
}
