// Copia de HDRP/Lit LitData.hlsl 17.6.0 con la proyección triplanar de Dead Frequency (DFApplyTriplanar).
//-------------------------------------------------------------------------------------
// Defines
//-------------------------------------------------------------------------------------

// Use surface gradient normal mapping as it handle correctly triplanar normal mapping and multiple UVSet
// Not used in rtx as it requires derivatives
#ifndef SHADER_STAGE_RAY_TRACING
#define SURFACE_GRADIENT
#endif

//-------------------------------------------------------------------------------------
// Fill SurfaceData/Builtin data function
//-------------------------------------------------------------------------------------
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Sampling/SampleUVMapping.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/MaterialUtilities.hlsl"
#if !defined(SHADER_STAGE_RAY_TRACING) || defined (PATH_TRACING_CLUSTERED_DECALS)
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Decal/DecalUtilities.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitDecalData.hlsl"
#endif
#ifndef SURFACE_GRADIENT
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/NormalSurfaceGradient.hlsl"
#endif

//#define PROJECTED_SPACE_NDF_FILTERING

// Struct that gather UVMapping info of all layers + common calculation
// This is use to abstract the mapping that can differ on layers
struct LayerTexCoord
{
#ifndef LAYERED_LIT_SHADER
    UVMapping base;
    UVMapping details;
#else
    // Regular texcoord
    UVMapping base0;
    UVMapping base1;
    UVMapping base2;
    UVMapping base3;

    UVMapping details0;
    UVMapping details1;
    UVMapping details2;
    UVMapping details3;

    // Dedicated for blend mask
    UVMapping blendMask;
#endif

    // Store information that will be share by all UVMapping
    float3 vertexNormalWS; // TODO: store also object normal map for object triplanar
    float3 triplanarWeights;

#ifdef SURFACE_GRADIENT
    // tangent basis for each UVSet - up to 4 for now
    float3 vertexTangentWS0, vertexBitangentWS0;
    float3 vertexTangentWS1, vertexBitangentWS1;
    float3 vertexTangentWS2, vertexBitangentWS2;
    float3 vertexTangentWS3, vertexBitangentWS3;
#endif
};

#ifdef SURFACE_GRADIENT
void GenerateLayerTexCoordBasisTB(FragInputs input, inout LayerTexCoord layerTexCoord)
{
    float3 vertexNormalWS = input.tangentToWorld[2];

    layerTexCoord.vertexTangentWS0 = input.tangentToWorld[0];
    layerTexCoord.vertexBitangentWS0 = input.tangentToWorld[1];

    float3 dPdx = ddx_fine(input.positionRWS);
    float3 dPdy = ddy_fine(input.positionRWS);

    float3 sigmaX = dPdx - dot(dPdx, vertexNormalWS) * vertexNormalWS;
    float3 sigmaY = dPdy - dot(dPdy, vertexNormalWS) * vertexNormalWS;
    //float flipSign = dot(sigmaY, cross(vertexNormalWS, sigmaX) ) ? -1.0 : 1.0;
    float flipSign = dot(dPdy, cross(vertexNormalWS, dPdx)) < 0.0 ? -1.0 : 1.0; // gives same as the commented out line above

    // TODO: Optimize! The compiler will not be able to remove the tangent space that are not use because it can't know due to our UVMapping constant we use for both base and details
    // To solve this we should track which UVSet is use for normal mapping... Maybe not as simple as it sounds
    SurfaceGradientGenBasisTB(vertexNormalWS, sigmaX, sigmaY, flipSign, input.texCoord1.xy, layerTexCoord.vertexTangentWS1, layerTexCoord.vertexBitangentWS1);
    #if defined(_REQUIRE_UV2) || defined(_REQUIRE_UV3)
    SurfaceGradientGenBasisTB(vertexNormalWS, sigmaX, sigmaY, flipSign, input.texCoord2.xy, layerTexCoord.vertexTangentWS2, layerTexCoord.vertexBitangentWS2);
    #endif
    #if defined(_REQUIRE_UV3)
    SurfaceGradientGenBasisTB(vertexNormalWS, sigmaX, sigmaY, flipSign, input.texCoord3.xy, layerTexCoord.vertexTangentWS3, layerTexCoord.vertexBitangentWS3);
    #endif
}
#endif

