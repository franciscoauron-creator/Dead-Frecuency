# Cambio de sonidos

fran da un sonido nuevo para cada uno, de uno en uno y en este orden. Rutas dentro de `Assets\Resources\Audio` salvo que se diga otra. «Variantes» son los archivos que el juego alterna para que no suene repetido; basta con un sonido nuevo.

Aparte quedan las voces y la música propia de fran (menú y «Colores Plasmados»).

## Oficina y noches

| Nº | Sonido | Archivos | Variantes | Estado | Origen del nuevo |
|---|---|---|---|---|---|
| 1 | Puerta de la oficina al cerrarse | sfx/door_close | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Closing large metal door-001», AudioPapkin, Pixabay](https://pixabay.com/sound-effects/film-special-effects-closing-large-metal-door-001-326819/); solo el principio (1,4 s) |
| 2 | Puerta de la oficina al abrirse | sfx/door_open | 1 | Cambiado el 31-12 (sin oír en el juego) | [El mismo archivo del 1](https://pixabay.com/sound-effects/film-special-effects-closing-large-metal-door-001-326819/), desde el segundo 3 |
| 3 | Botón de la luz del pasillo: un clic al pulsar y otro al soltar | sfx/light_press, sfx/light_release (nuevos) | 2 | Cambiado el 31-12 (código sin compilar ni probar en el juego) | [«Click 004», SoundReality, Pixabay](https://pixabay.com/ru/sound-effects/%D0%BA%D0%B8%D0%BD%D0%BE-%D0%B8-%D1%81%D0%BF%D0%B5%D1%86%D1%8D%D1%84%D1%84%D0%B5%D0%BA%D1%82%D1%8B-click-004-610995/); primer clic y segundo clic |
| 4 | Zumbido de la luz del pasillo (bucle; también en el panel de cámaras, los fusibles y la noche 3) | loop/buzz | 1 | Rehecho el 31-12 (pendiente de que fran lo oiga) | Síntesis propia, a petición de fran: `herramientas/sonido/zumbido_luz.py` |
| 5 | Ambiente de la oficina: lluvia desde dentro (bucle) y truenos al azar | loop/ambience · Story/Sfx/ambience · sfx/trueno_0..2 (nuevos) | 4 | Cambiado el 31-12 (código sin compilar ni probar en el juego). El vídeo de la noche 9 conserva el fondo anterior (Story/Sfx/fondo_electrico) | [«Relaxing Rain 3», DRAGON-STUDIO](https://pixabay.com/sound-effects/nature-relaxing-rain-3-364446/) y [«Thunder 01», freesound_community](https://pixabay.com/sound-effects/nature-thunder-01-40243/), Pixabay; `herramientas/sonido/lluvia_oficina.py` |
| 6 | Monitor de cámaras: estática de fondo y cambio de canal | loop/estatica_camaras, sfx/canal_0..4 (nuevos) | 6 | Cambiado el 31-12 (código sin compilar ni probar en el juego) | [«Old TV with bad signal, static, changing channels», ArtificiallyInspired, Pixabay](https://pixabay.com/sound-effects/film-special-effects-old-tv-with-bad-signal-static-changing-channels-577996/); `herramientas/sonido/tele_camaras.py` |
| 7 | Interferencias de cámara y radio | sfx/glitch_0..3 | 4 | Cambiado el 31-12 (sin oír en el juego) | [«Glitch transition SFX», khemrajdotin, Pixabay](https://pixabay.com/sound-effects/film-special-effects-glitch-transition-sfx-182152/); cuatro recortes |
| 8 | Estática de la radio, el menú, los vídeos y las noches 3, 5, 7, 8 y 9 (bucle; la de las cámaras ya va en el 6) | loop/static · Menu/Sfx/static · Story/Sfx/static | 1 | Cambiado el 31-12 (sin oír en el juego) | [«AM radio static», freesound_community, Pixabay](https://pixabay.com/sound-effects/am-radio-static-60183); `herramientas/sonido/estatica_radio.py` |
| 9 | Teclas: al abrir las cámaras, botones del menú y ordenador de la noche 7 | sfx/click_0..4 · Menu/Sfx · Story/Sfx | 5 | Cambiado el 31-12 (sin oír en el juego) | [«mouse button click», sarthakraj_308, Pixabay](https://pixabay.com/sound-effects/film-special-effects-mouse-button-click-308449/); cinco clics |
| 10A | Subir y bajar el monitor | sfx/monitor_sube, monitor_baja | 2 | Cambiado el 31-12 (sin oír en el juego) | [«CRT computer monitor startup», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-crt-computer-monitor-startup-100657/) al subir; [«TV Shutdown», DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/film-special-effects-tv-shutdown-386167/) al bajar |
| 10B | Panel de cámaras de la espalda: palanca, botones, cámara que cae y cámara que vuelve | sfx/panel_palanca, panel_boton, panel_cae, panel_vuelve, panel_suelta | 5 | Cambiado el 31-12 (sin oír en el juego) | [«Switch», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-switch-150130/); la primera parte al pulsar (y cuando una cámara cae o vuelve) y la segunda al soltar |
| 10C | Poner y parar la cinta (noche 8) | sfx/cinta_pone, cinta_para | 2 | Cambiado el 31-12 (sin oír en el juego) | [«Tape Player Sounds», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-tape-player-sounds-90780/); meter la cinta y tecla al ponerla, el mismo motor frenándose poco a poco al cambiar de cara y al final |
| 10D | Cortar y volver a dar una fase (noche 7) | sfx/fase_corta, fase_vuelve | 2 | Aplazado el 31-12: fran va a rediseñar la noche 7 (se queda el sonido viejo) | |
| 10E | Sacar y guardar el walkie (noches 3 y 5) | sfx/walkie_saca, walkie_guarda | 2 | Cambiado el 31-12 (sin oír en el juego). Guardarlo, aprobado por fran; sacarlo, a falta de que fran lo oiga | Al sacarlo, dos tonos propios (`herramientas/sonido/pitido_walkie.py`), en lugar de «nextel-walkie-talkie.mp3» de fran, sin licencia clara y guardado fuera del juego. Al guardarlo, pitido de tono fijo rehecho por nosotros a la altura del suyo y un clic flojo (el de soltar la luz) |
| 10F | Hoja que sale de la impresora (noche 7) | sfx/impresora_hoja | 1 | Aplazado el 31-12: fran va a rediseñar la noche 7 (se queda el sonido viejo) | |
| 10G | Volver atrás en el menú y pasar página en la historia | Menu/Sfx/toggle_0..1, Story/Sfx/toggle_0..1 | 2 | Cambiado el 31-12 (sin oír en el juego) | [«Computer Mouse Click 02», Universfield, Pixabay](https://pixabay.com/sound-effects/film-special-effects-computer-mouse-click-02-383961/); el mismo clic para las dos cosas |
| 11 | Aviso de llamada de R. | sfx/incoming | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Philippines EAS Alarm», JeremayJimenez, Pixabay](https://pixabay.com/sound-effects/film-special-effects-philippines-eas-alarm-philippines-427006/); un solo pitido de 0,6 s |
| 12 | Pitido de acople (micrófono) | sfx/feedback | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Microphone feedback», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-microphone-feedback-67484/); el acople del segundo 39,5 |
| 13 | Fusible que salta | sfx/fuse_pop, fuse_pop_1 | 2 | Cambiado el 31-12 (sin oír en el juego) | [«Welding Torch Multiple», u_xg7ssi08yr, Pixabay](https://pixabay.com/sound-effects/technology-welding-torch-multiple-411745/); los chispazos del segundo 20,7 y del 29,4, que se alternan al azar |
| 14 | Fusible rearmado | sfx/fuse_on | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Luz fluorescente (corto)», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-luz-fluorescente-corto-81455/); 5 segundos, con el zumbido desvaneciéndose (la cola se corta si se rearma otro) |
| 15 | Apagón | sfx/powerdown | 1 | Cambiado el 31-12 (sin oír en el juego) | [«065382_Machine Shutdown», freesound_community, Pixabay](https://pixabay.com/sound-effects/technology-065382-machine-shutdown-87410/); con más graves. Ojo: el original trae los dos canales en contrafase, usar solo uno |
| 16 | Campanilla de acierto y de las 6:00 | sfx/chime (6:00), sfx/acierto | 2 | Cambiado el 31-12 (sin oír en el juego) | [«Clock Strike», freesound_community, Pixabay](https://pixabay.com/sound-effects/household-clock-strike-53739/) a las 6:00, 12,5 s desde el segundo 22,6; [«Correct», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-correct-38597/) al acertar. La caja de Kila lejana va ahora con el 29 |
| 17 | Sintonía corta (combate) | sfx/jingle | 1 | No hace falta: se quita la pelea (31-12) | |
| 67 | Encendido y apagado de las luces de la noche 8 y parpadeo de la luz del pasillo que se enciende sola, y chasquido de los fluorescentes que parpadean | sfx/light_on, sfx/fluorescente_tic, sfx/sala_luz_apaga | 3 | Pendiente | |
| 68 | Girarte en las noches 3, 5, 7 y 9 | sfx/cam_0..2 | 3 | Pendiente | |

## Enemigos y sustos

| Nº | Sonido | Archivos | Variantes | Estado | Origen del nuevo |
|---|---|---|---|---|---|
| 18 | Pasos de los enemigos por el pasillo | sfx/step_A_0..2 | 3 | Cambiado el 31-12 (sin oír en el juego) | [«Giant Robot Footsteps in Cave», Kuzu420, Pixabay](https://pixabay.com/sound-effects/film-special-effects-giant-robot-footsteps-in-cave-199854/); tres pisadas a 1,5 de velocidad. En la intro (Story/Sfx/step_A_0..2) andan los zapatos de Mikel, número 35 |
| 19 | Golpes fuertes en la puerta | sfx/bang_0..2 | 3 | Cambiado el 31-12 (sin oír en el juego) | [«Large Metal Gate Door Knocking», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-large-metal-gate-door-knocking-544742/); tres golpes con casi todo el eco quitado |
| 20A | Toques en la puerta | sfx/knock_0..1 | 2 | Cambiado el 31-12 (sin oír en el juego) | [«Hitting Metal», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-hitting-metal-31859/); el golpe del segundo 4,7, tres toques flojos |
| 20B | Pasos de Kila | sfx/kila_paso_0..32, kila_correteo | 34 | Cambiado el 31-12 (sin oír en el juego) | [«19. Pasos niña ver2», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-19-pasos-ni%C3%B1a-ver2-29199/); las 33 pisadas del archivo entero, en su orden y sin quitarles el retumbe (pedido por fran), una por paso, y un correteo corto al saltar de fila (noche 5) y al girarse (noche 8) |
| 21 | Golpe metálico lejano | sfx/metal_hit_0..2 | 3 | Cambiado el 31-12 (sin oír en el juego) | [«Metal Hit Sound Effect», 11325622, Pixabay](https://pixabay.com/sound-effects/film-special-effects-metal-hit-sound-effect-241374/), [«Metal Punch», Universfield, Pixabay](https://pixabay.com/sound-effects/film-special-effects-metal-punch-142334/), [«Hit Metal Pipe», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-hit-metal-pipe-399088/); uno por variante, amortiguados y con eco |
| 22 | Golpe de tensión al ver a alguien | sfx/sting | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Metal Boom», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-metal-boom-651345/), primeros 4,6 s, final difuminado |
| 23 | Susto del Locutor | sfx/stinger_locutor | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Male Screaming Audio HD», Virtual_Vibes, Pixabay](https://pixabay.com/sound-effects/people-male-screaming-audio-hd-379384/); segundo grito, pasado por un altavoz reventado (`herramientas/sonido/susto_locutor.py`). Subido mucho a petición de fran; lo demás se calla 1,8 s (`Susto.cs`) |
| 24 | Susto de Kila | sfx/stinger_mascota | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Terror scream: grito terror», freesound_community, Pixabay](https://pixabay.com/sound-effects/horror-terror-scream-grito-terror-101302/); más agudo y como de juguete roto, con caja de música propia al final (`herramientas/sonido/susto_kila.py`). Subido mucho a petición de fran; lo demás se calla 1,8 s (`Susto.cs`) |
| 25 | Susto del Coro | sfx/stinger_coro | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Crowd Shouting», freesound_community, Pixabay](https://pixabay.com/sound-effects/people-crowd-shouting-6325/); tres capas afinadas en un acorde disonante, con eco (`herramientas/sonido/susto_coro.py`). Al mismo nivel que el 23 y el 24 |
| ~~26~~ | ~~Grito de reserva~~ | sfx/scream | 1 | No hace falta: solo suena en el combate, que se quita | |
| 27 | Canto corto del Coro | sfx/coro_canto | 1 | Se queda el actual, por decisión de fran (31-12) | Propio: voces sintetizadas por código (`dead-frequency-web/audio/build_audio.py`), sin material de terceros |
| 28 | Canto gregoriano del Coro (bucle) | loop/coro_gregoriano | 1 | Se queda el actual, por decisión de fran (31-12) | Propio: voces sintetizadas por código (`dead-frequency-web/audio/build_audio.py`), sin material de terceros |
| 29 | Caja de música de Kila (bucle) y la lejana de la oficina | loop/musicbox, sfx/caja_lejos | 2 | Cambiado el 31-12 (sin oír en el juego) | [«Scary Music Box (Untuned)», DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/horror-scary-music-box-untuned-427401/); bucle de 18,9 s unido donde la melodía respira; la lejana, del 4,3 al 6,7 |
| 30 | Puñetazos del combate | sfx/punch_0..4 | 5 | No hace falta: se quita la pelea (31-12) | |

## El Operador

| Nº | Sonido | Archivos | Variantes | Estado | Origen del nuevo |
|---|---|---|---|---|---|
| 31 | Motor de la cámara de cine (bucle) | operador/rollo | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Super 8 Camera Roll (GAF ST-802)», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-super-8-camera-roll-gaf-st-802-92352/); limpio, más lento y con cuerpo (`herramientas/sonido/rollo_operador.py`) |
| 32 | Enfoque del objetivo | operador/enfoque | 1 | Cambiado el 31-12 (sin oír en el juego) | [«camara objetivo», u_5bi7f44vcf, Pixabay](https://pixabay.com/sound-effects/technology-camara-objetivo-292229/); del segundo 3,3 al 5,8, limpio |
| 33 | Corte de la cámara y fallo de fondo al mirar una cámara que no funciona | operador/corte, loop/camara_caida (nuevo) | 2 | Cambiado el 31-12 (código sin compilar ni probar en el juego) | [«Glitch Effect 3», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-glitch-effect-3-530928/); corte: 0,8 s de la primera ráfaga; fondo: bucle de 8 s, menos agudo y bajo |
| 34 | Pasos del Operador | operador/paso_d_0..5 | 6 | Cambiado el 31-12 (código sin compilar ni probar en el juego) | [«Creepy Distant Footsteps», DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/film-special-effects-creepy-distant-footsteps-482883/); seis pisadas que se alternan, lejanas y con eco de pasillo (`herramientas/sonido/pasos_operador.py`). Solo suenan mientras anda por los pasillos (CAM 3A, izquierda; CAM 4A, derecha), lo tengas o no en el monitor; en las salas, no. Ya no cojea (fran, 31-12): un paso cada 0,65 s, las dos piernas igual, sin tardar más en llegar |

## Tus pasos

| Nº | Sonido | Archivos | Variantes | Estado | Origen del nuevo |
|---|---|---|---|---|---|
| 35 | Pasos en baldosa (andar y parar/girar) y pasos de la intro | sfx/pasos/tile_0..8, tile_r0..5 · Story/Sfx/step_A_0..2 | 15 | Cambiado el 31-12 (sin oír en el juego) | [«Pasos (steps)», freesound_community, Pixabay](https://pixabay.com/sound-effects/household-pasos-steps-40285/), con `herramientas/sonido/pasos_mikel.py`; tal cual (con el 35 van también los pasos de la intro) |
| 36 | Pasos en madera | sfx/pasos/wood_0..8, wood_r0..5 | 15 | Cambiado el 31-12 (sin oír en el juego) | [«Pasos (steps)», freesound_community, Pixabay](https://pixabay.com/sound-effects/household-pasos-steps-40285/), con `herramientas/sonido/pasos_mikel.py`; más cálidas |
| 37 | Pasos en moqueta | sfx/pasos/carpet_0..8, carpet_r0..5 | 15 | Cambiado el 31-12 (sin oír en el juego) | [«Pasos (steps)», freesound_community, Pixabay](https://pixabay.com/sound-effects/household-pasos-steps-40285/), con `herramientas/sonido/pasos_mikel.py`; apagadas y cortas |

## Intro y vídeos

| Nº | Sonido | Archivos | Variantes | Estado | Origen del nuevo |
|---|---|---|---|---|---|
| 38 | Cocina de fondo (bucle) | Story/Sfx/intro_cocina | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Room tone cocina», freesound_community, Pixabay](https://pixabay.com/sound-effects/city-room-tone-cocina-24308/); bucle de 30 s (segundos 5 a 35), volumen igualado al anterior |
| 39 | Plato en la mesa | Story/Sfx/intro_plato | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Plates Set Down», freesound_community, Pixabay](https://pixabay.com/sound-effects/household-plates-set-down-69502/); un solo plato, el del segundo 5,3 |
| 40 | Coger el periódico | Story/Sfx/paper_pickup | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Rustling a newspaper», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-rustling-a-newspaper-66647/); segundos 5,1-6,5 y 2,6-3,9 |
| 41 | Pasar la página | Story/Sfx/paper_turn | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Rustling a newspaper», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-rustling-a-newspaper-66647/); segundos 10,1-11,5 y 14,9-16 |
| 42 | Bolígrafo escribiendo | Story/Sfx/intro_boli | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Pen Writing on Paper», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-pen-writing-on-paper-71212/); dos trozos que cuadran con lo que se ve escribir (24,2-25,7 y 26,1-29), 5 s, bajo |
| 43 | Timbre del teléfono | Story/Sfx/intro_timbre | 1 | Cambiado el 31-12 (código sin compilar ni probar en el juego) | [«Sound Effect - Old Phone», ScottishPerson, Pixabay](https://pixabay.com/sound-effects/film-special-effects-sound-effect-old-phone-191761/); un timbrazo de 2,4 s que calla al descolgar |
| 44 | Descolgar el teléfono | Story/Sfx/intro_descolgar | 1 | Cambiado el 31-12 (sin oír en el juego) | Archivo de fran, generado con ElevenLabs («Vintage phone receiver lifted from its cradle…»); recortado |
| 45 | Ruido de la línea telefónica (bucle) | Story/Sfx/intro_linea | 1 | Cambiado el 31-12 (sin oír en el juego) | [«analog_phone_dial_tone», izafi, Pixabay](https://pixabay.com/sound-effects/film-special-effects-analog-phone-dial-tone-431301/); bucle de 8 s, 14 dB más bajo que el anterior |
| 46 | Buzón | Story/Sfx/intro_buzon | 1 | Cambiado el 31-12 (sin oír en el juego) | [«checking the mailbox, metal box», freesound_community, Pixabay](https://pixabay.com/sound-effects/film-special-effects-checking-the-mailbox-metal-box-35619/); segundos 5,1 a 7 |
| 47 | Llavero | Story/Sfx/intro_llavero | 1 | Cambiado el 31-12 (sin oír en el juego) | [«LLaves/keys», Ellvdr, Pixabay](https://pixabay.com/sound-effects/film-special-effects-llaveskeys-338166/); segundos 0,7 a 1,4 |
| 48A | Puerta de la madre al cerrarse, con su golpe (intro 62,0) | Story/Sfx/intro_puerta_madre | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Door Closing 2», SoundReality, Pixabay](https://pixabay.com/sound-effects/door-closing-2-455060/) (el golpe, que cae en 63,85) y [«chirrido de puerta», JasperDido, Pixabay](https://pixabay.com/sound-effects/household-chirrido-de-puerta-335976/) (el chirrido, segundos 9,1 a 10,9) |
| 48B | Puerta de la emisora al abrirse, dos hojas (intro 78,5; unos 2,4 s) | Story/Sfx/door_creak | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Opening Door», DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/film-special-effects-opening-door-450444/); más lento (2,5 s) y un poco más grave |
| 49 | Golpes en la puerta que no abre (vídeo de antes de la noche 5; ya no suena en la intro) | Story/Sfx/intro_portazo | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Cerrar puerta», freesound_community, Pixabay](https://pixabay.com/sound-effects/household-cerrar-puerta-81438/); solo el golpe, con más graves y un poco de eco |
| 50 | Llave en la cerradura | Story/Sfx/intro_llave | 1 | Cambiado el 31-12 (sin oír en el juego) | [«Locked Door (1)», Yodguard, Pixabay](https://pixabay.com/sound-effects/film-special-effects-locked-door-1-540169/); repartido: la llave entra (74,7 a 75,2) y el cerrojo cede (76,6) |
| 51 | Lluvia en la calle (bucle) | Story/Sfx/street_rain | 1 | Cambiado el 01-01 (sin oír en el juego). En la intro, la lluvia solo en la calle, a 0,35 y entrando en 2 s; dentro de casa no suena (fran, 01-01): lo aplica la intro nueva en IntroDirector | La misma lluvia del 5 sin apagar: [«Relaxing Rain 3», DRAGON-STUDIO, Pixabay](https://pixabay.com/sound-effects/nature-relaxing-rain-3-364446/); bucle de 18 s |

## Sótano y El Oyente

| Nº | Sonido | Archivos | Variantes | Estado | Origen del nuevo |
|---|---|---|---|---|---|
| 52 | Ambiente del sótano (bucle) | sotano/ambiente | 1 | Aplazado: fran se salta el sótano (01-01) | |
| 53 | Pasos de El Oyente | sotano/paso_0..4 | 5 | Aplazado: fran se salta el sótano (01-01) | |
| 54 | Nudillos de El Oyente | sotano/nudillos_0..3 | 4 | Aplazado: fran se salta el sótano (01-01) | |
| 55 | Tropiezo | sotano/tropiezo_0..1 | 2 | Aplazado: fran se salta el sótano (01-01) | |
| 56 | Pisar cristales | sotano/cristales_0..2 | 3 | Aplazado: fran se salta el sótano (01-01) | |
| 57 | Gotas de agua | sotano/gota_0..3 | 4 | Aplazado: fran se salta el sótano (01-01) | |
| 58 | Radio del sótano (bucle) | sotano/radio | 1 | Aplazado: fran se salta el sótano (01-01) | |
| 59 | Grito de El Oyente | sotano/grito | 1 | Aplazado: fran se salta el sótano (01-01) | |

## Hechos por código (no tienen archivo; al cambiarlos hay que tocar el código)

| Nº | Sonido | Archivos | Variantes | Estado | Origen del nuevo |
|---|---|---|---|---|---|
| 60 | Cinta policial al romperse | sfx/cinta_rasga_0..2 (nuevos; los pone PoliceTape.cs) | 3 | Cambiado el 01-01 (código sin compilar ni probar en el juego) | [«Duct Tape Rip», kai_audio, Pixabay](https://pixabay.com/sound-effects/duct-tape-rip-471490/); tres desgarros distintos, por turnos |
| 61 | Pantalla de carga (bucle) | loop/pantalla_carga (nuevo; lo pone LoadingScreen.cs) | 1 | Cambiado el 01-01 (código sin compilar ni probar en el juego) | [«Tape Noisy», SoundReality, Pixabay](https://pixabay.com/sound-effects/film-special-effects-tape-noisy-367658/); bucle de 15 s, muy bajo |
| 62 | Pitido del walkie (noche 3) | ArchivoNight.cs | 1 | Se queda como está (fran, 01-01) | síntesis propia |
| 63 | Cortina del Coro al abrirse y al cerrarse (noches 3 y 5) | sfx/cortina_abre, cortina_cierra (nuevos; los ponen ArchivoNight.cs y DirectoNight.cs) | 2 | Cambiado el 01-01 (código sin compilar ni probar en el juego) | [«Curtain Closing», usuario 49603404, Pixabay](https://pixabay.com/sound-effects/film-special-effects-curtain-closing-323254/); al abrir, más lenta y algo más grave |
| 64A | Aplausos de la noche 5: al acabar una parte y al ganar | sfx/aplausos_tramo, aplausos_final (nuevos; los pone DirectoNight.cs) | 2 | Cambiado el 01-01 (código sin compilar ni probar en el juego) | Al acabar una parte, [«aplausos», susan-lu4esm, Pixabay](https://pixabay.com/sound-effects/people-aplausos-433039/); al ganar, [«Applause, cheer», Driken5482, Pixabay](https://pixabay.com/sound-effects/people-applause-cheer-236786/) |
| 64B | Aplausos de la noche 8: el público del Estudio A (siempre iguales) y los de las grabaciones del ordenador | voice/n8_em_aplausos_iguales, n8_em_aplausos | 2 | Hecho el 01-01; falta ponerlo en la rama de la noche 8 nueva (688d1j) | [«Applause, Clap, Clapping», vvqne, Pixabay](https://pixabay.com/sound-effects/people-applause-383901/) |
| 65 | Goteo (noche 8) | sfx/gota_n8_0..7 (nuevos; los pone N8Drips.cs) | 8 | Cambiado el 01-01 (código sin compilar ni probar en el juego) | [«Cave Water Dripping», ZenoSounds, Pixabay](https://pixabay.com/sound-effects/film-special-effects-cave-water-dripping-625149/) (0 a 4) y [«Water drops_low», Secondhand_Sounds, Pixabay](https://pixabay.com/sound-effects/water-drops-low-625456/) (5 a 7) |
| 66 | Música del combate | BattleMusic.cs | 1 | No hace falta: se quita la pelea (31-12) | |
