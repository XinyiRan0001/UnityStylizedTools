using UnityEngine;

namespace VRL.Stylized
{
    // Only appearance parameters: applying a preset preserves the target's texture,
    // base tint, UVs, transparency and culling.
    public sealed class StylizedPreset : ScriptableObject
    {
        public int version = 1;
        public int style;
        public bool hasShadowBlending;
        public float fringeBlend, fringeProtection;
        public bool skinEnabled;
        public Color skinTint = new Color(1,0.38f,0.25f);
        public float skinWrap = 0.18f, skinWidth = 0.45f, transmission = 0.4f;
        public bool clothEnabled;
        public Color clothTint = new Color(1,0.95f,0.9f,1);
        public float clothSheen = 0.35f, clothGloss = 0.1f, clothRoughness = 0.75f, clothStretch = 0.1f, clothAngle;
        public bool stylizedSpecular;
        public bool emission;
        public Color glowColor = Color.white;
        public float glowPower = 2, glowContribution = 1;
        public Color specTint = Color.white;
        public float specIntensity = 0.45f, specSize = 0.22f, specFeather = 0.25f;
        public bool hasHairStyle;
        public Color hairColor, secondaryColor;
        public Color ringColor = new Color(1,0.85f,0.76f,1);
        public float ringStrength, ringHeight = 0.4f, ringWidth = 0.09f, ringSoftness = 0.035f, ringFollow = 0.3f;
        public float hairStrength, hairWidth, hairSoftness, hairPosition, breakup, secondary, secondaryOffset;
        public Texture2D rampMap;
        public float rampStrength;
        public float lineWidth, lineOpacity = 0.65f, lineFeather = 0.35f, rampEdge = 0.52f;
        public Color lineColor = new Color(0.94f,0.57f,0.49f,1);
        public Texture2D matCap;
        public Color matCapTint = Color.white;
        public Color darkGrade = Color.white, lightGrade = Color.white;
        public float matCapEnabled, matCapBlend, matCapRotation, matCapIntensity = 0.5f;
        public float outlineWidth;
        public float deformationInfluence, minimumWidth = 0.5f, maximumWidth = 4;
        public Color outlineColor = new Color(0.06f,0.035f,0.08f,1);
        public float celStrength = 0.8f, textureSimplification, colorSteps = 6, saturation = 1;
        public float rimStrength, rimPower = 3;
        public Color rimColor = new Color(0.65f,0.8f,1,1);
        public Color shadow, cool, warm;
        public float threshold, softness, ambient, highlight, tightness;
        public void Capture(Material material)
        {
            hasShadowBlending = material.HasProperty("_FringeBlend");
            if (hasShadowBlending)
            {
                fringeBlend = material.GetFloat("_FringeBlend");
                fringeProtection = material.GetFloat("_FringeProtection");
            }
            skinEnabled = material.GetFloat("_SkinEnabled") > 0.5f;
            skinTint = material.GetColor("_SkinWarmth");
            skinWrap = material.GetFloat("_SkinScatter");
            skinWidth = material.GetFloat("_SkinWidth");
            transmission = material.GetFloat("_SkinTransmission");
            clothEnabled = material.GetFloat("_ClothEnabled") > 0.5f;
            clothTint = material.GetColor("_ClothTint");
            clothSheen = material.GetFloat("_ClothSheen");
            clothGloss = material.GetFloat("_ClothGloss");
            clothRoughness = material.GetFloat("_ClothRoughness");
            clothStretch = material.GetFloat("_ClothStretch");
            clothAngle = material.GetFloat("_ClothAngle");
            stylizedSpecular = material.GetFloat("_StylizedSpecular") > 0.5f;
            emission = material.GetFloat("_GlowEnabled") > 0.5f;
            glowColor = material.GetColor("_GlowColor");
            glowPower = material.GetFloat("_GlowPower");
            glowContribution = material.GetFloat("_GlowContribution");
            specTint = material.GetColor("_SpecTint");
            specIntensity = material.GetFloat("_SpecIntensity");
            specSize = material.GetFloat("_SpecSize");
            specFeather = material.GetFloat("_SpecFeather");
            hasHairStyle = material.GetFloat("_HairEnabled") > 0.5f;
            hairColor = material.GetColor("_HairColor");
            ringColor = material.GetColor("_HairRingColor");
            ringStrength = material.GetFloat("_HairRing");
            ringHeight = material.GetFloat("_HairRingHeight");
            ringWidth = material.GetFloat("_HairRingWidth");
            ringSoftness = material.GetFloat("_HairRingSoftness");
            ringFollow = material.GetFloat("_HairRingFollow");
            secondaryColor = material.GetColor("_HairSecondaryColor");
            hairStrength = material.GetFloat("_HairStrength");
            hairWidth = material.GetFloat("_HairWidth");
            hairSoftness = material.GetFloat("_HairSoftness");
            hairPosition = material.GetFloat("_HairPosition");
            breakup = material.GetFloat("_HairBreakup");
            secondary = material.GetFloat("_HairSecondary");
            secondaryOffset = material.GetFloat("_HairSecondaryOffset");
            darkGrade = material.GetColor("_DarkGrade");
            lightGrade = material.GetColor("_LightGrade");
            rampMap = material.GetTexture("_RampMap") as Texture2D;
            rampStrength = material.GetFloat("_RampStrength");
            lineWidth = material.GetFloat("_TerminatorWidth");
            lineOpacity = material.GetFloat("_TerminatorOpacity");
            lineFeather = material.GetFloat("_TerminatorFeather");
            rampEdge = material.GetFloat("_TerminatorRamp");
            lineColor = material.GetColor("_TerminatorColor");
            matCap = material.GetTexture("_MatCapMap") as Texture2D;
            matCapTint = material.GetColor("_MatCapTint");
            matCapEnabled = material.GetFloat("_MatCapEnabled");
            matCapBlend = material.GetFloat("_MatCapBlend");
            matCapRotation = material.GetFloat("_MatCapRotation");
            matCapIntensity = material.GetFloat("_MatCapIntensity");
            deformationInfluence = material.GetFloat("_DeformationInfluence");
            minimumWidth = material.GetFloat("_OutlineMinWidth"); maximumWidth = material.GetFloat("_OutlineMaxWidth");
            outlineWidth = material.GetFloat("_OutlineWidth"); outlineColor = material.GetColor("_OutlineColor");
            celStrength = material.GetFloat("_CelStrength"); textureSimplification = material.GetFloat("_TextureSimplify");
            colorSteps = material.GetFloat("_ColorSteps"); saturation = material.GetFloat("_Saturation");
            rimStrength = material.GetFloat("_RimStrength"); rimPower = material.GetFloat("_RimPower"); rimColor = material.GetColor("_RimColor");
            style = Mathf.RoundToInt(material.GetFloat("_Style"));
            shadow = material.GetColor("_ShadowTint");
            cool = material.GetColor("_CoolColor"); warm = material.GetColor("_WarmColor");
            threshold = material.GetFloat("_Threshold"); softness = material.GetFloat("_Softness");
            ambient = material.GetFloat("_AmbientStrength"); highlight = material.GetFloat("_SpecularStrength");
            tightness = material.GetFloat("_SpecularPower");
        }
        public void ApplyTo(Material material)
        {
            if (version != 1) throw new System.InvalidOperationException("Unsupported preset version");
            if (hasShadowBlending && material.HasProperty("_FringeBlend"))
            {
                material.SetFloat("_FringeBlend",fringeBlend);
                material.SetFloat("_FringeProtection",fringeProtection);
            }
            // A bulk style change must not turn skin and clothing into hair.
            material.SetFloat("_SkinEnabled",skinEnabled ? 1 : 0);
            material.SetColor("_SkinWarmth",skinTint);
            material.SetFloat("_SkinScatter",skinWrap);
            material.SetFloat("_SkinWidth",skinWidth);
            material.SetFloat("_SkinTransmission",transmission);
            material.SetFloat("_ClothEnabled",clothEnabled ? 1 : 0);
            material.SetColor("_ClothTint",clothTint);
            material.SetFloat("_ClothSheen",clothSheen);
            material.SetFloat("_ClothGloss",clothGloss);
            material.SetFloat("_ClothRoughness",clothRoughness);
            material.SetFloat("_ClothStretch",clothStretch);
            material.SetFloat("_ClothAngle",clothAngle);
            material.SetFloat("_StylizedSpecular", stylizedSpecular ? 1 : 0);
            material.SetFloat("_GlowEnabled", emission ? 1 : 0);
            material.SetColor("_GlowColor",glowColor);
            material.SetFloat("_GlowPower",glowPower);
            material.SetFloat("_GlowContribution",glowContribution);
            material.SetColor("_SpecTint", specTint);
            material.SetFloat("_SpecIntensity", specIntensity);
            material.SetFloat("_SpecSize", specSize);
            material.SetFloat("_SpecFeather", specFeather);
            if (hasHairStyle && material.GetFloat("_HairEnabled") > 0.5f)
            {
                material.SetColor("_HairColor",hairColor);
                material.SetColor("_HairRingColor",ringColor);
                material.SetFloat("_HairRing",ringStrength);
                material.SetFloat("_HairRingHeight",ringHeight);
                material.SetFloat("_HairRingWidth",ringWidth);
                material.SetFloat("_HairRingSoftness",ringSoftness);
                material.SetFloat("_HairRingFollow",ringFollow);
                material.SetColor("_HairSecondaryColor",secondaryColor);
                material.SetFloat("_HairStrength",hairStrength);
                material.SetFloat("_HairWidth",hairWidth);
                material.SetFloat("_HairSoftness",hairSoftness);
                material.SetFloat("_HairPosition",hairPosition);
                material.SetFloat("_HairBreakup",breakup);
                material.SetFloat("_HairSecondary",secondary);
                material.SetFloat("_HairSecondaryOffset",secondaryOffset);
            }
            material.SetColor("_DarkGrade", darkGrade);
            material.SetColor("_LightGrade", lightGrade);
            material.SetTexture("_RampMap", rampMap);
            material.SetFloat("_RampStrength", rampMap ? rampStrength : 0);
            material.SetFloat("_TerminatorWidth", lineWidth);
            material.SetFloat("_TerminatorOpacity", lineOpacity);
            material.SetFloat("_TerminatorFeather", lineFeather);
            material.SetFloat("_TerminatorRamp", rampEdge);
            material.SetColor("_TerminatorColor", lineColor);
            // Masks follow the target mesh UVs and stay local to the material.
            material.SetTexture("_MatCapMap", matCap);
            material.SetColor("_MatCapTint", matCapTint);
            material.SetFloat("_MatCapEnabled", matCap ? matCapEnabled : 0);
            material.SetFloat("_MatCapBlend", matCapBlend);
            material.SetFloat("_MatCapRotation", matCapRotation);
            material.SetFloat("_MatCapIntensity", matCapIntensity);
            material.SetFloat("_DeformationInfluence",deformationInfluence);
            material.SetFloat("_OutlineMinWidth",minimumWidth); material.SetFloat("_OutlineMaxWidth",maximumWidth);
            material.SetFloat("_OutlineWidth",outlineWidth); material.SetColor("_OutlineColor",outlineColor);
            material.SetFloat("_CelStrength",celStrength); material.SetFloat("_TextureSimplify",textureSimplification);
            material.SetFloat("_ColorSteps",colorSteps); material.SetFloat("_Saturation",saturation);
            material.SetFloat("_RimStrength",rimStrength); material.SetFloat("_RimPower",rimPower); material.SetColor("_RimColor",rimColor);
            material.SetFloat("_Style", Mathf.Clamp(style,0,1));
            material.SetColor("_ShadowTint",shadow);
            material.SetColor("_CoolColor",cool); material.SetColor("_WarmColor",warm);
            material.SetFloat("_Threshold",threshold); material.SetFloat("_Softness",softness);
            material.SetFloat("_AmbientStrength",ambient); material.SetFloat("_SpecularStrength",highlight);
            material.SetFloat("_SpecularPower",tightness);
        }
    }
}