#ifndef LAYERED_LIT_SHADER

// Want to use only one sampler for normalmap/bentnormalmap either we use OS or TS. And either we have normal map or bent normal or both.
#ifdef _NORMALMAP_TANGENT_SPACE
    #if defined(_NORMALMAP)
    #define SAMPLER_NORMALMAP_IDX sampler_NormalMap
    #elif defined(_BENTNORMALMAP)
    #define SAMPLER_NORMALMAP_IDX sampler_BentNormalMap
    #endif
#else
    #if defined(_NORMALMAP)
    #define SAMPLER_NORMALMAP_IDX sampler_NormalMapOS
    #elif defined(_BENTNORMALMAP)
    #define SAMPLER_NORMALMAP_IDX sampler_BentNormalMapOS
    #endif
#endif

#define SAMPLER_DETAILMAP_IDX sampler_DetailMap
#define SAMPLER_MASKMAP_IDX sampler_MaskMap
#define SAMPLER_HEIGHTMAP_IDX sampler_HeightMap

#define SAMPLER_SUBSURFACE_MASK_MAP_IDX sampler_SubsurfaceMaskMap
#define SAMPLER_TRANSMISSION_MASK_MAP_IDX sampler_TransmissionMaskMap
#define SAMPLER_THICKNESSMAP_IDX sampler_ThicknessMap

// include LitDataIndividualLayer to define GetSurfaceData
#define LAYER_INDEX 0
#define ADD_IDX(Name) Name
#define ADD_ZERO_IDX(Name) Name
#ifdef _NORMALMAP
#define _NORMALMAP_IDX
#endif
#ifdef _NORMALMAP_TANGENT_SPACE
#define _NORMALMAP_TANGENT_SPACE_IDX
#endif
#ifdef _DETAIL_MAP
#define _DETAIL_MAP_IDX
#endif
#ifdef _SUBSURFACE_MASK_MAP
#define _SUBSURFACE_MASK_MAP_IDX
#endif
#ifdef _TRANSMISSION_MASK_MAP
#define _TRANSMISSION_MASK_MAP_IDX
#endif
#ifdef _THICKNESSMAP
#define _THICKNESSMAP_IDX
#endif
#ifdef _MASKMAP
#define _MASKMAP_IDX
#endif
#ifdef _BENTNORMALMAP
#define _BENTNORMALMAP_IDX
#endif
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitDataIndividualLayer.hlsl"

// This maybe call directly by tessellation (domain) shader, thus all part regarding surface gradient must be done
// in function with FragInputs input as parameters
// layerTexCoord must have been initialize to 0 outside of this function
void GetLayerTexCoord(float2 texCoord0, float2 texCoord1, float2 texCoord2, float2 texCoord3,
                      float3 positionRWS, float3 vertexNormalWS, inout LayerTexCoord layerTexCoord)
{
    layerTexCoord.vertexNormalWS = vertexNormalWS;
    float objectSpaceMapping = false;
    float3 normalToComputeWeights = layerTexCoord.vertexNormalWS;
#ifndef LAYERED_LIT_SHADER
    objectSpaceMapping = _ObjectSpaceUVMapping;
    if (objectSpaceMapping)
    {
        normalToComputeWeights = TransformWorldToObjectNormal(normalToComputeWeights);
    }
#endif

    layerTexCoord.triplanarWeights = ComputeTriplanarWeights(normalToComputeWeights);

    int mappingType = UV_MAPPING_UVSET;
#if defined(_MAPPING_PLANAR)
    mappingType = UV_MAPPING_PLANAR;
#elif defined(_MAPPING_TRIPLANAR)
    mappingType = UV_MAPPING_TRIPLANAR;
#endif


    // Be sure that the compiler is aware that we don't use UV1 to UV3 for main layer so it can optimize code
    ComputeLayerTexCoord(   texCoord0, texCoord1, texCoord2, texCoord3, _UVMappingMask, _UVDetailsMappingMask,
                            _BaseColorMap_ST.xy, _BaseColorMap_ST.zw, _DetailMap_ST.xy, _DetailMap_ST.zw, 1.0, _LinkDetailsWithBase,
                            positionRWS, _TexWorldScale,
                            mappingType, objectSpaceMapping, layerTexCoord);
}

