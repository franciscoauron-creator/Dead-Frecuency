---
actualizado: 2027-01-01
tags: [pruebas]
---
# Pruebas

Vuelve al [[00 Índice]] · [[Estado del proyecto]]

## Compilar
```powershell
& 'D:\Juego de cloud\herramientas\u.ps1' -Methods 'DeadFrequencyBuild.BuildWindows' -Tag 'nombre'
```
El log queda en `dead-frequency-unity\Logs\hdrp\<tag>_DeadFrequencyBuild.BuildWindows.log`. Si aparece «error CS», no hay build. Tarda entre 1 y 7 minutos.

## Intro larga con los cuatro arreglos de fran (2-1-2027, tarde)
`Build\IntroLarga` compilada de nuevo con la película corregida (pan, tejados, teléfono, paraguas). Todo automático, **sin jugar a mano ni oír**, 13 pruebas, 0 fallos y 0 excepciones: `intro`, `mandos`, noche 1 (reposo, controles, ataque, victoria), `n2_noche`, `n3_archivo`, `n4_noche`, `n5_noche`, `n5_onair`, `n5_directo` y `peliculas`.
- Repaso de los 1.323 fotogramas regrabados: salto medido entre todos los seguidos y mirados a ojo uno de cada 8 (uno de cada 2 a 4 donde hay movimiento). Sin fallos.
- El vídeo del juego y el del proyecto son el mismo archivo (sha256 `6e22d880…`).

## Intro larga con el letrero del vestíbulo corregido (2-1-2027, mediodía)
`Build\IntroLarga` compilada de nuevo, con el casillero de recepción arreglado en Paseo y Noche. Todo automático, **sin jugar a mano ni oír**, 17 pruebas, 0 fallos y 0 excepciones.
- `intro` 3, `peliculas` 9, `interludios` 33, menú 6, mandos 40, `n1_reposo` 1, `n1_controles` 28, `n1_ataque` 4, `n1_victoria` 4, `n2_noche` 5, `n3_archivo` 16, `n4_noche` 5, `n5_noche` 5, `n5_onair` 20, `n5_directo` 11, `puertas` 22, `coro_salas` 21. El probador no se ha repetido.
- El vídeo del juego y el del proyecto son el mismo archivo (sha256 `82994e77…`).

## Intro larga con la cocina corregida (2-1-2027, madrugada)
Misma versión `Build\IntroLarga` con solo el vídeo cambiado (copiado a mano al juego ya compilado, sin recompilar: Unity sin licencia; el código no ha cambiado). Todo automático, **sin jugar a mano ni oír**, 0 fallos y 0 excepciones a la primera.
- `intro` 3, `peliculas` 9, `interludios` 33, menú 6, mandos 40, `n1_reposo` 1, `n1_controles` 28, `n1_ataque` 4, `n1_victoria` 4, `n2_noche` 5, `n3_archivo` 16, `n4_noche` 5, `n5_noche` 5, `n5_onair` 20, `n5_directo` 11. El probador no se ha repetido.
- El vídeo del juego y el del proyecto son el mismo archivo (sha256 `d23a0028…`).

## Intro larga (1-1-2027, noche)
Versión `Build\IntroLarga` (en `D:\Juego de cloud - sonidos`). Todo automático, **sin jugar a mano ni oír**, 0 excepciones.
- Pasan: `intro` 3 (18 planos, 2 paradas con clic, 12 voces y 16 sonidos), `peliculas` 9, `interludios` 33, menú 6, mandos 40, `n1_reposo` 1, `n1_controles` 28, `n1_ataque` 4, `n1_victoria` 4, `n2_noche` 5, `n3_archivo` 16, `n4_noche` 5, `n5_noche` 5, `n5_onair` 20 y `n5_directo` 11.
- `n5_noche`: la primera vez, con tres juegos a la vez, el bot murió; repetida a solas, 5 de 5.
- Probador: `llegada` 4 (del vestíbulo a la oficina andando) e `intro` 6, sin hallazgos. `intro`, mandos y las noches 1 a 5 se repitieron con la versión final; `peliculas`, `interludios`, menú y `llegada` son de antes de la sombra de los rótulos, lo único que cambió.
- El vestíbulo del final de la película coincide con el del juego (capturas aclaradas).
- Un tirón de 215 ms a los 8,7 s, mientras carga el mapa de fondo.

