# Materiales de Dead Frequency en HDRP

`Assets/Station/materiales.json` lo escribe Blender (`dead-frequency-web/blender/build_art.py`,
`unity_material_items`). Unity lo lee en `DeadFrequencyMaterials.Apply()` (Assets/Editor), que crea los
materiales en `Assets/Materials/DF/` y los reasigna por **nombre de material** en `estacion.fbx`, `locutor.fbx`,
`mascota.fbx` y `coro.fbx`. Se ejecuta solo dentro de `DeadFrequencyBuild.SetupAll` / `SetupNight1` / `SetupScene`
(o desde el menú *Dead Frequency → Aplicar texturas*).

El fichero es `{"items": [ ... ]}` (lista plana: `JsonUtility` no lee diccionarios). Cada entrada lleva `name`
(el nombre exacto del material en el FBX, con sufijos `.001` incluidos) y `kind`.

| kind    | Para qué                                    | Shader en Unity                     |
|---------|---------------------------------------------|-------------------------------------|
| `baked` | Mallas sin UVs; losetas horneadas por eje   | `DeadFrequency/TriplanarHDRP`       |
| `pbr`   | Mallas sin UVs; textura real en los 3 ejes   | `DeadFrequency/TriplanarHDRP`       |
| `uv`    | Modelos con UVs y texturas propias (nuevo)   | `HDRP/Lit` (mapas completos)        |

`DeadFrequency/TriplanarHDRP` es HDRP/Lit 17.6 (mismo GBuffer, sombras, SSR, SSAO, lightmaps, decals) con la
proyección triplanar del antiguo shader Built-in (`Assets/Shaders/HDRP/DFTriplanarLitData.hlsl`).

Todos los colores (`color`, `tint`, `emit`) son **lineales** de Blender.

---

## kind `uv` (nuevo)

```json
{
  "name": "of_desk_top",
  "kind": "uv",
  "albedo":    "Textures/UV/oak_veneer/oak_veneer_diff.jpg",
  "normal":    "Textures/UV/oak_veneer/oak_veneer_nor_gl.jpg",
  "roughness": "Textures/UV/oak_veneer/oak_veneer_rough.jpg",
  "metallic":  "",
  "ao":        "Textures/UV/oak_veneer/oak_veneer_ao.jpg",
  "emission":  "",
  "tiling": [1.0, 1.0],
  "orm": false,
  "tint": [1, 1, 1],
  "rough": 0.6,
  "rough_mul": 1.0,
  "metal": 0.0,
  "emit": [0, 0, 0],
  "estr": 0.0,
  "alpha": "opaque",
  "opacity": 1.0,
  "normal_strength": 1.0
}
```

### Campos

| Campo | Tipo | Obligatorio | Significado |
|---|---|---|---|
| `name` | string | sí | Nombre del material en el FBX. |
| `kind` | `"uv"` | sí | |
| `albedo` | ruta | no | Color base (sRGB). Sin él, el color base es `tint` (o `color`). |
| `normal` | ruta | no | Normal en espacio tangente, convención **OpenGL (+Y)** como `nor_gl` de Poly Haven. Si es DirectX, añade `"normal_dx": true`. |
| `roughness` | ruta | no | Rugosidad en gris (lineal). Con `"orm": true` es un **ORM** empaquetado (R = AO, G = rugosidad, B = metal) y `ao`/`metallic` se ignoran. Con `"smoothness_map": true` se interpreta como suavidad. |
| `metallic` | ruta | no | Metal en gris (lineal). |
| `ao` | ruta | no | Oclusión ambiental en gris (lineal). |
| `mask` | ruta | no | Máscara HDRP ya hecha (R metal, G AO, B detalle, A suavidad). Si está, se usa tal cual. |
| `emission` | ruta | no | Mapa de emisión (sRGB), multiplicado por `emit` · `estr`. |
| `texdir` | string | no | Carpeta base para rutas relativas que no empiezan por `Textures/` (por defecto `Assets/Textures/UV`). |
| `tiling` | [u, v] o [k] | no | Repetición de UV (por defecto `[1, 1]`). |
| `offset` | [u, v] | no | Desplazamiento de UV. |
| `tint` | [r, g, b] | no | Multiplica al albedo; sin albedo es el color base. |
| `color` | [r, g, b] | no | Color base si no hay `albedo` ni `tint`. |
| `rough` | float | no | Rugosidad constante si no hay mapa (0,6). |
| `rough_mul` | float | no | Multiplica la rugosidad del mapa (1). |
| `metal` | float | no | Metal constante si no hay mapa (0). |
| `ao_strength` | float | no | Fuerza de la AO del mapa, 0..1 (1). |
| `normal_strength` | float | no | Escala de la normal (1). |
| `emit`, `estr` | [r,g,b], float | no | Color y fuerza de emisión de Blender. Igual que en `baked`/`pbr`: la fuerza se comprime (`min(estr, 8) · 0,5`) y se pasa a nits con la exposición fija de la noche. Las emisiones también iluminan al hornear. |
| `alpha` | `"opaque"` · `"clip"` · `"blend"` | no | `clip` → recorte alfa a 0,5 (o `alpha_clip`); `blend` → superficie transparente de HDRP con niebla. |
| `opacity` | float | no | Alfa del color base (para `blend`). |
| `alpha_clip` | float | no | Umbral de recorte explícito (activa el recorte). |
| `double_sided` | bool | no | Doble cara. |
| `coord`, `tex`, `orm` | | no | `coord` = `"uv"` se ignora; `tex` es la clave del juego de texturas (solo informativa). |