// This is call only in this file
// layerTexCoord must have been initialize to 0 outside of this function
void GetLayerTexCoord(FragInputs input, inout LayerTexCoord layerTexCoord)
{
#ifdef SURFACE_GRADIENT
    GenerateLayerTexCoordBasisTB(input, layerTexCoord);
#endif

    GetLayerTexCoord(   input.texCoord0.xy, input.texCoord1.xy, input.texCoord2.xy, input.texCoord3.xy,
                        input.positionRWS, input.tangentToWorld[2].xyz, layerTexCoord);
}

#if !defined(SHADER_STAGE_RAY_TRACING)
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitDataDisplacement.hlsl"
#endif

#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitBuiltinData.hlsl"

// ===================================================================================================
// Dead Frequency: proyección triplanar (equivalente HDRP del antiguo shader Built-in "DeadFrequency/Triplanar").
//  - Horneados ('baked'): una loseta por eje (_TexX/_TexY/_TexZ en ejes de Blender), espacio de objeto.
//  - PBR ('pbr'): la misma imagen en los tres ejes, con tinte/saturación/valor, más normal y máscara HDRP.
// Ejes de Unity: X = X de Blender, Y = Z de Blender, Z = Y de Blender.
// ===================================================================================================
float3 DFTriplanarWeights(float3 n)
{
    float3 w = pow(abs(n), max(_DFSharp, 1.0));
    return w / max(w.x + w.y + w.z, 1e-4);
}

// Normal de una proyección: "whiteout" (Ben Golus). tn = normal en espacio tangente del plano; nAxis = normal de la cara.
float3 DFWhiteout(float3 tn, float2 nAxis, float nZ)
{
    return float3(tn.xy + nAxis, abs(tn.z) * nZ);
}

void DFApplyTriplanar(FragInputs input, float3 V, inout SurfaceData surfaceData)
{
    // Posición/normal en el espacio de la proyección (las matrices de HDRP son relativas a la cámara).
    float3 nWS = surfaceData.geomNormalWS;
    bool objSpace = _DFObjectSpace > 0.5;
    float3 p = objSpace ? TransformWorldToObject(input.positionRWS) : GetAbsolutePositionWS(input.positionRWS);
    float3 n = objSpace ? normalize(TransformWorldToObjectNormal(nWS)) : nWS;
    float3 w = DFTriplanarWeights(n);
    p *= _DFScale;
    float2 uvX = p.zy, uvY = p.xz, uvZ = p.xy;

    // ---- Color
    float3 c = SAMPLE_TEXTURE2D(_TexX, sampler_TexX, uvX).rgb * w.x
             + SAMPLE_TEXTURE2D(_TexZ, sampler_TexX, uvY).rgb * w.y   // cara de arriba: loseta del plano X-Y de Blender
             + SAMPLE_TEXTURE2D(_TexY, sampler_TexX, uvZ).rgb * w.z;  // normal Z: loseta del plano X-Z de Blender
    float lum = dot(c, float3(0.2126, 0.7152, 0.0722));
    c = lerp(lum.xxx, c, _DFSat) * _DFVal * _DFTint.rgb;
    surfaceData.baseColor = saturate(c);

    // ---- Metal / AO / suavidad
    float rough = _DFRough;
    float metal = _DFMetal;
    float ao = 1.0;
    if (_DFUseMask > 0.5)
    {
        float4 m = SAMPLE_TEXTURE2D(_DFMask, sampler_DFMask, uvX) * w.x
                 + SAMPLE_TEXTURE2D(_DFMask, sampler_DFMask, uvY) * w.y
                 + SAMPLE_TEXTURE2D(_DFMask, sampler_DFMask, uvZ) * w.z;
        rough = (1.0 - m.a) + _DFRoughAdd;
        metal *= m.r;
        ao = lerp(1.0, m.g, saturate(_DFAOStrength));
    }
    surfaceData.perceptualSmoothness = 1.0 - saturate(rough);
    surfaceData.metallic = saturate(metal);
    surfaceData.ambientOcclusion = ao;

    // ---- Normal triplanar
    if (_DFUseNormal > 0.5)
    {
        float s = _DFNormalStrength;
        float3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_DFNormal, sampler_DFNormal, uvX), s);
        float3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_DFNormal, sampler_DFNormal, uvY), s);
        float3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_DFNormal, sampler_DFNormal, uvZ), s);
        // Caras que miran al eje negativo: el plano se ve en espejo, se invierte la X tangente.
        tX.x *= n.x < 0 ? -1 : 1;
        tY.x *= n.y < 0 ? -1 : 1;
        tZ.x *= n.z < 0 ? -1 : 1;
        tX = DFWhiteout(tX, n.zy, n.x);
        tY = DFWhiteout(tY, n.xz, n.y);
        tZ = DFWhiteout(tZ, n.xy, n.z);
        float3 nb = normalize(tX.zyx * w.x + tY.xzy * w.y + tZ.xyz * w.z);
        if (objSpace) nb = normalize(TransformObjectToWorldNormal(nb));
        // Con doble cara la normal geométrica ya viene girada: se conserva el hemisferio.
        surfaceData.normalWS = dot(nb, nWS) < 0 ? reflect(nb, nWS) : nb;
    }

    if (_DFUseMask > 0.5)
        surfaceData.specularOcclusion = GetSpecularOcclusionFromAmbientOcclusion(ClampNdotV(dot(surfaceData.normalWS, V)), ao, PerceptualSmoothnessToRoughness(surfaceData.perceptualSmoothness));
}

