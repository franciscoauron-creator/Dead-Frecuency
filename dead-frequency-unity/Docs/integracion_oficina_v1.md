# Integración de la oficina v1 (Blender → Unity HDRP)

Exportada por el agente de la oficina (build_art.py, modo export_unity, `[DF] FIN`): 2654 objetos, 295 materiales (117 horneados, 39 pbr, 139 uv).

1. Copiar de `D:\Juego de cloud\dead-frequency-web\unity_prep\Assets\` al proyecto: `Station/estacion.fbx`, `Station/materiales.json` y la carpeta nueva **`Textures/UV/`** (46 carpetas, 139 materiales `uv`). Los personajes no cambian.
2. `tv_screen` (material `tv_screen_mat`, UV 0–1) es donde va la RenderTexture de las cámaras (ahora se exporta casi negro).
3. `Drawer_desk` es un pivote que se desliza en −Y (exportado abierto 0,20 m) con el walkie-talkie (`walkie_talkie`) dentro. DeadFrequencyLook lo marcaría estático: excluirlo como a las persianas si se va a mover (fase 2 del guion).
4. Persianas: ahora por el lado de la oficina en x = ±(2,6 − 0,056), exportadas cerradas con base en z≈0; la subida de 2,4 m sigue valiendo.
5. Decals: mallas `alpha: blend` a 1–2 mm de la superficie → sin collider ni sombra. Prefijos de material `decal_*`; objetos `grime_*`, `peel_*`, `stain_*`, `ceil_stain_*`, `drips_*`, `mold_*`, `floor_wear_*`.
6. Emisivos con luz real en Blender: `window_night`, señal de salida, `of_resistencia` (estufa, luz `heater_glow`), rótulo EN DIRECTO (0,15, apagado). Ningún material empieza por `onair`.
7. Luces nuevas: `window_light`, `heater_glow`, `salida_light`, `door_sconce±1`, `ceiling_fluo`, `ambient`.
8. Marcadores nuevos: `Keyboard` (centro del teclado), `Drawer_desk`. Teclas hero `kb_key0..9`, `kb_key_enter/clr/cam`, `keyboard_lcd`; radio `radio_needle`, `radio_pilot`, `radio_knob_*`. El código actual usa `cctv_key*`/`cctv_pad`: hay que mapear a las teclas hero (o usar `DF_HERO=0`).
9. `Spawn_oficina` pasa a (0, −0,75) (la mesa ocupa el antiguo).
10. Revisar el cartel de Radio Kilohercio: parece poner «1590 kHz» y la emisora es 1030 (1590 es la frecuencia de R).