## Noche 8 con butacas, brazo, pasillo y minijuego (1-1-2027, tarde)
Versión `Build\Noche8Butacas`. Todo automático, **sin jugar a mano**, 0 excepciones. Las pruebas usan la partida aparte.
- Pasan: mandos 40, `n1_controles` 28, `n1_ataque` 4, `n1_victoria` 4, `n2_noche` 5, `n3_archivo` 16, `n5_noche` 5, `n5_onair` 20, `n5_directo` 11, `operador_n5` 17, `coro_salas` 21, `peliculas` 9, `cadena` 10.
- Noche 8 por partes: `n8_puestos` 27, `n8_kila` 13, `n8_oscuras` 6, `n8_puerta` 5, `n8_letrero` 2, `n8_techo` 1, `n8_kilos` 15, `n8_bosque` 14, `n8_locutor` 8, `n8_coro` 9, `n8_noche` 11, `n8_lejos` 11.
- `n4_noche`: la primera vez el bot murió por apagón (Kila). Repetida: con tres ventanas gana 5 de 6; de una en una, 4 de 4. Es azar del bot, no un fallo.
- Lámpara de pie de la oficina: `puertas` 22, `panel` 50, `oscuras` 7, `panel_paseo` 11. No tapa las puertas ni el cuadro de detrás.
- Noches que faltaban: `n6_control` 28, `n7_transmisor` 37, `n9_antena` 23, `n10_jefe` 15.
- `n10_noche`: de una en una gana 2 de 4, como antes; las dos perdidas, por el Locutor. Además perdió las dos de la primera tanda.
- Nuevas: `butacas` (7; la CAM 1A con las viejas y las nuevas) y `retoques` (10; butacas, pasillo y mano en el paseo). Solo valen con `-Paralelo 1`. FPS con viejas y nuevas: CAM 1A 102 y 101; de frente 120 y 120 (el tope); desde el pasillo central 108 y 105.
- No comprobado a ojo: que nadie roce una butaca al pasar. Se apoya en que ocupan lo mismo que las viejas y los caminos no cambian.

## Kila y la miel en las noches 6, 7 y 8 (1-1-2027)
Todo automático, **sin jugar ni escuchar a mano**, 0 excepciones. Compiló a la primera.
- Versión final: `n8_bosque` 14 (a solas y con sonido), `n6_control` 28, `n7_transmisor` 37 y `cadena` 10. Con la primera versión: mandos 40 (incluye la libreta), `n8_kilos` 15, `n8_noche` 11 y `sombra_2` 22; no se repitieron tras los arreglos.
- Con tres juegos a la vez, `n8_bosque` (el número se vio 3,5 s, tope 3,4) y `n6_control` (el bot no encontró el tarro en 120 s) fallaron un punto cada una; a solas pasan.
- Fallos de las pruebas, no del juego: `n8_bosque` miraba si volvía el sonido con el silenciador puesto (ahora eso solo se mira con sonido) y en `cadena` el bot nunca llegaba a abrir el minijuego.
- Corregido en el juego: quedaba un reflejo del cristal con la pantalla a oscuras, la hoja impresa de la 7 tenía la letra doble y el icono de Kila pisaba su nombre.
- Probador: noches 6 (5) y 7 (9) ganadas a la primera, sin atascos en el ordenador; un tirón de 133 ms en la 7.

## Puerta de la noche 8 (1-1-2027, 17:30)
Versión `Build\Noche8Puerta` (`75af206`), en el lanzador. `n8_puerta` 5 y `n8_noche` 11, sin fallos ni excepciones. Automático, **sin jugar ni escuchar a mano**; no se han pasado las demás.

## Sonidos nuevos con la noche 8 (1-1-2027)
Todo automático y en silencio, **sin jugar ni escuchar a mano**, sin excepciones.
- `0d0f8a2`, 25 pruebas de tres en tres: 22 en verde a la primera. `operador_suelto`, `operador_1` y `n8_kila` fallaron un punto cada una y pasaron a solas.
- `001177c`: mandos 40, menú 6, `cadena` 16, `panel` 50 y `n8_kila` 13 (esta, a solas).
- `n8_kila` falla en «se queda clavada en Mikel» con varios juegos a la vez. Parece la espera fija de `SalaControlTest` (con menos de unos 35 fps no llega), no el juego; sin corregir.
- Operador: 385 pasos, patinazo 0,0 cm; en capturas va derecho. Falta verlo en movimiento.
- Partida aparte comprobada: con una prueba abierta se cambió a mano la partida de fran y la prueba, que guardó 9 veces los ajustes gráficos, no la pisó.