// ===================================================================================================
// Desgaste (29-12-2026, fran: «que todo el mapa reciba un toque antiguo, sin mantenimiento»). Va en espacio de mundo:
// la mancha sigue de una pieza a otra y no se repite con la textura. Solo para lo que no se mueve.
// _DFAgeTex: R manchas · G grano · B desconchones · A chorretones, repartidos por igual (x > 0,8 cubre el 20 %).
// ===================================================================================================
float4 DFAgeS(float2 uv) { return SAMPLE_TEXTURE2D(_DFAgeTex, s_trilinear_repeat_sampler, uv); }

void DFApplyAge(FragInputs input, inout SurfaceData sd)
{
    if (_DFAge <= 0.001) return;
    float3 P = GetAbsolutePositionWS(input.positionRWS);
    float3 n = sd.geomNormalWS, an = abs(n);
    bool flatUp = an.y > 0.6;
    float2 uv = flatUp ? P.xz : (an.x > an.z ? P.zy : P.xy);
    float side = flatUp ? 0.0 : 1.0;
    float4 big = DFAgeS(uv * 0.083 + 0.31);          // 12 m
    float4 mid = DFAgeS(uv * 0.29);                  // 3,4 m
    float4 fin = DFAgeS(uv * 1.7 + 0.13);            // 60 cm
    float k = _DFAge;
    float metal = _DFAgeKind > 0.5 && _DFAgeKind < 1.5 ? 1.0 : 0.0;
    float paint = _DFAgeKind < 0.5 ? 1.0 : 0.0;
    float hard  = _DFAgeKind > 1.5 && _DFAgeKind < 2.5 ? 1.0 : 0.0;
    float tile  = _DFAgeKind > 3.5 ? 1.0 : 0.0;
    float h = P.y - _DFAgeFloor;
    float damp = smoothstep(0.5, 0.95, big.r * 0.6 + mid.r * 0.4);      // zonas castigadas (humedad)
    float3 c = sd.baseColor;
    float smooth = sd.perceptualSmoothness;

    // color comido por los años
    c = lerp(c, dot(c, float3(0.2126, 0.7152, 0.0722)) * float3(1.06, 1.0, 0.88), 0.28 * k);

    // desconchones: la pintura salta y deja ver el yeso; el metal, el óxido
    float cover = (paint * lerp(0.03, 0.34, damp) + metal * lerp(0.06, 0.42, damp) + tile * 0.03 * damp) * k;
    float thr = 1.0 - cover;
    float2 du = float2(0.004, 0.0);
    float f0 = mid.b * 0.82 + fin.b * 0.18;
    float flake = smoothstep(thr, thr + 0.018, f0) * step(0.004, cover);
    if (flake > 0.001 || f0 > thr - 0.06)
    {
        float3 plaster = lerp(float3(0.27, 0.235, 0.185), float3(0.42, 0.385, 0.32), fin.g);
        float3 rust = lerp(float3(0.045, 0.018, 0.009), float3(0.24, 0.085, 0.028), saturate(fin.g * 0.7 + mid.g * 0.4 - 0.05));
        // canto: sombra bajo la escama y filo claro
        float up = smoothstep(thr, thr + 0.018, DFAgeS((uv + float2(0.0, 0.006)) * 0.29).b * 0.82 + fin.b * 0.18);
        c = lerp(c, metal > 0.5 ? rust : plaster, flake * (metal > 0.5 ? 0.9 : 0.85));
        c *= 1.0 - 0.45 * saturate(flake - up) + 0.25 * saturate(up - flake);
        smooth = lerp(smooth, 0.12, flake);
        sd.metallic = lerp(sd.metallic, 0.0, flake * 0.85);
        // óxido que mancha alrededor
        c *= lerp(1.0, float3(0.72, 0.5, 0.36), metal * smoothstep(thr - 0.12, thr, f0) * (1.0 - flake) * k);
    }

    // mugre: manchas, zócalo sucio y chorretones
    float grime = smoothstep(0.55, 1.0, mid.r * 0.6 + big.g * 0.1 + fin.r * 0.3) * lerp(0.45, 1.0, damp);
    float low = side * saturate(1.0 - h / lerp(0.18, 0.85, mid.r)) * saturate(h * 40.0 + 1.0);
    grime = max(grime, low * low * 0.95);
    float4 dr = DFAgeS(float2(uv.x * 0.42, uv.y * 0.11 + 0.2));
    float drip = side * smoothstep(0.74, 0.97, dr.a) * lerp(0.25, 1.0, damp) * smoothstep(0.1, 1.6, h + mid.r);
    grime = saturate(max(grime, drip * 0.85));
    // techo: cercos de agua
    if (n.y < -0.6)
    {
        float ring = 1.0 - smoothstep(0.0, 0.035, abs(big.r * 0.75 + mid.r * 0.25 - 0.70));
        float in_ = smoothstep(0.70, 0.74, big.r * 0.75 + mid.r * 0.25);
        c *= lerp(1.0, float3(0.5, 0.36, 0.2), saturate(ring * 0.8 + in_ * 0.35) * k);
    }
    c *= lerp(1.0, float3(0.34, 0.28, 0.2), grime * (0.82 + 0.18 * fin.g) * k);
    smooth *= 1.0 - 0.65 * grime * k;

    // polvo: en suelos se acumula a manchas; en muebles y repisas, capa casi entera
    if (n.y > 0.6)
    {
        float up = saturate((n.y - 0.6) * 3.0);
        float dust = h > 0.25 ? 0.42 + 0.3 * mid.g : 0.5 * smoothstep(0.35, 0.9, mid.g * 0.5 + big.r * 0.5);
        dust *= up * k * (0.75 + 0.25 * fin.g);
        c = lerp(c, float3(0.17, 0.155, 0.13), dust * 0.75);
        smooth = lerp(smooth, 0.08, dust);
        // charcos secos: cerco oscuro con brillo dentro
        float wet = hard * smoothstep(0.86, 0.93, big.r) * k;
        c *= 1.0 - 0.35 * wet; smooth = lerp(smooth, 0.62, wet * 0.6);
    }
    sd.baseColor = saturate(c * (1.0 + 0.1 * k));     // la suciedad no debe dejar la sala más negra
    sd.perceptualSmoothness = saturate(smooth);
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    // Fix case 1210058. With Lit.shader / LayeredLit.shader we always have UV1. But in the case of some SpeedTree mesh, there is no stream sent
    // and UV1 is corrupt when we use surface gradient. In case UV1 aren't required we set them to 0, so we ensure there is no garbage.
    // When using lightmaps, the uv1 is always valid but we don't update _UVMappingMask.y to 1
    // So when we are using them, we just need to keep the UVs as is.
#if !defined(LIGHTMAP_ON) && defined(SURFACE_GRADIENT)
    input.texCoord1 = (_UVMappingMask.y + _UVDetailsMappingMask.y + _UVMappingMaskEmissive.y) > 0 ? input.texCoord1 : 0;
#endif

// Don't dither if displaced tessellation (we're fading out the displacement instead to match the next LOD)
#if !defined(SHADER_STAGE_RAY_TRACING) && !defined(_TESSELLATION_DISPLACEMENT)
#ifdef LOD_FADE_CROSSFADE // enable dithering LOD transition if user select CrossFade transition in LOD group
    LODDitheringTransition(ComputeFadeMaskSeed(V, posInput.positionSS), unity_LODFade.x);
#endif
#endif

    float3 doubleSidedConstants = GetDoubleSidedConstants();

    ApplyDoubleSidedFlipOrMirror(input, doubleSidedConstants); // Apply double sided flip on the vertex normal

    LayerTexCoord layerTexCoord;
    ZERO_INITIALIZE(LayerTexCoord, layerTexCoord);
    GetLayerTexCoord(input, layerTexCoord);

#if !defined(SHADER_STAGE_RAY_TRACING)
    float depthOffset = ApplyPerPixelDisplacement(input, V, layerTexCoord);
    #ifdef _DEPTHOFFSET_ON
    ApplyDepthOffsetPositionInput(V, depthOffset, GetViewForwardDir(), GetWorldToHClipMatrix(), posInput);
    #endif
#else
    float depthOffset = 0.0;
#endif

#if defined(_ALPHATEST_ON)
    float alphaTex = SAMPLE_UVMAPPING_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, layerTexCoord.base).a;
    alphaTex = lerp(_AlphaRemapMin, _AlphaRemapMax, alphaTex);
    float alphaValue = alphaTex * _BaseColor.a;

    // Perform alha test very early to save performance (a killed pixel will not sample textures)
    #if SHADERPASS == SHADERPASS_TRANSPARENT_DEPTH_PREPASS
    float alphaCutoff = _AlphaCutoffPrepass;
    #elif SHADERPASS == SHADERPASS_TRANSPARENT_DEPTH_POSTPASS
    float alphaCutoff = _AlphaCutoffPostpass;
    #elif (SHADERPASS == SHADERPASS_SHADOWS) || (SHADERPASS == SHADERPASS_RAYTRACING_VISIBILITY)
    float alphaCutoff = _UseShadowThreshold ? _AlphaCutoffShadow : _AlphaCutoff;
    #else
    float alphaCutoff = _AlphaCutoff;
    #endif

    GENERIC_ALPHA_TEST(alphaValue, alphaCutoff);
