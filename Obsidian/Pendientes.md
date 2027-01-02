---
actualizado: 2027-01-01
tags: [pendientes]
---
# Pendientes

Vuelve al [[00 Índice]] · [[Estado del proyecto]]

## En curso
- [ ] **Intro larga** (1-1-2027): cocina corregida, puesta en el juego y pruebas automáticas pasadas
  - [x] pan, tejados, teléfono y paraguas corregidos y vídeo enviado a fran (2-1-2027); falta que dé el visto bueno
  - [x] renovar la licencia de Unity (hecho el 2-1-2027; dura hasta el 1-2-2027)
  - [x] letrero del vestíbulo: corregido en el mapa, vestíbulo regrabado y repasado dos veces
  - [ ] que fran la vea en el juego, con sonido
  - [ ] instalarla en `Build\Windows` cuando fran lo diga
- [ ] **[[Final malo]]**: guion cerrado; grabarlo y ponerlo en el sitio de «El fémur»
- [ ] **[[Kila y la miel]] (1-1-2027)**
  - [x] minijuego, dibujos, música y efectos
  - [x] KILOS en los ordenadores de las noches 6 y 7
  - [x] sombra del Coro apagada, sin borrarla
  - [x] juntado con la noche 8 terminada y los sonidos nuevos, y compilado en Unity
  - [x] pasar `n8_bosque`, `n8_kilos`, `n8_noche`, `n6_control`, `n7_transmisor`, `cadena` y la libreta (`mandos`); probador en las noches 6 y 7
  - [ ] ponerlo en [[Probar minijuegos]], oír la música y jugarlo a mano
- [ ] **Ajustar los vídeos** (los de entre noches y la intro): lo pidió fran el 31-12 tras ver los golpes de la noche 5. Que diga qué quiere cambiar antes de empezar. El sonido 49 se queda como está
- [ ] **Tanda del 29-12 (ajuste de todo el juego)**: con pruebas automáticas, **sin jugar a mano**
  - [x] probador automático, marcha de El Oyente, linterna, desgaste y sonidos (detalles en [[Estado del proyecto]])
  - [x] aseos, sala de control y vestíbulo arreglados (fran dijo que sí el 29-12)
  - [x] números del código de la noche 5 con Piper; **no usar ElevenLabs**
  - [x] resto de voces, con los diálogos nuevos
  - [x] 25 pruebas en verde y versión puesta en `Build\Windows`
  - [x] sala del generador recolocada en las escenas
  - [x] conducto del sótano: ya se pasa de pie
  - [x] historia nueva, generador y conducto puestos en `Build\Windows` (26 pruebas en verde)
  - [ ] escuchar los sonidos y los números nuevos, y jugar a mano