### Rutas

- Lo que escribe `build_art.py` (`uv_export_item`): `"Textures/UV/<clave>/<fichero>"`, relativo a `Assets/`.
  Las imágenes deben copiarse a `D:\Juego de cloud\dead-frequency-unity\Assets\Textures\UV\<clave>\`.
- También vale una ruta completa `Assets/...`, o un nombre suelto (se busca en `Assets/Textures/UV/<texdir>/`).
- Formatos: PNG o JPG (las máscaras se generan leyendo la imagen del disco). EXR/TIFF solo para albedo/normal/emisión.
- Si falta un fichero se avisa en el log (`[DF] Material uv '…': falta …`) y el material sigue sin ese mapa.

### Qué genera Unity

- `Assets/Materials/DF/<nombre>.mat` con **HDRP/Lit**: `_BaseColorMap`, `_NormalMap`, `_MaskMap`,
  `_EmissiveColorMap`, `_BaseColor`, remapeos de metal/suavidad/AO y palabras clave validadas con
  `HDShaderUtils.ResetMaterialKeywords`.
- `Assets/Materials/DF/UV/<nombre>_mask.png`: máscara HDRP empaquetada (R metal, G AO, A = 1 − rugosidad),
  a 1K como máximo; se regenera si cambia alguna fuente.
- Texturas importadas con mipmaps, anisotropía 8, hasta 2048 px; normal como *Normal map*.
- Las mallas `uv` necesitan sus UV0. La UV2 de lightmap la genera Unity (`ConfigureStationImport`).

---

## kind `baked` (sin cambios de formato)

`fileX`, `fileY`, `fileZ`: losetas en `Assets/Textures/Baked/` (proyección en caja de Blender por eje),
`tile` (metros por repetición), `coord` (`object` | `world`), `color` (sin losetas), `rough`, `metal`, `emit`, `estr`.

## kind `pbr` (sin cambios de formato)

`tex` (carpeta en `Assets/Textures/PBR/<tex>/`), `diffuse`, `roughFile`, `scale` (repeticiones por metro),
`tint`, `sat`, `val`, `rough_add`, `metal`, `blend`, `coord`, `emit`, `estr`.
En HDRP se añaden automáticamente, si existen en la carpeta:
- `nor_gl.jpg` → normal triplanar; si no, `Displacement.jpg` → normal calculada desde la altura.
- `DF_Mask.png` (generado): R = 1 (× `metal`), G = AO de cavidades a partir de `Displacement.jpg`, A = 1 − `Rough.jpg`.

## Materiales Poly Haven incrustados en el FBX

Los materiales del FBX que no están en el json y tienen `<modelo>_diff_*` en `Assets/Textures/FBX/estacion/`
o `Assets/Textures/PHExtra/` pasan a HDRP/Lit con difuso, `nor_gl`, máscara desde el ARM de Blender
(`Assets/Textures/PHExtra/ARM/<modelo>_arm_*.jpg`) y emisión (`*_emissive_*` / `*_emission_*`).
Los sufijos `.001` / `_001` del nombre se ignoran al buscar las imágenes.