#endif

    // We perform the conversion to world of the normalTS outside of the GetSurfaceData
    // so it allow us to correctly deal with detail normal map and optimize the code for the layered shaders
    float3 normalTS;
    float3 bentNormalTS;
    float3 bentNormalWS;
    float alpha = GetSurfaceData(input, layerTexCoord, surfaceData, normalTS, bentNormalTS);

    // This need to be init here to quiet the compiler in case of decal, but can be override later.
    surfaceData.geomNormalWS = input.tangentToWorld[2];
    surfaceData.specularOcclusion = 1.0;

#ifdef DECAL_NORMAL_BLENDING
    if (_EnableDecals)
    {
        #ifndef SURFACE_GRADIENT
        normalTS = SurfaceGradientFromTangentSpaceNormalAndFromTBN(normalTS,
                input.tangentToWorld[0], input.tangentToWorld[1]);
        #endif

        DecalSurfaceData decalSurfaceData = GetDecalSurfaceData(posInput, input, alpha);
        ApplyDecalToSurfaceData(decalSurfaceData, input.tangentToWorld[2], surfaceData, normalTS);
    }

    GetNormalWS_SG(input, normalTS, surfaceData.normalWS, doubleSidedConstants);
#else
    GetNormalWS(input, normalTS, surfaceData.normalWS, doubleSidedConstants);

    #if HAVE_DECALS
    if (_EnableDecals)
    {
        // Both uses and modifies 'surfaceData.normalWS'.
        DecalSurfaceData decalSurfaceData = GetDecalSurfaceData(posInput, input, alpha);
        ApplyDecalToSurfaceData(decalSurfaceData, input.tangentToWorld[2], surfaceData);
    }
    #endif
