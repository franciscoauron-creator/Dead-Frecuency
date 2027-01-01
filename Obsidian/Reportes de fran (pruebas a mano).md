---
creado: 2026-12-04
tags: [pruebas, fran]
---
# Reportes de fran (pruebas a mano)

Vuelve al [[00 Índice]] · [[Pendientes]] · [[Pruebas]]

Lo que fran encuentra jugando a mano. **Solo se apunta: no se corrige nada hasta que fran lo diga** (04-12-2026).

Versión del juego que se está probando: **1.2** (build del 04-12-2026).

## Cómo apuntar
- Fecha · noche o minijuego · qué pasa · cómo repetirlo (si se sabe)
- Estado: `pendiente` hasta que fran diga que se arregle

## Reportes

| Fecha | Dónde | Qué pasa | Cómo repetirlo | Estado |
|---|---|---|---|---|
| 08-12 11:21 | [[Noche 7]] (transmisor) | El Locutor ataca demasiado rápido; las llamadas de R. y del falso R. deben sonar directamente tras 3 pitidos; la señal del Locutor cuesta de encontrar | Jugar la noche 7 | arreglado el 08-12 (ver [[Noche 7]]) |
| 08-12 11:15 | [[Noche 6]] (sala de control) | No se puede echar a Kila porque no se la ve. **Cambio pedido:** que se asome por un rincón en la vista del PANEL | Jugar la noche 6 | arreglado el 08-12: Kila (su modelo) se asoma por el extremo del panel (ver [[Noche 6]]) |
| 08-12 11:11 | Pantalla de muerte (los 4 personajes) | Los modelos siguen mal: el Locutor sale gris, sin color y con poca luz | Morir en cualquier noche (captura de fran) | arreglado el 08-12: retratos a color (ver [[Estado del proyecto]]) |
| 05-12 17:22 | Pantalla de muerte (todos los personajes) | El texto y el modelo se ven mal (captura del Locutor en la oficina: los puntos no cuadran con su línea, la primera línea pisa el subrayado de «CÓMO DEFENDERTE», el modelo quemado en rojo, con el brazo roto y encima de los botones); lo mismo con el resto | Morir en cualquier noche | arreglado el 05-12 (ver [[Estado del proyecto]]) |
| 04-12 16:19 | [[Noche 3]] (archivo) | Todo demasiado oscuro; la linterna casi no ilumina. **Cambio pedido:** quitar la linterna propia que trae la noche y dejar solo la que controla el jugador; añadir una única luz en la habitación que parpadee periódicamente, como si se fuera a fundir | Jugar la noche 3 | pendiente |
| 04-12 16:23 | [[Noche 6]] (sala de control: vistas TERMINAL / CABINA / PANEL) | 1) Las vistas CABINA y TERMINAL le parecen inútiles. 2) La linterna no ilumina bien. 3) Todo muy oscuro, igual que en la noche 3. 4) En la noche solo aparece el Coro. **Cambio pedido:** en TODAS las noches salvo las 3 primeras, enfrentarse a los 3 animatrónicos | Jugar la noche 6 (capturas de fran a las 2 AM) | pendiente |
| 04-12 16:30 | [[Noche 7]] (CAM 6 · sala del generador) | La cámara está mal orientada o bugeada: en la captura solo se ve una pared o esquina de cerca (probablemente por el mapa v3) | Jugar la noche 7 y abrir la CAM 6 (captura de fran) | pendiente |
| 04-12 16:37 | [[Noche 7]] (rediseño) | **Cambio pedido:** la noche 7 deja de ser una noche normal: pasa a la sala del transmisor como la 9, pero con tareas en un ORDENADOR siguiendo órdenes de R; a veces quien habla es el falso R. Mecánicas por decidir con fran | — | diseño pendiente |
| 04-12 16:52 | [[Noche 9]] | 1) La puerta tiene que estar en el marco de la puerta de la habitación. 2) Faltan efectos de sonido que avisen de que el Locutor está ahí. 3) Ahora es imposible echar al Locutor: no hay ningún indicador de cuál es su onda | Jugar la noche 9 | pendiente |
| 04-12 16:53 | Todas las noches y modos (mecánica nueva) | **Cambio pedido:** al morir, pantalla de muerte en la que se ve posando al que te mató y un texto que explica cómo defenderte de él | Morir en cualquier noche o modo | diseño pendiente |
| 04-12 16:31 | Oficina (botoneras de las puertas) | **Cambio pedido:** en cada botonera, el botón de ARRIBA abre y cierra la puerta y el de ABAJO enciende las luces; quitar el interruptor de luz aparte; hacer más grande la zona de clic de los botones | Cualquier noche en la oficina (captura de fran) | pendiente |