## Noche 8, ajustes de fran (1-1-2027)
Compilada en la copia 1.3; todo automático, **sin jugar a mano**, 0 errores en el registro.
- Noche 8: `n8_noche` 12, `n8_puestos` 27, `n8_anim` 15, `n8_kilos` 15, `n8_kila` 13, `n8_coro` 9, `n8_locutor` 8, `n8_oscuras` 6, `n8_puerta` 5, `n8_letrero` 2 y `n8_techo` 1, sin fallos. `n8_kilos`, `n8_coro`, `n8_locutor` y `n8_puerta` se pasaron antes de los últimos cambios de mano, luz y letrero.
- Otras: mandos 40 y `n5_directo` 11 (Kila de siempre), sin fallos.
- `n8_puestos` fallaba en «se rearma en el ordenador»: el bot esperaba 6 s y la luz tarda ahora 8. Era la prueba, no el juego.
- `n8_letrero` es nueva: fotos del letrero y de la cuenta en 16:9, 16:10, 21:9 y 4:3.

## Versión 1.3 (31-12, 21:00)
Compilada con `compilar_publica.ps1` (sin DLSS) en `D:\Juego de cloud - v1.3\dead-frequency-unity\Build\WindowsPublica`; resultados en `Pruebas_integracion\v1.3` de esa copia. **Todo automático y sin sonido; nada jugado a mano.**

- Batería completa: 48 de 50 pruebas en verde (`coroentra`, al repetirla a solas); las otras dos, `n10_noche` y `sotano`, abajo. mandos 40, menú 6, intro 3, créditos, interludios 33, películas 9, muerte 71, noches 1 a 9, `n10_jefe` 15, sombra 22/21/21, `coroentra` 20, `panel` 50, `oscuras` 7, `n8_cabina` 48, `oyente` 11, `deforma` 9 y `cadena` 13.
- `n10_noche` (el bot juega la 10 entera): gana 2 de 4 a solas con la versión final; antes de corregir el error perdió 2 de 2 (una con otros dos juegos a la vez). En versiones anteriores ganaba 5 de 8.
- `sotano`: 16 de 17, 15 de 17 y 17 de 17. Falla algo distinto cada vez (cables 125° con tope 120°; te atrapa antes de revisar un escondite). Solo se abre con `-dfpruebas`.
- Fallo corregido: excepción en `AnimatronicPresenter.Desliza` cuando al Coro le cambiaban de sala a media salida. No ha vuelto a salir.
- Fps sin DLSS a 1920×1080 (RTX 4060 Ti, tope 120): oficina 118 de media, cámaras 113 a 120, noche 8 de 108 a 111, sótano 120.
- Tras la batería solo cambió `AnimatronicPresenter`; se repitieron `coroentra`, `panel`, `sombra_4`, mandos, `n4_noche`, menú y `cadena`. Del zip extraído se han probado menú, `n8_cabina`, `oyente` y `fps`.
- Probador con el juego sacado del zip: `intro` 6, `llegada` 4, `monitor` 2 y noches 3, 6, 7, 8 y 9 enteras, entrando andando y ganadas a la primera; 0 fallos.
- El zip se hace con los nombres de las carpetas, no con `.`: con `.` el Explorador de Windows lo enseña vacío. Comprobado con `Expand-Archive`.