#endif

    // ---- Dead Frequency: triplanar (no hace falta en el pase de sombras)
#if !defined(SHADER_STAGE_RAY_TRACING) && (SHADERPASS != SHADERPASS_SHADOWS)
    if (_DFUv < 0.5) DFApplyTriplanar(input, V, surfaceData);
    DFApplyAge(input, surfaceData);
#endif

    // Use bent normal to sample GI if available
#ifdef _BENTNORMALMAP
    GetNormalWS(input, bentNormalTS, bentNormalWS, doubleSidedConstants);
#else
    bentNormalWS = surfaceData.normalWS;
#endif

#if defined(DEBUG_DISPLAY)
#if !defined(SHADER_STAGE_RAY_TRACING)
    // Mipmap mode debugging isn't supported with ray tracing as it relies on derivatives
    if (_DebugMipMapMode != DEBUGMIPMAPMODE_NONE)
    {
        surfaceData.baseColor = GET_TEXTURE_STREAMING_DEBUG(posInput.positionSS, input.texCoord0);
        surfaceData.metallic = 0;
    }
#endif

    // We need to call ApplyDebugToSurfaceData after filling the surfaceData and before filling builtinData
    // as it can modify attribute use for static lighting
    ApplyDebugToSurfaceData(input.tangentToWorld, surfaceData);