## Luz verde de fran (04-12 16:53): «con esto por ahora tienes trabajo cuando termines avísame»
Se implementa todo lo de la tabla. Hecho:
- **El Oyente v3** en el juego (sótano): `Arte\nuevo\oyente_v3\` (FBX de 44 huesos, atlas horneado), importado por `DFSotanoBuild.ImportOyente`; animaciones nuevas en `OyenteBody.cs` (pasos con curva, cojera, arrastre de nudillos, respiración por la columna y lumbares, cabeza con retraso y giro brusco, olfateo, espasmos de radio, brazo corto que tiembla, cables con física, micro-movimientos). Prueba del sótano 16/16. Vídeos `Capturas\sotano_video_antes.mp4` y `sotano_video_despues.mp4`.
- **Pantalla de muerte** en todas las noches y modos (`Night\UI\DeathScreen.cs`): fundido, el que te mató posando (retratos `Resources\Muerte\*.png` hechos en Blender con `Arte\nuevo\scripts\retratos_muerte.py`), nombre, frase y «CÓMO DEFENDERTE» según la noche. Oficina (HudController), noches 3, 6, 7, 8, 9, EN DIRECTO, la pelea (SIN PILAS) y el sótano.
- **Noche 3**: fuera la linterna propia de la cámara; solo la que controlas (más fuerte y ancha). Una única bombilla en la sala, más fuerte, que cada ~9 s zumba, parpadea, se apaga y vuelve con un fogonazo (`FlickerLight.MakeDying`). Menos oscuro (−1,1 EV en total, antes −2,3).
- **Noche 6**: el Locutor aparece tras el cristal de la CABINA (se le echa con su frecuencia en el walkie: ◀ ▶ o rueda, barra SEÑAL, mantenerla 1,5 s; luz roja de EN EL AIRE para verle) y Kila se mete bajo la consola del TERMINAL (linterna en sus ojos 1,2 s). Descifrar un bloque del terminal recarga CALMAR. Sala más clara, luz de techo con parpadeo, linterna más fuerte. Ya son los tres.
- **Noche 9**: la puerta va en el hueco real de la sala (se busca el marco con rayos; bisagra en una jamba). El Locutor se anuncia: pasos por el pasillo 6 s antes, su voz al llegar, golpes en la puerta cerrada y voz/acople con ella abierta; la estática del walkie se limpia y sube de tono al acercarte a su onda, y hay barra SEÑAL. Más luz.
- **CAM 6 (generador)**: la cámara estaba metida/tapada contra la pared; ahora, si una cámara está dentro de la pared o mira a algo a menos de 1,6 m, se saca hacia la sala y se gira hacia la vista más abierta que vea los anclajes (`CctvController.Unblock`, vale para todas).
- **Botonera de la oficina**: botón de ARRIBA abre/cierra la persiana, botón de ABAJO la luz del pasillo; el interruptor de la pared ya no está; zonas de clic grandes (9 cm de margen, cada botón hasta la mitad entre los dos). En la noche 10 con corrupción ≥ 50 % se intercambian. Cinta del tutorial y ayuda cambiadas.
- **Noche 7 nueva** («La otra voz») en la sala del transmisor: ver [[Noche 7]].
- Pruebas: n7_transmisor 24/24 (nueva), n9_antena 17/17, n6_control 15/15, n3_archivo 12/12, mandos 36/36; batería completa al final (ver [[Pruebas]]). **No lo he jugado a mano.**

## Comentarios de fran sobre el render del Oyente (04-12, de 16:26 a 17:55) · hecho
- «Otro brazo, aunque sea mucho más corto» → **tercer brazo** de hueso con tendones rojos y una mano de tres dedos en garra, delante del pecho (huesos `arm_mini_01..03`). En el juego tiembla pegado al pecho y cada pocos segundos se estira y agarra el aire (más a menudo al escuchar o cazar).
- «El pecho tiene unas deformaciones» → fuera del pecho de Meshy las «costillas» planas como aletas, el hueso en forma de C que bajaba a la cadera y las hebras sueltas; queda el tronco junto a la columna, con las costillas de hueso.
- «La cara de abajo se ve rara, cámbiala» → fuera el ojo de dibujo, su cuenca, la sonrisa de dientes y los chorretones. Ahora es un **altavoz reventado** con un labio de carne y una boca redonda de dientes hacia dentro (como una lamprea); bajo el dial, una placa atornillada.
- «Una parte móvil aquí, como un cóccix humano» → **cóccix**: cola corta de 9 vértebras con tendón y cable (huesos `tail_01..03`). Se balancea contra la cadera al andar, se retrasa en los giros, se encoge al agacharse o escuchar, se levanta al cazar y da latigazos en los espasmos.
- «Las animaciones procedurales tienen que tener más detalle» → además: inercia del tronco al arrancar y frenar, cabeceo de la radio al apoyar el peso, el pie despega de punta y apoya de talón, el brazo corto tantea hacia lo que oye. Los muelles van con subpasos fijos (la prueba del sótano daba NaN en el IK y los cables con pocos fotogramas).
- «Que el movimiento de la cámara no sea tan bruto al caminar» → cabeceo de la cámara redondo (sin el golpe seco de cada pisada), con menos amplitud y que entra y sale suave al arrancar y parar. Vale para todas las noches a pie (`FirstPersonWalker`).
- Script del modelo: `Arte\nuevo\oyente_v3_wip\oyente_v3.py`; primeros planos con `render_detalle.py`. **No lo he jugado a mano.**

## Trabajo parado (en punto seguro)
- **El Oyente v3** (modelo mejorado y animaciones nuevas): parado el 04-12 y retomado ese mismo día porque fran lo pidió («crea un mejor modelo del oyente y mejora las animaciones procedurales»). Montaje fuera del juego en `dead-frequency-unity\Arte\nuevo\oyente_v3_wip\` (script `oyente_v3.py`, `oyente_v3_montaje.blend`, renders frente, 3/4, cabeza y cara). El juego sigue con el modelo de Meshy y la IA que pasa la prueba del sótano 14/14.
- Vídeo del sótano (antes del v3): `dead-frequency-unity\Capturas\sotano_video.mp4` (copia en `sotano_video_antes.mp4`).

## Pedidos de fran del 04-12 noche (22:07 a 00:04) · hecho
- «Arregla el problema de los fps, que siempre como mínimo esté en 40» → medidor nuevo en las pruebas (`Game\DFFpsLog.cs`, línea `[FPS]` por escena: media, peor 1 %, mínimo y los 5 tirones con lo que pasaba en ese momento). Las capturas de las pruebas, la cámara de prueba y la carga ya no cuentan. Probé a renderizar cada cámara de vigilancia una vez al cargar (`Game\DFPrewarm.cs`), pero daba él mismo un tirón de ~290 ms y está apagado. Medias de 150-200 fps; quedan fotogramas sueltos de 30-50 ms (menos del 0,3 %). Probado DirectX 11: más media pero los mismos tirones, se queda DX12. `run_tests.ps1 -Extra` pasa argumentos al juego.
- «El botón no funciona y quiero que lo pongas abajo» (BAJAR MONITOR) → abajo en el centro, se lee el clic directamente del ratón (IMGUI se lo comía). Prueba en mandos.
- «La cámara 6 del generador no ve la sala del generador» → la CAM 6 se coloca dentro de la sala, a ≤ 4,5 m del grupo electrógeno, de frente (placa y relojes) y mirándolo (`CctvController.PlaceGeneratorCam`). Prueba en mandos: ve el generador de cerca, en el centro y sin muros.
- «En la animación inicial, que el movimiento de la cámara al caminar no sea tan agresivo» → `StreamingAssets\Intro\puerta.mp4` estabilizado con `herramientas\intro_estabilizar.py` (Blender): se mide el movimiento, se quita solo la banda del paso (sobre todo el cabeceo vertical) y se respeta el giro final; zoom 1,12. Medido con los puntos claros: cabeceo de ±4,0 a ±2,0 px (la mitad). Original en `herramientas\backup_mapa\puerta_antes_suavizar_0412.mp4`.
- «El Oyente atraviesa paredes, que se asome por las esquinas, que se pueda caer al perseguirte; crea un entorno de pruebas» y (00:04) «sigue atravesando a veces y quiero que el brazo más largo tenga más movimiento» → en `Sotano\OyenteBody.cs`:
  - Muros: el cuerpo se separa (12 rayos × 3 alturas) y frena contra ellos; radio, cuello, pecho, brazos corto y mini y cóccix empujan el cuerpo fuera; el brazo largo se recoge desde el hombro y el codo (`ArmWallFix`) y apoya los nudillos lejos del muro; los cables chocan con los muros. En la prueba: ningún hueso a menos de 9 cm de un muro.
  - Esquinas: se para antes de doblar, se asoma y se agarra al canto con el brazo largo.
  - Caída: cazando a la carrera, la pierna corta puede fallar: cae de bruces (con el golpe que se oye), se retuerce 1,6-2,6 s y se levanta apoyándose en el brazo.
  - Brazo largo: péndulo al andar, tantea muros y suelo al escuchar, se lanza hacia los ruidos y da zarpazos al cazar, se apoya como un bastón al agacharse o girar.
  - Entorno de pruebas: escena `SotanoPrueba` (pasillos de 2 m, cruce, recodos, marco de puerta estrecho, salas, latas, cubo, cristales y una radio que suena sola). Botón temporal **PRUEBA: OYENTE** en el menú, debajo de PRUEBA: SÓTANO. Prueba automática `oyente` (`Sotano\OyentePruebaTest.cs`).
- **No lo he jugado a mano.** Fran tenía 3 ventanas del juego abiertas desde las 17:55; no las he cerrado.- Repaso final (05-12, 01:00): la prueba del Oyente fallaba a ratos. Arreglado: el brazo largo se baja bajo dinteles y vigas, se dobla también por el codo en huecos estrechos (puertas), y los cables ya no se cuelan en mesas por arriba (chocan con cualquier superficie). La prueba de la caída manda al Oyente a la sala más lejana. Oyente 11/11 dos veces seguidas (0 cm dentro de muros); mandos, noches 1, 2, 5 y sótano en verde; noche 4, intro y menú en verde en la batería anterior.- Tirones (05-12, 01:40): el medidor da ahora, por cada tirón, el tiempo de CPU, del hilo de render y de GPU. Los de 30-60 ms son de **GPU** (20-34 ms en esos fotogramas; lo normal son 3-5) y caen en momentos concretos: la primera vez que se abre la radio, al empezar la cinta, al bajar el monitor. Probé seguir dibujando la oficina con el monitor subido y no apagar nunca el piloto de la radio: no mejoró, y lo deshice (copias en `herramientas\backup_mapa\*_antes_tirones_0512.cs.bak`). En `DFFpsLog` queda un diagnóstico apagado (`TrackLightsAndCams`) que apunta qué luces y cámaras se encienden en cada tirón. Batería completa: 24 de 24 pruebas en verde; medias de 119-190 fps; entre 2 y 15 fotogramas por prueba bajo 40 fps (los peores, de 50-64 ms; en la intro, uno de 164 ms al arrancar el vídeo).
## Tirones con el Profiler (05-12, de 17:40 a 19:14) · PARADO por fran («PARA TODAS LAS PRUEBAS»)
No lo he jugado a mano. Todas mis pruebas y compilaciones están paradas; no queda ningún proceso mío abierto.
- **Herramientas nuevas** (no cambian el juego normal):
  - `Editor\DFDevBuild.cs`: versión de desarrollo en `Build\WindowsDev`.
  - `Game\DFGpuProbe.cs`: sonda que lee los marcadores del Profiler y el tiempo de GPU de cada paso de HDRP. Solo funciona en la versión de desarrollo y con `-dfgpuprobe`. Ojo: con tantos marcadores el juego cae a ~40 fps, así que solo sirve para orientarse.
  - `herramientas\probe_tirones.ps1` y `herramientas\comparar_tirones.ps1`: compilan en `Build\WindowsProbe`, sin pisar `Build\Windows`, y dejan los resultados en `Pruebas_dev`.
  - `herramientas\grabar_pso.ps1`.
- **Descartado** (se midió, no quita los tirones):
  - DLSS (`-dfnodlss`);
  - las sombras guardadas (`-dfnoshadowcache`);
  - calentar los PSO de DirectX 12 (`Render\DFPsoWarm.cs` + `GraphicsStateCollection`). Grabé 840 estados y no cambió nada; los archivos están en `_papelera_2026-12-02\pso_0512`. Sin ellos, DFPsoWarm no hace nada.
  - Antes, también: dibujar siempre la oficina y no apagar el piloto de la radio.
- **Lo que se sabe**:
  - **Intro:** el tirón de 150-185 ms es el **arranque del 2.º vídeo** (`periodico_2.mp4` empieza a los 4,7 s; la GPU se para unos 175 ms).
    - Escrito, pero **APAGADO y sin probar**: los vídeos se ponen en marcha antes, sin verse (`IntroDirector.Clip.Prime`, `PrimeVideos = false`).
  - **Noches:** los tirones de 25-40 ms caen siempre en los mismos sitios: la primera vez que se abre la radio, cuando empieza la cinta (8,2 s) y al bajar el monitor.
    - En esos fotogramas la GPU tarda 20-36 ms y el hilo de render, 4-7.
    - La sonda vio creación de recursos en esos momentos (`Gfx.CreateTexture`, `Gfx.UploadTexture`, `CreateCommittedResource`).
- **Siguiente sospechoso** (sin medir aún): la fuente dinámica de la interfaz (`LegacyRuntime.ttf`, IMGUI) rehace su textura cuando aparecen letras o tamaños nuevos, como en la cinta, la radio o los textos del monitor.
  - `DFFpsLog` ya apunta «fuente rehecha» en cada tirón y cuántas veces pasa por escena.
  - Si se confirma, el arreglo sería pedir todas las letras y tamaños al cargar (`Font.RequestCharactersInTexture`).
- **Para seguir cuando fran lo diga:** compilar en `Build\WindowsProbe` y pasar `comparar_tirones.ps1 -Variantes base -Solo mandos,n1_controles,n5_onair,intro`.
