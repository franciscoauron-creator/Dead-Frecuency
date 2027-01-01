# Licencias de los recursos de terceros · Dead Frequency (Unity)

Revisión del 03-12-2026, hecha sobre `dead-frequency-unity\Assets` (solo lo que entra en la build: `Resources`, `Models`, `Characters`, `Station`, `Art`). La carpeta `Assets\AudioSinUso` no entra en el juego.

## Resumen para publicar gratis

| Qué | Origen | Licencia | ¿Hay que citar? | Riesgo |
|---|---|---|---|---|
| Motor | Unity 6 (licencia Personal) | Gratis hasta 200 000 $/año de ingresos | No (el splash ya no es obligatorio en Unity 6) | Ninguno |
| Tipografías | Fuentes de Windows (Consolas, Lucida Console, Courier New, Segoe UI Symbol, Arial) cargadas con `Font.CreateDynamicFontFromOSFont` | Se usan las del sistema del jugador: **no se reparten** con el juego | No | Ninguno |
| Modelos y texturas de props | Poly Haven (`Assets\Models\PolyHaven\*` y texturas `*_diff/_nor_gl/_rough_1k/2k`) | CC0 | No (opcional) | Ninguno |
| Texturas de materiales | Poly Haven / ambientCG (las únicas descargas autorizadas) | CC0 | No (opcional) | Ninguno |
| Walkie y cintas | Poly by Google vía Poly Pizza (`Resources\Props\ATRIBUCIONES.txt`) | **CC BY 3.0** | **Sí** | Bajo: basta con citarlos |
| Pasos (`sfx\pasos\tile_*`, `wood_*`; retocados el 29-12-2026) | «Footsteps on different surfaces» (OpenGameArt, congusbongus) a partir de sonidos de freesound (swuing, ceberation) | **CC BY 3.0** | **Sí** | Bajo: basta con citarlos |
| Golpes metálicos, puñetazos (`sfx\metal_*`; `punch_*`, sin uso desde el 31-12) | OpenGameArt: blacklodgegames, Brian MacIntosh, qubodup | CC0 | No (opcional) | Ninguno |
| Resto de efectos (clics, interruptores, impactos…) | Kenney: «Impact Sounds», «RPG Audio», «Interface Sounds» (según `dead-frequency-web\CREDITOS.txt`) | CC0 | No (opcional) | Ninguno |
| `sfx\body_thud.wav` y ruidos sintetizados | Generados por script | Propios | No | Ninguno |
| Música del menú «Menu Arpeggio» y canción oculta «Colores Plasmados» | Del autor del juego | Propias | No | Ninguno |
| Sonidos rehechos el 29-12-2026 (`loop\static`, `ambience`, `buzz`, `sfx\glitch_*` y `Audio\sotano\*`) | Síntesis propia: `herramientas\sonido\hacer_sonidos.py` | Propios | No | Ninguno |
| Sonidos del Operador (`Audio\operador`, 29-12-2026) | Síntesis propia: `herramientas\sonido\operador.py` | Propios | No | Ninguno |
| Textura de desgaste (`Textures\Desgaste`) | Generada por script | Propia | No | Ninguno |
| Voces antiguas (menú, susurros `w_*_default` y llamadas fuera de la historia) | ElevenLabs, **plan de pago** (confirmado por fran el 03-12-2026); la voz de R. procesada después con `herramientas\voz_radio.py` | Uso comercial permitido; atribución no obligatoria | No | Ninguno (conservar recibos) |
| Voces de la historia (`voice`, `cintas`, `Story\Voice` y `Story\Comic\Voz`, 29-12-2026) y del código de audiencia (`voice\code_*`) | Piper, voz es_ES sharvard ([ficha](https://huggingface.co/rhasspy/piper-voices/tree/main/es/es_ES/sharvard/medium)) con `herramientas\voces` | CC BY 3.0 | Sí: citada en los créditos y en `ATRIBUCIONES.txt` | Bajo |
| Animatrónicos (`Characters\coro*.fbx`, `locutor.fbx`, `mascota.fbx`) | Generados con Meshy (IA), **plan de pago** (confirmado por fran el 03-12-2026), y riggeados por nosotros | Uso comercial permitido; atribución no obligatoria | No | Ninguno (conservar recibos) |
| El Operador (`Props\Operador`, 29-12-2026) | Modelo hecho por fran con Meshy (IA) y preparado con `herramientas\operador_meshy.py` (huesos de carretes, manivela, ojo y piloto) | Uso comercial permitido si se generó con el plan de pago; atribución no obligatoria | No | Ninguno (conservar recibos) |
| Sombra del Coro (`Props\SombraCoro`, 31-12-2026) | Hecha en Blender con `herramientas\sombra_coro.py`: el cuerpo sale de `coro_v2.fbx` (Meshy, IA); cabezas, humo y movimiento, propios | La misma que los animatrónicos; atribución no obligatoria | No | Ninguno (conservar recibos) |
| Retrato pixel art de Mikel, viñetas, logo e icono, El Oyente | Hechos para el proyecto (los que salieron de una IA de imagen: revisar sus condiciones) | Propios | No | Bajo |
| Mapa de la estación, oficina, brazos y piernas de Mikel | Modelados en Blender por nosotros | Propios | No | Ninguno |

## Qué hay que hacer antes de publicar

1. **Créditos en el juego** (pantalla de créditos o un `CREDITOS.txt` junto al .exe) con, como mínimo:
   - «Walkie talkie», «Cassete Tape» y «Cassette» de Poly by Google (poly.pizza), CC BY 3.0.
   - «Footsteps on different surfaces» (OpenGameArt, congusbongus), con sonidos de swuing y ceberation (freesound.org), CC BY 3.0.
   - Agradecimiento opcional a Poly Haven, ambientCG, Kenney y OpenGameArt (CC0).
2. **Voces de Windows** (código de audiencia): resuelto el 29-12-2026, sustituidas por Piper. fran no quiere usar ElevenLabs para voces nuevas.
3. **Imágenes hechas con IA** (si alguna): comprobar las condiciones de la herramienta usada.
4. No poner nombres de marcas reales en el juego ni en la tienda.

## Notas

- ElevenLabs y Meshy: fran confirmó (03-12-2026) que las voces y los modelos se hicieron con suscripción de pago. Conviene conservar los recibos y las fechas de la suscripción, por si alguna generación se hizo fuera de ese periodo (p. ej. en una prueba gratuita).

- Los archivos de atribución están en `Assets\Resources\Audio\sfx\ATRIBUCIONES.txt` y `Assets\Resources\Props\ATRIBUCIONES.txt`.
- No se ha encontrado ninguna música ni fuente tipográfica descargada de internet dentro de la build.
- Esta revisión no es asesoramiento legal: es un inventario para que fran decida.

| Recurso | Origen | Licencia | Atribución | Coste |
|---|---|---|---|---|
| Susto del Locutor (`stinger_locutor`, 31-12-2026) | [«Male Screaming Audio HD», Virtual_Vibes, Pixabay](https://pixabay.com/sound-effects/people-male-screaming-audio-hd-379384/), distorsionado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Susto de Kila (`stinger_mascota`, 31-12-2026) | [«Terror scream: grito terror», freesound_community, Pixabay](https://pixabay.com/sound-effects/horror-terror-scream-grito-terror-101302/), distorsionado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Susto del Coro (`stinger_coro`, 31-12-2026) | [«Crowd Shouting», freesound_community, Pixabay](https://pixabay.com/sound-effects/people-crowd-shouting-6325/), distorsionado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Goteo de la noche 8 (`gota_n8_0` a `4`, 1-1-2027) | [«Cave Water Dripping», ZenoSounds, Pixabay](https://pixabay.com/sound-effects/film-special-effects-cave-water-dripping-625149/) | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Goteo de la noche 8 (`gota_n8_5` a `7`, 1-1-2027) | [«Water drops_low», Secondhand_Sounds, Pixabay](https://pixabay.com/sound-effects/water-drops-low-625456/) | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Aplausos de la noche 8 (`n8_em_aplausos`, `n8_em_aplausos_iguales`, 1-1-2027) | [«Applause, Clap, Clapping», vvqne, Pixabay](https://pixabay.com/sound-effects/people-applause-383901/) | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Pasos de Kila en el techo (`n8_kila_techo_0` a `2`, 1-1-2027) | Mezcla de dos grabaciones que dio fran: «foot steps on carpet» (70604) y «19 pasos niña ver2» (29199), freesound_community, por el nombre del archivo | Por confirmar (parecen de Pixabay) | Por confirmar | Ninguno |
| Manos de Kila en el techo (`n8_kila_palma_0` y `1`, 1-1-2027) | «hits on table» (149497), lexieva, que dio fran; sin ruido de fondo. Datos tomados del nombre del archivo | Por confirmar (parece de Pixabay) | Por confirmar | Ninguno |