## Pasar las pruebas
```powershell
& 'D:\Juego de cloud\herramientas\run_tests.ps1'
```
Lanza el exe de `Build\Windows` una vez por prueba. Cada prueba deja `estado.txt`, `player.log` y sus capturas en `dead-frequency-unity\Pruebas_integracion\<prueba>\`. El límite es de 7 minutos por prueba. Con `-Paralelo 3` (lo normal) cada ventana se coloca en su hueco de la pantalla principal, sin taparse (`herramientas\ventanas.ps1`, 30-12, lo pidió fran); tres es el tope por la memoria de la gráfica. No pasar dos lanzadores a la vez: se pisarían la copia de la partida.

**Partida aparte (1-1-2027, pedido para que fran pueda jugar mientras tanto):** las pruebas ya no escriben en la partida de fran. Guardan en claves acabadas en «.prueba» (`PartidaAparte.cs`), que `run_tests.ps1` borra al empezar y al acabar. Vale para los juegos compilados desde esta versión (llevan `StreamingAssets\partida_aparte.txt`). Con uno anterior el script avisa: usa la partida de fran y no debe jugar hasta que acabe.

| Prueba | Argumentos | Qué mira |
|---|---|---|
| mandos | `-dfmode mandos` | botones físicos, apuntar con el ratón, contornos, fusibles al 55 % y al 75 % |
| n1_reposo | `-dfmode reposo` | consumo en reposo |
| n1_controles | `-dfmode controles` | puertas, luces, cámaras, CAM 6, radio, REPELER |
| n1_ataque | `-dfmode ataque` | ataque del Locutor y GAME OVER |
| n1_victoria | `-dfmode victoria` | llegar a las 6 AM |
| n2_noche | `-dfnight 2 -dfmode noche` | la noche 2 entera con el bot |
| n3_archivo | `-dfarchivo` | las 4 vistas del archivo, los mandos de ratón y la sintonía del Locutor (margen ±35 kHz, señal y pitido; 08-12) |
| n4_noche | `-dfnight 4 -dfmode noche` | la noche 4 con el bot |
| panel | `-dfnight 4 -dfmode panel` | cuadro de detrás con clics de ratón: darse la vuelta, los diez pulsadores y la palanca, reinicio, acierto y fallo de la sobretensión, apagón y vuelta de la luz al reiniciar el fusible (29-12) |
| coroentra | `-dfnight 4 -dfmode coroentra` | el Coro entra y sale andando en cada cámara; en la 3B y la 4B, ni llega ni se va mientras se miran (31-12) |
| sombra_2, sombra_4, sombra_5 | `-dfnight 2/4/5 -dfmode sombra` | la sombra del Coro: con luz no está, con el fusible fundido sí; captura por sala; fallar no cuenta; acertar la deshace y deja la bandera; con `-Extra -dfniveles` saca una captura de cada sitio para ajustar la luz (31-12) |
| coro_salas | `-dfnight 4 -dfmode corosalas` | el Coro se ve por la cámara en las diez salas, con luz y a oscuras, una captura de cada una (29-12) |
| oscuras | `-dfnight 4 -dfmode oscuras` | con el edificio a oscuras (en la oficina, solo la luz verde del cartel de SALIDA), capturas del Locutor y Kila por las cámaras y del susto de muerte; se miran a ojo (30-12) |
| panel_paseo | `-dfpanelpaseo` | el cuadro de cámaras de la oficina se ve también al pasear, en el mismo sitio que de noche; capturas (30-12) |
| operador_mapa | `-dfnight 4 -dfmitad 4 -dfoperador <carpeta>` | el Operador tiene sitio en sus siete salas y se llega andando de cualquiera a cualquiera |
| operador_1, operador_2 | `-dfmitad 1` y `2` | por la cámara de cada sala: se le ve, gira la cabeza, parpadea el piloto y cae la cámara. Reiniciarla con él dentro no sirve; cuando se ha ido, sí |
| operador_suelto, operador_n5 | `-dfmitad 3`, noches 10 y 5 | una noche entera por su cuenta: desde la 1 AM está en alguna cámara (3 s seguidos fuera de la vista como mucho), solo aparece una vez y donde no se le ve, nunca sale en la 3B, la 4B ni la 6, no patina, no tira la 1A en la noche 5 y no mata |
| operador_huesos | `-dfmitad 5` | graba su animación; `herramientas\operador_anim.py` la pinta en Blender |
| n5_onair | `-dfmode onair` | el directo de la noche 5 |
| n6_control | `-dfcontrol` | noche 6 en 3D: vistas, tracking del terminal, el Coro y la linterna, el Locutor (walkie) y Kila asomada en el PANEL (que se vea, que la linterna la eche solo desde esa vista) |
| n8_bosque | `-dfsala -dfparte bosque` | [[Kila y la miel]] en el ordenador de la noche 8: un tarro, la casa, a oscuras sin poder salir, el número y vuelta a la normalidad (1-1-2027, **aún sin pasar**) |
| n8_sala | `-dfsala` | noche 8, sala de control, todo seguido menos las muertes: puestos, peticiones, Coro, Kila, KILOS y la noche entera |
| n8_sala_muere | `-dfsala -dfmuere` | lo mismo con las muertes del Locutor y del Coro |
| n8_puestos, n8_kila, n8_kilos, n8_locutor, n8_coro, n8_noche | `-dfsala -dfparte <nombre>` | la misma prueba por partes, para pasarlas a la vez (1-1-2027). Los fps solo valen con `n8_noche` a solas |
| n9_antena | `-dfantena` | noche 9 en 3D: calibración de fases, el Coro (ALTA 1404), el Locutor a las 4 AM, Kila en la escalera |
| n7_transmisor | `-dfn7` | noche 7 (transmisor): llamadas de R. y del falso R. tras 3 pitidos sin sintonizar, preguntas, ordenador, contraseñas, rompecabezas, impresión; el Coro (BAJA 612); el Locutor con más margen que en la 9 (frecuencia de 50 en 50, ±30 kHz, 14 s con la puerta abierta) (08-12) |
| n7_impostor | `-dfmode impostor` | noche 7: osciloscopio (R. quieto, impostor tiembla), llamadas de la otra voz en 7, 8 y 9, «Tú no eres R.» |
| n10_jefe | `-dfnight 10 -dfmode jefe10 -dfsincalibrar` | DEAD FREQUENCY: 25 % inicial, purgas, tramos 30/50/75 %, finales y GAME OVER |
| n10_noche | `-dfnight 10 -dfmode noche` | la noche 10 entera con el bot purgando |
| creditos | `-dfcreditos <carpeta>` | créditos del menú y del final (04-12) |
| interludios | `-dfinterludios <carpeta>` | escenas entre noches (29-12). Desde el 30-12 ve enteros los 9 vídeos: llegan al final y dicen todas sus voces y ruidos; una captura cada 2 s |
| pausa | `-dfpausa <carpeta>` | camino del archivo (noche 3): pausar y volver 4 veces, y el juego a 3 imágenes por segundo; la cámara no se va al infinito ni la pantalla se queda en negro (29-12) |
| deforma | `-dfdeforma <carpeta>` | Locutor, Kila y el Coro quietos, llegando, ladeados, corriendo y marchándose: en cada fotograma lee la malla de la tarjeta gráfica y mide cuánto se estira cada arista; deja `medidas.csv` y capturas. De Kila además (31-12): 9 s parada, llegar a una puerta, andar como en la noche 8, girar en el sitio, quedarse clavada, saltar y correr, con `kila_mov.csv` (giro de los huesos y resbalón de la pata por fotograma) y la comprobación de que el muñeco está donde dice `Marcha`. Necesita tarjeta gráfica (30-12) |
| acecho_1, acecho_2, acecho_3 | `-dfmitad 1`, `2` o `3` con `-dfacecho <carpeta>` | acecho en el paseo: 7 sitios del mapa cada una de las dos primeras (se asoma siempre por el marco de una puerta, se le ve, huye por el otro lado, a veces perseguido; no se esfuma a la vista y, si miras a otro lado, desaparece en 2 fotogramas como mucho); la 3 es la noche 3 de verdad. Valen sin tarjeta gráfica con `-Extra -batchmode,-nographics`, pero entonces no hay capturas (30-12) |
| intro | `-dfintro <carpeta>` | película completa: 18 planos, 2 paradas con clic, 12 voces y 16 sonidos (1-1-2027). Con `-dfintrofalla`, el camino sin vídeo |
| sotano | `-dfsotano <carpeta>` | sótano con El Oyente: rig, patrulla, oído, investigar, escondites, memoria, conducto, esquinas; mide los fps al empezar (04-12) |
| carga | `-dfcarga <carpeta>` | pantalla de carga VHS entrando al sótano, 3 capturas (04-12) |
| menu | `-dfmenu <carpeta>` | menú 1.3: ruleta, giro, silueta, sin frases, versión y sin botones de prueba |
| cadena | `-dfcadena <carpeta>` | de punta a punta: la noche 8 con el minijuego de Kila y los finales con y sin los tres números (reescrita el 1-1-2027, **aún sin pasar**) |
| fps | `-dfnight 4 -dfmode perf` | fps en la oficina y las cámaras; solo con `-Paralelo 1` |
| muerte | `-dfmuerte <carpeta>` | pantalla de muerte: 10 casos (Locutor, Kila, Coro, Oyente, sin energía, señal y los textos más largos), una captura por caso con los botones REINTENTAR/MENÚ encima; comprueba que texto, retrato y botones no se pisan, que nada se sale y que el retrato no está reescalado (05-12) |

Para probar otro build sin tocar el de `Build\Windows` (p. ej. mientras fran juega): compilar con `-dfbuildout Build/WindowsX` (Unity en batch con `-executeMethod DeadFrequencyBuild.BuildWindows -dfbuildout Build/WindowsX`) y pasar `run_tests.ps1 -Exe <exe> -Root <carpeta de resultados>` (05-12).

Las pruebas con carpeta propia (`<carpeta>`) no llevan `-dfshot`, porque arrancaría la noche en modo «reposo».

## Probador automático (29-12)
Juega solo, con un ratón virtual, y anota lo que encuentra. No toca la partida guardada.
```powershell
& 'D:\Juego de cloud\herramientas\probador.ps1' -Plan mapa,sotano,noche3 -Paralelo 2
```
- Planes: `mapa` (recorre toda la emisora y fotografía cada sala), `sotano`, `sotano_vivo` (con El Oyente suelto), `noche3`, `noche6`, `noche7`, `noche8`, `noche9` y `marcha` (mide cómo anda El Oyente).
- Busca: sitios donde te atascas, caídas, cámara dentro de objetos, cosas que se atraviesan, agujeros, materiales rotos, tirones y salas a oscuras.
- Resultados en `dead-frequency-unity\Pruebas_probador\<plan>`: `estado.txt`, `hallazgos.txt`, `brillo.txt` y fotos (`sala_*` como se ve jugando, `luz_*` con luz de obra).
- Código: `Assets\Scripts\Game\Probador*.cs` y `DFInput.cs`.

## Compilación rápida (29-12)
`herramientas\compilar_rapido.ps1` compila solo los scripts en segundos y los mete en una copia del juego (`Build\WindowsRapido`). No vale si cambian escenas, materiales, shaders o sonidos.

## Varias pruebas a la vez (29-12)
`run_tests.ps1 -Paralelo 3` (por defecto) lanza tres juegos a la vez, repite a solas lo que falle y restaura la partida, la libreta y los ajustes al acabar. Con más de cuatro juegos abiertos la gráfica se queda sin memoria. En las pruebas el juego ya no se pone en PAUSA al perder el foco: era lo que dejaba colgadas `n6_control` y `sotano`.

## Pruebas nuevas (29-12, tarde)
- `puertas`: los tres enemigos llegan y se van andando en la oficina, hueco negro sin luz y notas del corcho sin pisarse.
- `n5_directo`: la noche 5 en 3D (Kila por las butacas y el Coro en sus puertas).
- `run_tests.ps1 -Extra '-dfmarcha','{d}\marcha'` apunta cada recorrido de los enemigos, dice si empieza a la vista y saca fotos.

## Mikel sin linterna, diálogos de las películas y carga de fondo (30-12, instalado a las 15:18)

Prueba nueva `peliculas` (`-dfconcarga -dfpelis`; con `-dfsolopaseo`, solo el paseo): 9/9 en una copia aparte (`Build\WindowsVideos`). `interludios`: 33/33. Sin sonido y sin jugar a mano; capturas miradas.

- **Paseo antes de la noche 1:** sin linterna (la F no hace nada) y con una luz muy débil para no andar a ciegas. Mikel vuelve la cabeza hacia la música y dice sus dos frases (`Story/MikelPaseo.cs`). Desde la noche 2, con linterna.
- **Diálogos de las películas:** sin recuadro; cada palabra entra cuando se oye (`Story/Subtitulo.cs`).
- **Carga de fondo:** la escena siguiente queda lista mientras se ve la película (`LoadingScreen.Preload`). Del final a la noche a la vista: unos 3,5 s; en los vídeos medidos, el peor fotograma fue de 33 ms.
- **Falta:** las dos voces nuevas no estaban en la copia de pruebas (necesitan compilar con Unity), así que allí la prueba apunta 3 errores «Falta la voz». Con la versión compilada tienen que salir 0.

## Luz de la entrada a la estación (30-12, 12:35, instalado a las 15:18)
Película y paseo con la misma luz, comparados con capturas del último fotograma y del primer segundo andando. `peliculas` (solo el paseo) 6 de 6 en la compilación rápida, que aún lleva las luces viejas del mapa: con las nuevas, en la cuarta versión, 9 de 9. Nadie lo ha jugado a mano.

## Tercera versión instalada: vídeos entre noches (30-12, 04:12)
En `Build\Windows`: la segunda más los nueve vídeos entre noches (commit 5ab23b5, compilación entera en `Build\WindowsV3`). 11 de 11 en verde, de una en una (`Pruebas_probador\bateria_v3`): mandos, noches 1 a 5, intro e `interludios` 33/33. Sin jugar a mano y sin oír el sonido. Versión anterior: `Build\WindowsV2`.

**Parones de 0,5 a 0,8 s cada 13,5 s: no son del juego.** El monitor MSI G24C4 E2 se desconecta y se reconecta solo cada 13,5 s, y cada vez Windows congela un instante todos los programas. Pasa también sin el juego abierto. No salían en ninguna prueba de las 02:00; se midió de madrugada, tras más de 3 h sin tocar el PC. Si vuelven a verse en las líneas `[FPS]`, mirar primero los monitores.

## Vídeos entre noches (30-12, en la copia aparte)
Los nueve, dentro del juego en una copia aparte (`Build\WindowsVideos`: versión instalada, scripts y vídeos nuevos): `interludios` 33/33. Los subtítulos siguen el reloj del vídeo aunque el juego dé un tirón. Sin sonido y sin jugar a mano. Los parones que se vieron son los del monitor (arriba).

## Segunda versión instalada (30-12, 02:22)
En `Build\Windows`: todo lo de la primera más cuadro de cámaras, Coro suelto, apagón y el Operador. Compilación entera de Unity del commit 1930c4f (`Build\WindowsV2`). Batería de una en una, sin sonido: 26 de 26 en verde (`Pruebas_probador\bateria_v2`), más los planes `intro`, `monitor` y `llegada`. Los nueve vídeos entre noches aún no existen: salen como PENDIENTE en `interludios` y la escena pasa de largo. La primera carga tras instalar tarda unos 9 s más. Sin jugar a mano. Primera versión guardada en `Build\WindowsTelon`; la de antes, en `Build\WindowsAnterior`.

## Primera versión nueva instalada (30-12, 01:33)
En `Build\Windows`: parpadeo del Archivo corregido, película nueva de la intro y escenas entre noches sin viñetas (escenas de 909f682, scripts de a980eff, película de c178c80). Batería de una en una, sin sonido: 17 de 17 en verde (intro, mandos, noches 1 a 10 e interludios) en `Pruebas_probador\bateria_v1`, y planes `intro` 6/6, `monitor` 2/2 y `llegada` 4/4. Sin jugar a mano. La versión anterior está en `Build\WindowsAnterior`.

## Parpadeo de texturas (29-12, 21:00)
En el Archivo (cámara 2), el canto del tabique junto al telón parpadeaba: pared y zócalo verde en el mismo plano. El zócalo se adelanta 4 mm (`DFSalas.TabiqueTelon`). Dos métodos de editor: `DFParpadeo.Archivo` lista las caras que se pisan en la sala (`Capturas\parpadeo_*.txt`) y `DFParpadeo.Vista` fotografía la sala con micromovimientos y marca lo que cambia (`Pruebas_probador\parpadeo`). No queda otra pareja visible en esa sala. Medido en el editor; sin jugar a mano. Instalado el 30-12 a la 01:33 (abajo).

## Dificultad con el cuadro, el Operador y los apagones (30-12, 01:00)
Partidas enteras del bot, **de una en una** (con dos juegos a la vez pierde casi siempre). Se repiten con `run_tests.ps1 -Solo n10_noche -Veces 4 -Paralelo 1`.

| Noche | Resultado | Cámaras tiradas por noche |
|---|---|---|
| 4 | gana 6 de 6 | 1 a 8 |
| 5 | gana 6 de 6 | 0 a 9 |
| 10, primeros valores | gana 0 de 4 (fusible de las puertas fundido antes de cada muerte) | 2 a 6 |
| 10, valores actuales | gana 5 de 6 | 1 a 5 |
| 10, 30-12 por la tarde | gana 3 de 4 en la cuarta versión; en la quinta, 5 de 8 (2 de 4 y 3 de 4), más una perdida suelta | sin contar |
| 9 (probador, con la linterna) | gana 2 de 2 al primer intento | no sale el Operador |

La 10 de antes del cuadro, medida a solas, se ganaba 3 de 6 (con un bot algo peor), así que ahora puede ser más fácil que antes. El bot sabe en qué sala está el Coro al pasar por su cámara: estas cifras no dicen si a una persona le cuesta encontrarlo a oscuras. Noches 6, 7 y 8 con la linterna: ganadas por el probador, con 6,5 s o más de margen con el Coro. `panel` 47, `coro_salas` 21 y `n9_antena` 20, sin fallos. Nada jugado a mano.

## Llegada andando y BAJAR MONITOR (29-12, noche)
Dos planes nuevos del probador: `monitor` (abre y cierra las cámaras con clics de verdad; antes del arreglo, 0 de 6, y ahora 6 de 6) y `llegada` (del vestíbulo a la oficina andando; 4 de 4). La prueba `mandos` no veía el fallo del botón porque llamaba a su función sin pasar por el clic. Batería completa en `Build\WindowsRapido`: todo en verde menos `intro`, porque esa compilación no lleva la película. Sin jugar a mano. El plan `intro` juega la partida nueva entera (película con sus clics, vestíbulo, oficina y noche 1): 6 de 6, también con la pantalla de carga de verdad (`-dfconcarga`). Instalado en `Build\Windows` el 29-12 por la noche (solo la DLL).
Para compilar sin los cambios a medias de otro hilo: `compilar_rapido.ps1 -Fuente <copia de Assets\Scripts>`.

## Enemigos que andan (29-12, 15:00)
Batería completa sobre `Build\WindowsRapido`: 27 de 28, 0 excepciones; solo falló `intro`, que esperaba la película nueva sin terminar. `puertas` falla con tres juegos a la vez si el ordenador va a tirones; a solas, 22 de 22. `n9_antena`, 20 de 20 tras ajustar la prueba a los 11 s del Locutor. Probador: gana las noches 3, 6, 7, 8 y 9. Sin jugar a mano.

## Batería (29-12, 03:25)
**26 de 26** en verde con la versión que está en `Build\Windows`: historia nueva, salas, sala del generador y conducto (`Pruebas_integracion\cierre_2912`). 0 excepciones. Recorridos: sótano sin atascos, emisora sin agujeros. Quedan avisos menores: el bot da vueltas sobre sí mismo en algún punto de la emisora, y 1 rayo de 220 se escapa en el pasillo norte del sótano. Sin jugar a mano.

## Batería anterior (29-12, 02:30)
25 de 25 en verde con la versión del 29-12 (`Pruebas_integracion\final_2912`). `sotano` falló una vez en «cables con física» con tres juegos a la vez y pasó 17 de 17 a solas. Probador: noches 3, 6, 7, 8 y 9 sin errores; emisora sin atascos en la última vuelta.

Los «agujeros» que marcaba el probador eran de verdad: la ampliación de la sala del generador seguía 1,73 m desplazada (franja sin suelo, tapa de fusibles flotando, CAM 6 fuera). Arreglado en `DFGeneratorRoom.Recolocar`; con el arreglo, 11 de 11 pruebas (menú, mandos y noches 1 a 6) y ningún agujero en el recorrido. El atasco del conducto del sótano también era de verdad y ya está arreglado (`FirstPersonWalker.Skin`).

## Probar a mano
Para jugar un minijuego concreto sin pasar por la noche entera: `Probar minijuegos.lnk` (ver [[Probar minijuegos]]).

## Tirones del 1-1-2027: cada 13,5 segundos
De madrugada todas las pruebas daban parones de 0,4 a 0,9 s **cada 13,5 s más o menos**, también en `mandos` y en la noche 9. La versión instalada, sin la noche 8 nueva, hacía lo mismo, y unas horas antes la noche 8 iba a 118 fps con un pico de 80 ms. El ordenador no se para (medido desde fuera con otro programa): se para el proceso del juego. Lo más probable es una capa de otro programa abierto (había NVIDIA Overlay, Discord y Blitz), **sin confirmar**. Para saberlo: cerrarlos de uno en uno y repetir `n8_kilos` a solas. No es lo mismo que los tirones de 25-40 ms del 05-12, que salen la primera vez que se ve algo.

## Reglas
- Después de cada cambio: compilar y pasar todas las pruebas.
- Mientras corren, no tocar la ventana del juego con el ratón, sobre todo la rueda.
- **Norma desde el 03-12-2026**: tras cada cambio se prueba **solo lo afectado** (`run_tests.ps1 -Solo mandos,n8_cabina`, con los nombres de la lista del script). La batería completa solo si fran la pide o si el cambio es grande (p. ej. el mapa v3 entero).
- **Sonido** (fran, 31-12: «cuando solo haya una prueba, que haya volumen»): una sola ventana va **con sonido**; varias a la vez, en silencio (`-dfmute`, `DFTestMute`).
- No compilar ni pasar pruebas a la vez desde dos sitios.
