// Gökyüzü, sis ve yağışın ortak renkleri. Değerleri Weather.cs ve DayNight her karede yazar.
#ifndef SIFIRATIK_HAVA
#define SIFIRATIK_HAVA
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _SaTepe, _SaUfuk, _SaGunes, _SaGunesRenk, _SaAy, _SaBulutAcik, _SaBulutKoyu;
float4 _SaHava;   // x bulut örtüsü, y yıldız, z saat, w şimşek
float4 _SaRuzgar; // xz yön ve hız
float4 _SaSis;    // x kenar başı, y kenar sonu, z genel sis, w bulut gölgesi
float4 _SaIsik;   // yağış ve yaprakların aldığı ışık

float SaHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float SaNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(SaHash(i), SaHash(i + float2(1, 0)), f.x), lerp(SaHash(i + float2(0, 1)), SaHash(i + 1), f.x), f.y);
}
float SaFbm(float2 p) { float s = 0, a = .5; for (int k = 0; k < 5; k++) { s += a * SaNoise(p); p = p * 2.03 + 17.1; a *= .5; } return s; }
/// Ufuk rengi: güneşin battığı yöne doğru ısınır. Sis de aynı rengi kullandığı için zemin gökyüzüne dikişsiz karışır.
float3 SaUfukRenk(float3 d)
{
    float2 a = normalize(d.xz + 1e-4), b = normalize(_SaGunes.xz + 1e-4); float g = pow(saturate(dot(a, b) * .5 + .5), 5) * _SaGunesRenk.a;
    return lerp(_SaUfuk.rgb, _SaGunesRenk.rgb, g * .75) + _SaHava.w * .35;
}
#endif
