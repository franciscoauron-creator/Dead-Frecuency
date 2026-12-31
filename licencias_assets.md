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
| Pasos de Mikel (`sfx\pasos\*` y `Story\Sfx\step_A_*`, 31-12-2026) | [«Pasos (steps)» de freesound_community, Pixabay](https://pixabay.com/sound-effects/household-pasos-steps-40285/), pisadas recortadas y ajustadas a cada suelo | Licencia de contenido de Pixabay | No (opcional) | Ninguno. Los de antes (CC BY 3.0, congusbongus) ya no suenan en el juego; su cita sigue en los créditos hasta comprobar que nada más los usa |
| Golpes metálicos, puñetazos (`sfx\metal_*`, `punch_*`) | OpenGameArt: blacklodgegames, Brian MacIntosh, qubodup | CC0 | No (opcional) | Ninguno |
| Puerta al cerrarse y al abrirse (`sfx\door_close`, `sfx\door_open`, 31-12-2026) | [«Closing large metal door-001» de AudioPapkin, Pixabay](https://pixabay.com/sound-effects/film-special-effects-closing-large-metal-door-001-326819/), recortado | [Licencia de contenido de Pixabay](https://pixabay.com/service/license-summary/): uso gratis y modificable; no se puede repartir el sonido suelto | No (opcional) | Ninguno |
| Botón de la luz (`sfx\light_press`, `sfx\light_release`, 31-12-2026) | [«Click 004» de SoundReality, Pixabay](https://pixabay.com/ru/sound-effects/%D0%BA%D0%B8%D0%BD%D0%BE-%D0%B8-%D1%81%D0%BF%D0%B5%D1%86%D1%8D%D1%84%D1%84%D0%B5%D0%BA%D1%82%D1%8B-click-004-610995/), partido en dos | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Lluvia y truenos de la oficina (`loop\ambience`, `sfx\trueno_*`, 31-12-2026) | [«Relaxing Rain 3» de DRAGON-STUDIO](https://pixabay.com/sound-effects/nature-relaxing-rain-3-364446/) y [«Thunder 01» de freesound_community](https://pixabay.com/sound-effects/nature-thunder-01-40243/), Pixabay, modificados | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Estática y cambios de canal de las cámaras (`loop\estatica_camaras`, `sfx\canal_*`, 31-12-2026) | [«Old TV with bad signal, static, changing channels» de ArtificiallyInspired, Pixabay](https://pixabay.com/sound-effects/film-special-effects-old-tv-with-bad-signal-static-changing-channels-577996/), modificado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Interferencias (`sfx\glitch_*`, 31-12-2026) | [«Glitch transition SFX» de khemrajdotin, Pixabay](https://pixabay.com/sound-effects/film-special-effects-glitch-transition-sfx-182152/), cuatro recortes | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Estática de la radio (`loop\static` y copias del menú y los vídeos, 31-12-2026) | [«AM radio static» de freesound_community, Pixabay](https://pixabay.com/sound-effects/am-radio-static-60183), recortado y en bucle | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Teclas y clics (`click_0..4` en `sfx`, `Menu\Sfx` y `Story\Sfx`, 31-12-2026) | [«mouse button click» de sarthakraj_308, Pixabay](https://pixabay.com/sound-effects/film-special-effects-mouse-button-click-308449/), cinco recortes | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Subir el monitor (`monitor_sube`, 31-12-2026) | [«CRT computer monitor startup» de freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-crt-computer-monitor-startup-100657/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Bajar el monitor (`monitor_baja`, 31-12-2026) | [«TV Shutdown» de DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/film-special-effects-tv-shutdown-386167/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Panel de cámaras de la espalda (`panel_*`, 31-12-2026) | [«Switch» de SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-switch-150130/), dos recortes | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Poner y parar la cinta de la noche 8 (`cinta_pone`, `cinta_para`, 31-12-2026) | [«Tape Player Sounds» de freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-tape-player-sounds-90780/), recortes | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Sacar y guardar el walkie (`walkie_saca`, `walkie_guarda`, 31-12-2026) | Tonos hechos por nosotros (`herramientas/sonido/pitido_walkie.py`); el clic de guardarlo es el de «Click 004» de SoundReality, Pixabay | Propio / Licencia de contenido de Pixabay | No | Ninguno |
| Volver en el menú y pasar página (`toggle_0..1` en `Menu\Sfx` y `Story\Sfx`, 31-12-2026) | [«Computer Mouse Click 02» de Universfield, Pixabay](https://pixabay.com/sound-effects/film-special-effects-computer-mouse-click-02-383961/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Aviso de llamada (`incoming`, 31-12-2026) | [«Philippines EAS Alarm» de JeremayJimenez, Pixabay](https://pixabay.com/sound-effects/film-special-effects-philippines-eas-alarm-philippines-427006/), un pitido recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Acople del micrófono (`feedback`, 31-12-2026) | [«Microphone feedback» de freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-microphone-feedback-67484/), un acople recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Fusible que salta (`fuse_pop`, `fuse_pop_1`, 31-12-2026) | [«Welding Torch Multiple» de u_xg7ssi08yr, Pixabay](https://pixabay.com/sound-effects/technology-welding-torch-multiple-411745/), dos recortes | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Fusible rearmado (`fuse_on`, 31-12-2026) | [«Luz fluorescente (corto)» de freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-luz-fluorescente-corto-81455/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Apagón (`powerdown`, 31-12-2026) | [«065382_Machine Shutdown» de freesound_community, Pixabay](https://pixabay.com/sound-effects/technology-065382-machine-shutdown-87410/), con más graves | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Acierto (`acierto`, 31-12-2026) | [«Correct» de freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-correct-38597/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Campanas de las 6:00 (`chime`, 31-12-2026) | [«Clock Strike» de freesound_community, Pixabay](https://pixabay.com/sound-effects/household-clock-strike-53739/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Pasos de los enemigos (`step_A_0..2` en `sfx`, 31-12-2026) | [«Giant Robot Footsteps in Cave» de Kuzu420, Pixabay](https://pixabay.com/sound-effects/film-special-effects-giant-robot-footsteps-in-cave-199854/), tres recortes acelerados | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Golpes fuertes en la puerta (`bang_0..2`, 31-12-2026) | [«Large Metal Gate Door Knocking» de SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-large-metal-gate-door-knocking-544742/), tres recortes con menos eco | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Toques en la puerta (`knock_0..1`, 31-12-2026) | [«Hitting Metal» de freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-hitting-metal-31859/), un golpe recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Pasos de Kila (`kila_paso_0..32`, `kila_correteo`, 31-12-2026) | [«19. Pasos niña ver2» de freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-19-pasos-ni%C3%B1a-ver2-29199/), recortes | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Golpe metálico lejano (`metal_hit_0..2`, 31-12-2026) | [«Metal Hit Sound Effect», 11325622, Pixabay](https://pixabay.com/sound-effects/film-special-effects-metal-hit-sound-effect-241374/), [«Metal Punch», Universfield, Pixabay](https://pixabay.com/sound-effects/film-special-effects-metal-punch-142334/), [«Hit Metal Pipe», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-hit-metal-pipe-399088/); amortiguados y con eco | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Golpe de tensión (`sting`, 31-12-2026) | [«Metal Boom», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-metal-boom-651345/) | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Susto del Locutor (`stinger_locutor`, 31-12-2026) | [«Male Screaming Audio HD», Virtual_Vibes, Pixabay](https://pixabay.com/sound-effects/people-male-screaming-audio-hd-379384/), distorsionado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Susto de Kila (`stinger_mascota`, 31-12-2026) | [«Terror scream: grito terror», freesound_community, Pixabay](https://pixabay.com/sound-effects/horror-terror-scream-grito-terror-101302/), distorsionado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Susto del Coro (`stinger_coro`, 31-12-2026) | [«Crowd Shouting», freesound_community, Pixabay](https://pixabay.com/sound-effects/people-crowd-shouting-6325/), distorsionado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Cantos del Coro (`coro_canto`, `coro_gregoriano`) | Propios: voces sintetizadas por código (`dead-frequency-web\audio\build_audio.py`) | Propio | No | Ninguno |
| Caja de música de Kila (`musicbox`, `caja_lejos`, 31-12-2026) | [«Scary Music Box (Untuned)», DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/horror-scary-music-box-untuned-427401/), recortada | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Motor de la cámara del Operador (`operador/rollo`, 31-12-2026) | [«Super 8 Camera Roll (GAF ST-802)», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-super-8-camera-roll-gaf-st-802-92352/), modificado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Enfoque del Operador (`operador/enfoque`, 31-12-2026) | [«camara objetivo», u_5bi7f44vcf, Pixabay](https://pixabay.com/sound-effects/technology-camara-objetivo-292229/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Corte del Operador y cámara caída (`operador/corte`, `loop/camara_caida`, 31-12-2026) | [«Glitch Effect 3», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-glitch-effect-3-530928/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Pasos del Operador (`operador/paso_d_0..5`, 31-12-2026) | [«Creepy Distant Footsteps», DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/film-special-effects-creepy-distant-footsteps-482883/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Plato de la intro (`Story/Sfx/intro_plato`, 31-12-2026) | [«Plates Set Down», freesound_community, Pixabay](https://pixabay.com/sound-effects/household-plates-set-down-69502/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Coger el periódico y pasar la página (`Story/Sfx/paper_pickup`, `paper_turn`, 31-12-2026) | [«Rustling a newspaper», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-rustling-a-newspaper-66647/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Bolígrafo de la intro (`Story/Sfx/intro_boli`, 31-12-2026) | [«Pen Writing on Paper», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-pen-writing-on-paper-71212/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Timbre del teléfono (`Story/Sfx/intro_timbre`, 31-12-2026) | [«Sound Effect - Old Phone», ScottishPerson, Pixabay](https://pixabay.com/sound-effects/film-special-effects-sound-effect-old-phone-191761/), recortado | Licencia de contenido de Pixabay | No (opcional) | Ninguno |
| Descolgar el teléfono (`Story/Sfx/intro_descolgar`, 31-12-2026) | Generado por fran con ElevenLabs, recortado | Suscripción de pago de fran (según la memoria del proyecto): uso comercial permitido, atribución no obligatoria | No | Ninguno (conservar recibos) |
| Ruido de la línea del teléfono (`Story/Sfx/intro_linea`, 31-12-2026) | [«analog_phone_dial_tone», izafi, Pixabay](https://pixabay.com/sound-effects/film-special-effects-analog-phone-dial-tone-431301/), recortado y bajado | Licencia de contenido de Pixabay: uso y modificación libres | No | Ninguno |
| Resto de efectos (clics, interruptores, impactos…) | Kenney: «Impact Sounds», «RPG Audio», «Interface Sounds» (según `dead-frequency-web\CREDITOS.txt`) | CC0 | No (opcional) | Ninguno |
| `sfx\body_thud.wav` y ruidos sintetizados | Generados por script | Propios | No | Ninguno |
| Música del menú «Menu Arpeggio» y canción oculta «Colores Plasmados» | Del autor del juego | Propias | No | Ninguno |
| Sonidos rehechos el 29-12-2026 (`loop\buzz` y `Audio\sotano\*`) | Síntesis propia: `herramientas\sonido\hacer_sonidos.py`; `loop\buzz`, rehecho el 31-12-2026 con `zumbido_luz.py` | Propios | No | Ninguno |
| Sonidos del Operador (`Audio\operador`, 29-12-2026) | Síntesis propia (menos los cambiados el 31-12, en sus filas): `herramientas\sonido\operador.py` | Propios | No | Ninguno |
| Textura de desgaste (`Textures\Desgaste`) | Generada por script | Propia | No | Ninguno |
| Voces antiguas (menú, susurros `w_*_default` y llamadas fuera de la historia) | ElevenLabs, **plan de pago** (confirmado por fran el 03-12-2026); la voz de R. procesada después con `herramientas\voz_radio.py` | Uso comercial permitido; atribución no obligatoria | No | Ninguno (conservar recibos) |
| Voces de la historia (`voice`, `cintas`, `Story\Voice` y `Story\Comic\Voz`, 29-12-2026) y del código de audiencia (`voice\code_*`) | Piper, voz es_ES sharvard ([ficha](https://huggingface.co/rhasspy/piper-voices/tree/main/es/es_ES/sharvard/medium)) con `herramientas\voces` | CC BY 3.0 | Sí: citada en los créditos y en `ATRIBUCIONES.txt` | Bajo |
| Animatrónicos (`Characters\coro*.fbx`, `locutor.fbx`, `mascota.fbx`) | Generados con Meshy (IA), **plan de pago** (confirmado por fran el 03-12-2026), y riggeados por nosotros | Uso comercial permitido; atribución no obligatoria | No | Ninguno (conservar recibos) |
| El Operador (`Props\Operador`, 29-12-2026) | Modelo hecho por fran con Meshy (IA) y preparado con `herramientas\operador_meshy.py` (huesos de carretes, manivela, ojo y piloto) | Uso comercial permitido si se generó con el plan de pago; atribución no obligatoria | No | Ninguno (conservar recibos) |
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