#endif

    // By default we use the ambient occlusion with Tri-ace trick (apply outside) for specular occlusion.
    // If user provide bent normal then we process a better term
#if defined(_SPECULAR_OCCLUSION_FROM_BENT_NORMAL_MAP)
    // If we have bent normal and ambient occlusion, process a specular occlusion
    surfaceData.specularOcclusion = GetSpecularOcclusionFromBentAO(V, bentNormalWS, surfaceData.normalWS, surfaceData.ambientOcclusion, PerceptualSmoothnessToRoughness(surfaceData.perceptualSmoothness));
    // Don't do spec occ from Ambient if there is no mask mask
#elif defined(_MASKMAP) && !defined(_SPECULAR_OCCLUSION_NONE)
    surfaceData.specularOcclusion = GetSpecularOcclusionFromAmbientOcclusion(ClampNdotV(dot(surfaceData.normalWS, V)), surfaceData.ambientOcclusion, PerceptualSmoothnessToRoughness(surfaceData.perceptualSmoothness));
#endif

    // This is use with anisotropic material
    surfaceData.tangentWS = Orthonormalize(surfaceData.tangentWS, surfaceData.normalWS);

#if defined(_ENABLE_GEOMETRIC_SPECULAR_AA) && !defined(SHADER_STAGE_RAY_TRACING)
    // Specular AA
    #ifdef PROJECTED_SPACE_NDF_FILTERING
    surfaceData.perceptualSmoothness = ProjectedSpaceGeometricNormalFiltering(surfaceData.perceptualSmoothness, input.tangentToWorld[2], _SpecularAAScreenSpaceVariance, _SpecularAAThreshold);
    #else
    surfaceData.perceptualSmoothness = GeometricNormalFiltering(surfaceData.perceptualSmoothness, input.tangentToWorld[2], _SpecularAAScreenSpaceVariance, _SpecularAAThreshold);
    #endif
#endif

    // Caution: surfaceData must be fully initialize before calling GetBuiltinData
    GetBuiltinData(input, V, posInput, surfaceData, alpha, bentNormalWS, depthOffset, layerTexCoord.base, builtinData);

#ifdef _ALPHATEST_ON
    // Used for sharpening by alpha to mask
    builtinData.alphaClipTreshold = alphaCutoff;
#endif

    RAY_TRACING_OPTIONAL_ALPHA_TEST_PASS
}
#if !defined(SHADER_STAGE_RAY_TRACING)
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitDataMeshModification.hlsl"
#endif
#endif // #ifndef LAYERED_LIT_SHADER