- [ ] **Tanda del 04-12 (versión 1.2)**: todo con pruebas automáticas, **sin jugar a mano**
  - [x] intro (periódico + historieta + puerta): prueba `intro` PASS 3/3, hoja en `Pruebas_integracion\intro\intro_contactos.png`
  - [x] créditos (menú y final): prueba `creditos` PASS
  - [x] voces del código: lista para regrabar
  - [x] historieta del final de cada noche (estilo de Mikel): prueba `historieta` PASS, 27 viñetas
  - [x] **sótano** (2º mapa en primera persona) con El Oyente de Meshy (`Arte\nuevo\oyente_meshy\`, 2,10 m, rig de 31 huesos, 12 mil triángulos): prueba `sotano` PASS 14/14
    - IK propio: piernas de dos huesos y brazo largo por CCD. Animation Rigging **no está instalado** (es una descarga, necesita permiso)
    - el óxido y el resto de texturas los hornea `DFSotanoBuild` en `Assets/Sotano/Texturas`
    - IA sin saber dónde estás: patrulla, oye (cada muro le quita un 35 %), escucha, investiga, busca, revisa escondites, memoria de 90 s
    - entrada «PRUEBA: SÓTANO» del menú: desde la 1.3 no se ve; se abre desde [[Probar minijuegos]]
    - [ ] la ventana de pruebas va a ~7 fps aunque no haya nada que dibujar (la GPU tarda 4 ms): es algo del PC, no del sótano (¿límite de fps en segundo plano de NVIDIA?). Comprobar jugando a mano
  - [x] **versión 1.2** (`MenuController.GameVersion` y `bundleVersion` del ejecutable)
    - pantalla de carga VHS con sangre (`LoadingScreen.cs`): al empezar cada noche (`Flow.StartNight`) y al entrar al sótano. Prueba `carga` PASS
    - menú con ruleta circular (rueda del ratón o ←→ para girar, clic o ENTER para elegir), fondo rojo con sangre, viñeta y silueta de El Oyente un instante cada 12-24 s. Prueba `menu` PASS 5/5
    - los del escenario ya no hablan en el menú: `MenuController.MenuVoices = false` (las frases siguen en `MenuLines`)
    - copias: `herramientas\backup_mapa\MenuController_antes_dial.cs.bak` y los .bak anteriores
    - hoja de capturas: `Pruebas_integracion\menu\version12_contactos.png`
- [ ] **Paquete visual**:
  - [x] todo más oscuro, parecido a la noche 3 (oficina y paseo; las cámaras, algo menos)
  - [x] contorno en lo que se puede clicar (botones, interruptores, tele, radio, notas y calendario)
  - [x] fusibles dibujados en blanco y negro (parpadean al 50 %; al 70 %, en rojo oscuro y con las luces de la oficina parpadeando)
  - [x] flexo de la oficina: la pantalla miraba a la silla; ahora mira a la mesa (DeskLampFix)
  - [x] bombilla del archivo que parpadea a veces, en la noche 3 y por la CAM 2 (FlickerLight)
  - [x] capturas antes/después y comparativas en `dead-frequency-unity\Capturas\oscuro\comparar\`
  - [ ] fallos de texturas: en el archivo no se ha encontrado nada flotando (DFFloat); con tan poca luz no se aprecian texturas rotas en las capturas
  - [x] el botón BAJAR MONITOR se aparta a la derecha con nombres de cámara largos y ya no pisa «REC» (02-12)
  - [x] quitado el aviso de la CAM 6 que nombraba teclas ([F1] [F2] [F3]) (02-12)
  - [ ] **(aplazado)** la bombilla del archivo es horneada: el parpadeo lo hace una luz añadida; para que se apague del todo habría que pasarla a «mixta» en DeadFrequencyLook y volver a hornear (SetupAll)
- [x] **Migración a Blender 5** (02-12): `herramientas\blender.ps1`, scripts adaptados y exportación comprobada en carpeta temporal (detalles en [[Estado del proyecto]])
- [x] **Cambios del mapa** (`build_art.py`, mapa v2; `DF_MAPA=old` vuelve al anterior):
  - [x] fuera las 5 puertas sin salida de los pasillos laterales (oeste: mantenimiento, limpieza y cuadro; este: guardarropa y dirección)
  - [x] atrezo de época: radiadores, cuadro eléctrico, plano de evacuación, cajas, escoba, extintor, carteles, papeles y cables en pasillos, aseos y uniones
  - [x] sala de grabación pegada al sur de la sala de control (CAM 1B no la ve): cabina con cristal doble, espuma acústica, micro de condensador con antipop, atril, auriculares, cartel «GRABANDO» apagado y moqueta; punto del paseo `Spawn_grabacion`
  - [x] **(02-12) primer intento en Unity: DFWalkCheck solo llegaba a 5 de 23 zonas** (las uniones de la oficina y las antesalas quedaron tapadas); se volvió al mapa anterior mientras se arreglaba
  - [x] arreglado (02-12): DFWalkCheck no pasaba del pasillo este al vestíbulo. Los carteles nuevos de las uniones cortas quedaban cruzados en el paso porque se calculaba mal la dirección del tramo; ahora van en la pared
  - [x] arreglado (02-12, r3): no se entraba en la sala de grabación porque entre los suelos del control y de la cabina quedaba una franja de 0,2 m sin suelo bajo la puerta (dos paredes pegadas, sin pasillo de unión); ahora lleva un umbral. Exportación: `herramientas\export_mapa_v2_r3\unity_prep`
  - [x] sala del transmisor rehecha en Blender para la [[Noche 9]] (transmisor de 4 armarios, panel de fases BAJA/MEDIA/ALTA, punto fijo de vista y marcadores `N9_*`)
  - [x] pasado a Unity (02-12, r3): SetupAll, DFWalkCheck **24 de 24 zonas** (con `Spawn_grabacion`), build y todas las pruebas en PASS. Capturas y comparativas en `dead-frequency-unity\Capturas\mapa\comparar\` (son renders de Blender)
  - [ ] comprobar en el juego las colisiones, la luz horneada y el cristal de la sala de grabación, de la del transmisor y del atrezo nuevo (las capturas son de Blender)
  - [ ] minijuego de la noche 9 en Unity (deslizadores y agujas: nombres en [[Noche 9]])
  - capturas antes/después en `dead-frequency-unity\Capturas\mapa\`
- [ ] **Mapa v3** (03-12, `build_art.py`; por defecto v3, `DF_MAPA=v2` u `old` vuelven atrás; copia previa en `herramientas\backup_mapa\build_art_v2r3.py`):
  - [x] sala de grabación detrás del ventanal de la sala de control (CAM 1B la ve a través del cristal), entrada desde el pasillo oeste, sin cámara; conserva `Spawn_grabacion`
  - [x] pasillo este (CAM 4A) recto, sin giro; se entra por un lateral de la antesala este. Desaparece la puerta `pe_dd`
  - [x] sin mini-pasillos: las salas comparten pared y puerta (umbral con suelo en cada puerta). Excepción: archivo → estudio sigue con un pasillo en L, porque el escenario del estudio desplaza la puerta 3,2 m
  - [x] aseos más grandes y separados: `aseos_mujeres` y `aseos_hombres`, cada uno con su puerta y un cartel de pictograma de los 80 sin texto. `Spawn_aseos` pasa a `Spawn_aseos_mujeres` y `Spawn_aseos_hombres`
  - [x] comprobación con rayos: todas las puertas libres y con suelo continuo; todos los puntos del paseo alcanzables
  - [x] exportado una vez en `herramientas\export_mapa_v3\unity_prep`; capturas en `dead-frequency-unity\Capturas\mapa\v3\antes|despues`
  - [ ] pasar a Unity: copiar con `herramientas\mapa_v2_copiar_a_unity.ps1 -Export ...\export_mapa_v3\unity_prep`, SetupAll, volver a lanzar `DFMinimapBake`, quitar `pe_dd` de las puertas del paseo (`DeadFrequencyBuild.cs`, solo da un aviso) y comprobar con DFWalkCheck (cuenta los `Spawn_*` solo; ningún script nombra `Spawn_aseos`)

- [ ] **Estudio A para la [[Noche 8]]** (04-12, `build_art.py`; `DF_N8=0` vuelve al estudio de antes; copia previa en `herramientas\backup_mapa\build_art_v3_antes_n8.py`):
  - [x] butacas más separadas: filas cada 1,15 m (antes 0,9; quedan 0,6 m libres entre filas) y pasillo central de 1,6 m (antes 1,1). Las 4 butacas sueltas de la primera fila (pisaban las escaleras del escenario) pasan a los extremos de la 4ª fila
  - [x] la cabina tenía las cuatro paredes cerradas: ahora tiene una puerta de 0,9 m al sur de la pared oeste; la silla se aparta para llegar a la consola
  - [x] goteras: 7 manchas en el techo (una en el techo de la cabina) con gota colgando, moqueta mojada y charco debajo; un vacío `N8_Gotera_0..6` en cada punto de goteo, para colgarle gotas y sonido en Unity
  - [x] humedades: 4 manchas secas en el techo, chorretones en las paredes y los paneles, moho en las cuatro esquinas, en el zócalo y en la cabina, pintura abombada (decal y burbujas de malla) y desconchones
  - [x] comprobado con una rejilla de rayos: se camina entre todas las filas; se llega a los `Spawn_estudio_*`, al escenario (`Anchor_estudio_*`), a la consola de la cabina y debajo de todas las goteras
  - [x] exportado en `herramientas\export_mapa_v3_n8\unity_prep`; capturas en `dead-frequency-unity\Capturas\mapa\n8\antes|despues`
  - [ ] en Unity: `CabinaNight.cs` (línea 273) separa los ojos de Kila 0,9 m por fila; con las filas nuevas debería ser 1,15
  - [ ] pasar a Unity (copiar, SetupAll, DFMinimapBake) y colgar gotas y sonido de los `N8_Gotera_*`

- [x] **Intro nueva entera** (29-12, ya sustituida por la intro larga): `Assets\StreamingAssets\Intro\intro.mp4`, 90 s; sustituye a la del 04-12
  - [ ] que fran la vea en el juego, con sonido
- [x] **Vídeo de la intro rehecho** (04-12, ya sustituido): `Assets\StreamingAssets\Intro\puerta.mp4` con el mapa v3 y EEVEE (11 s, 24 fps, 1280×720, H.264, sin audio; el último segundo quieto). La puerta de la fachada se abre y se entra hasta el centro del vestíbulo, mirando al pasillo este. Original en `herramientas\backup_mapa\puerta_v2.mp4`; fotogramas en `dead-frequency-unity\Capturas\intro\`. `intro_door.json`: título a los 7 s (antes 8) y pasos de 0,8 a 9,2 s. Se rehace con `DF_INTRO_EEVEE=1` y el modo `intro_door` de `build_art.py`
  - [ ] verlo en el juego (título, pasos y fundido)

## Al parar (02-12, 09:40)
- [ ] **Centrar los textos de pantalla completa** (pedido de fran; primero la pantalla de las 6 AM). Ya está escrito en `HudController` («6 AM» centrado de verdad), `TutorialTape` (caja de las cintas), `StoryGui.Wrapped` (centra por defecto) e `InterludePlayer` («clic para continuar»). **Compila, pero faltan las pruebas y las capturas de después.** Las de antes están en `Capturas\oscuro\comparar\6am_antes.png`, `cinta_antes.png` y `gameover_antes.png`.
- Traspaso actualizado en `TRASPASO_CHAT.md`.

## Minimapa del CCTV (02-12)
- [x] Con el estilo de los fusibles: trazo fino en blanco y negro sobre fondo oscuro. La planta es el contorno real de la estación, sacado de la geometría con `DFMinimapBake` (`Resources/UI/minimapa_planta.png` + `.txt`); vuelve a lanzarse si cambia el mapa. Las marcas de cámara están en su sitio real; la seleccionada en blanco, las demás en gris y más claras bajo el ratón. «TÚ» en la oficina, sin animatrónicos. La sala de grabación sale sin cámara. Prueba en `mandos` (clic en las 10 marcas). Capturas: `Capturas\oscuro\comparar\minimapa_antes.png` / `minimapa_despues.png`.

## Noches 6-10 (en curso, 02-12)
- [x] (a) *(CALMAR se retiró el 29-12, ver [[Noche 4]])* Desgaste visible de CALMAR: medidor de aguja «SINTONÍA» en la radio (×0,6 por uso; se recupera un uso cada 40 s de juego sin usarlo), y libreta de códigos: la tablilla de la mesa (mando «Libreta», con contorno). Cuando el Coro canta, el número queda apuntado solo. Pruebas en `mandos` (32 PASS).
- [x] (b) [[Noche 10]] DEAD FREQUENCY y finales: jugable, `LastNight = 10`, pruebas `n10_jefe` y `n10_noche`. Falta la cinta de R. de la 10.
- [x] (c) [[Noche 7]]: osciloscopio de la radio (R. en 1590 quieto, el impostor tiembla), y la otra voz también en las noches 8 y 9. Prueba `n7_impostor`.
- [x] (c) [[Noche 6]] en 3D, sala de control (`ControlNight`, primera versión jugable; prueba `n6_control`). Ya tiene el brillo verde del terminal y un piloto rojo en la puerta. Falta: la pletina y el mando de tracking modelados en el terminal (Blender), la llamada de R. en 1590 (opción de preguntar por 1983) y el Locutor; la puerta vigilada sigue viéndose poco.
- [x] (c) [[Noche 8]] en 3D, cabina del Estudio A (`CabinaNight`, primera versión; prueba `n8_cabina`)
- [x] (c) [[Noche 9]] en 3D, sala del transmisor (`AntenaNight`, primera versión; prueba `n9_antena`)
- [ ] Repaso de las noches 3D (6, 8 y 9): modelos que faltan (Kila; la pletina y el tracking de la 6; el magnetófono de la 8), las cintas y llamadas de R. de esas noches (antes iban por la radio de la oficina) y jugarlas a mano para ajustar la dificultad
- [ ] La cinta de R. de la [[Noche 10]]

## Preparado
- [ ] [[Plan noche 10]]: plan técnico de la noche 10 (DeadFrequencyBoss, PURGAR, corrupción por tramos) y de los finales (sin programar; espera a que acabe la tarea de textos del guion)

## Después
- [ ] Noches 6-10 según la [propuesta](https://claude.ai/artifact/67Jngvq5NokNn321Sh83g4): libreta de códigos; [[Noche 10]]; [[Noche 7]]; y las 3D ([[Noche 6]], [[Noche 8]], [[Noche 9]])
- [ ] Mapa 2 y enemigo nuevo

## Noche 8: por dónde va (1-1-2027)

Hecho y probado **solo con el bot**: sala de control, paneles enteros y salida clicando arriba, Kila escondida en el agujero, muertes con apagón y linterna que falla, sistema KILOS con ventanas y ordenador modelado en Blender. Detalle en [[Noche 8]].

- [ ] Que fran la juegue a mano: dificultad, gritos de R. y llanto de Irene.
- [ ] Publicar la 1.3: fran dijo «todavía no» (31-12).
