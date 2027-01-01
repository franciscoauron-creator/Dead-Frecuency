---
noche: 8
titulo: "La cinta"
amenazas: "12 · 11 · 10"
energia: "×1,25"
frecuencias: "880 (emisión del 83), MEDIA 873"
estado: jugable
tags: [noche]
---
# Noche 8 · La cinta

> [!warning] 1-1-2027 (fran): en el escritorio del ordenador está [[Kila y la miel]], que da el **1404**; no hace falta para acabar la noche. El Coro ya no canta el 873: lo de abajo sobre la sombra de la noche 4 queda sustituido. Compilado y con las pruebas automáticas pasadas ([[Pruebas]]); **sin jugar a mano.**

#noche

- **Locutor · Kila · Coro:** 12 · 11 · 10
- **Energía:** ×1,25
- **Frecuencias:** 880 (emisión del 83), MEDIA 873
- **Resumen:** El Coro canta MEDIA: 873; bobina cara B.

## Lo que dice el guion
La cinta del directo, en la cabina: según avanza se oyen el saludo, el señor de la fila cuatro, «¡Que cortes!» y los golpes bajo los aplausos. Prieto canta 873. Después: cara B, y R. cuenta que encontró en Kila la cajita de Irene. Textos: [[Dialogos]].

## En el juego (1-1-2027): la sala de control del Estudio A
fran (31-12): «Me gusta la mecánica de Kila pero hay que cambiar la manera en la que se ejecuta […] te tendrás que mover por una nueva zona que será la sala de control». La cabina se ha quitado; en su pared de atrás hay un cristal y, detrás, la sala nueva. El escondite inglés del pasillo lateral (31-12) queda sustituido; se conserva abajo como antecedente.

- **Cómo se juega**: Mikel entra y la puerta se bloquea. Se anda con **WASD** y se mira con el ratón (única noche, con la T de la libreta y la F de la linterna). Tres puestos, a los que se entra con un clic: la **mesa de regidor**, el **panel del Coro** y el **ordenador**. Se sale con un clic en la franja de arriba de la pantalla, sin botón (fran). Cada puesto se ve entero en 16:9, 16:10, 21:9 y 4:3.
- **Qué hay que encontrar** en el ordenador: la grabación original de la matanza (`APLAUSOS_83`), el audio con el que hicieron la voz de Irene (`TOMA_47`) y el diario de R. (`CUADERNO_R`), que se imprime, se recoge y queda en la libreta. Los planos del sótano llevan al diario. La impresora solo tiene papel para un documento. La hora va con lo encontrado; con las tres cosas, el Locutor se despide y son las 6.
- **El Locutor** está en el escenario y cada ~45 s pide algo (aplausos, telón, micrófono o foco). Si no se le hace caso, lo anuncia («Ya subo yo») y sale a por Mikel.
- **El Coro** sale de su cortina en ~100 s; se ve en la pantalla de su panel. La sobrecarga lo devuelve y deja la sala sin luz: se reinicia en el «Panel de control» del ordenador, que va con batería.
- **Kila** (fran, 1-1): cuenta «un… dos… tres…» **escondida en el agujero del techo**, de 9 a 14 s por ronda (antes, 2,35 s hasta «pollito» y 3,7 s la ronda entera; un solo valor, `SalaControlNight.Cuenta`), con la luz apagada y la voz sorda. Mientras cuenta uno se puede mover. Al decir «pollito inglés» se asoma de golpe boca abajo, sin salir del todo, y se enciende la luz: entonces, ni moverse ni tocar el ratón. De 2 a 4 rondas y se va por encima del pladur. Con ella asomada, el Locutor y el Coro se paran. Un solo fallo y se lanza.
- **Las muertes del Locutor y del Coro** (fran, 1-1): en el instante en que salen a por ti se va la luz de todo el edificio; queda la linterna, que al momento falla; 5-8 s a oscuras oyéndolo acercarse, susto y pantalla de muerte. No tiene remedio desde que se va la luz.
- **Ajustes de fran (1-1-2027)**:
	- Al empezar sale en grande «ENCUENTRA LAS TRES PRUEBAS» unos 5 s; arriba a la derecha solo queda «PRUEBAS 0/3», que parpadea al encontrar una. En el ordenador, la cuenta solo sale al encontrarla.
	- La puerta espera de 1,5 a 2,5 s después de entrar y se cierra despacio. Si Mikel la cruza, se para.
	- Kila sigue aunque haya saltado la luz. Cuenta un tiempo al azar; sale del agujero, se agarra al techo por fuera con las manos, mira a los lados y vuelve a contar.
	- La luz tarda 8 s en volver (antes 4). Cuando alguien llega hasta Mikel, tarda de 1 a 3 s en matarlo.
	- De cerca, la linterna ya no le quema la cara a Kila: se ven las grietas y las lágrimas.
	- Mikel coge la linterna justo detrás del cabezal, con los cinco dedos alrededor (`herramientas/mikel_brazos.py`). Vale para todas las noches con linterna.
	- Fotos: ![[noche8_ajustes.jpg]] ![[noche8_mano_agarre.jpg]]
- **KILOS** es el sistema del ordenador: arranque, escritorio en color, «Inicio», ventanas que se arrastran, se guardan y se cierran, explorador, reproductor, visor, papelera e impresora. Aire de los sistemas de ventanas de principios de los 2000, con **todo propio** (nombre, logo, iconos, fondo y sonidos). A partir de las 2 AM se va torciendo un poco. Aviso: un sistema así en 1991, con archivos de 1980-83, es un anacronismo que fran ya conoce.
- **El ordenador** está modelado en Blender, sin Meshy: `Arte/nuevo/scripts/ordenador_modelo.py` y `ordenador_texturas.py`; los iconos y fondos, `kilos_dibujos.py`.
- **El 873** se canta solo si se cazó la sombra en la noche 4 (`coro_sombra_media`).
- **Código**: `SalaControlNight.cs`, `Kilos.cs` (lógica), `KilosPinta.cs` (dibujo), `Render/DFTubo.shader` (cristal), `SalaBot.cs` y `SalaControlTest.cs`. La sala la monta `DFSalas.InstalarControlA` (`Editor/DFControlA.cs`).
- **Fotos**: ![[noche8_sistema.jpg]] ![[noche8_ordenador.jpg]] ![[noche8_kila.jpg]] ![[noche8_sustos.jpg]] ![[noche8_puestos.jpg]]
- **Estado**: probado solo con el bot; **sin jugar a mano**. Pendiente de fran: los gritos de R. y el llanto de Irene.

## Antes (31-12-2026, sustituido): el escondite inglés en el pasillo
fran: «quiero cambiar las noches de minijuego […] que sea diferente a las noches normales pero que no pierda lógica y su toque de miedo». Eligió «un miedo distinto por noche». Esta es la primera; 3, 6, 7 y 9 siguen igual.

- **Qué hace el jugador**: en la cabina pone la cinta con un clic, sale por la puerta de la cabina y baja por el **pasillo lateral**, junto a las siete filas, hasta las puertas del auditorio, de donde vienen los golpes. Un clic en la marca del suelo (contorno de siempre) = un paso; son 12. Solo ratón, y la T para la libreta.
- **Kila** es la única enemiga. Cuenta de espaldas («un, dos, tres») y se gira: entonces no se puede mover el ratón ni pulsar. Desde el último «tres» hasta que mira hay 1,75 s (el último segundo, ya con las luces encendidas), más de lo que dura un paso ya empezado. El temblor de la mano no cuenta (1,8 % de la altura de la pantalla).
- **Fallos**: el primero la trae a 3,7 m, el segundo a 2 m y con el tercero alcanza a Mikel (GAME OVER). Viene andando, con golpe de sonido, y no hay ningún texto que explique la regla. Dejar pasar 16 s de cuenta sin avanzar también es un fallo (mientras se gira o mira no suma). Si está cerca y Mikel avanza, ella se aparta andando por delante.
- **Desde la mitad** ya no cuenta: solo suena su cajita de música, que se para justo antes de girarse, con ritmo irregular.
- **La cinta** es la última emisión de R. y el Locutor (fran, 31-12: «que termine mal, discutiendo R. y gritando al Locutor, y que al final se escuche un golpe, aplausos y que el Locutor diga gracias»). Tres tramos que avanzan con los pasos: una noche normal, se tuerce y la discusión. Textos en [[Dialogos]]. Baja mientras Kila cuenta y casi calla en el silencio que avisa; un grito solo empieza si acaba antes, y la cajita sigue sonando hasta entonces. Quien va deprisa se salta las frases de adorno; quien va despacio oye ruido de cinta. Oírla entera deja `n8_cara_a`. Audio seguido: ![[noche8_emision.wav]]
- **Las puertas**: termina la discusión, un golpe junto al micro, un segundo sin R., aplausos iguales con golpes debajo y «Eso no son aplausos». Luego paran los golpes, Kila se va andando por el vestíbulo, suena la cara B («Gracias, R. Desde ahora el programa es mío…»), y queda una sola respiración. Nadie sale de ninguna puerta.
- **El Coro no se ve nunca** (fran, 31-12: «no quiero que por la cara el coro aparezca, te diga los números y se vaya; quiero que tengas que cumplir alguna condición»). Si en la noche 4 se cazó su sombra (bandera `coro_sombra_media`), en la segunda mitad **Prieto canta 873 de fondo**, desde la oscuridad del escenario. Mientras canta, Mikel se queda escuchando y la cajita de Kila sigue: se para un rato después, así que la señal no se tapa. La frase queda escrita y, con la libreta abierta (T), la cuenta de Kila espera. Al ganar queda `coro_media`. Sin la sombra, la noche se termina igual, sin número. La condición se lee en un solo sitio: `CabinaNight.SombraCazada`.
- **La hora** va con el recorrido: 12 AM en la cabina, 5 AM en las puertas y 6 AM al terminar.
- **Fuera**: tensión, empalme, ojos en las butacas y el Coro en la puerta.
- **Voces nuevas** (Piper, sin ElevenLabs): `n8_kila_un`, `n8_kila_dos`, `n8_kila_tres`; la emisión, `n8_em_00` a `16`, con golpe, aplausos y ruido de cinta sintetizados (guiones en `herramientas/voces/emision_n8`). No hay risas grabadas, solo el subtítulo. **Los gritos de R. son lo más flojo**: suben de volumen y tono, pero Piper no actúa; falta que fran diga si valen o se graban con una voz real.
- **Código**: `Scripts/Night/CabinaNight.cs` (el movimiento de Kila está en un solo sitio: `KilaWalk`, `KilaMoving`, `Face` y `BeginTurn`); prueba en `CabinaTest.cs` (`n8_cabina`). Medidas de la sala: `Editor/DFEstudioPlano.cs`.
- **Dónde está**: `Build\WindowsN8`. No está instalada en `Build\Windows`. **Sin jugar a mano.**
- **Luz**: a oscuras mientras Kila cuenta (solo su silueta, la linterna y los carteles de SALIDA); al girarse se encienden todas las del estudio, y al volverse se apagan (`CabinaNight.Luces`). La linterna sigue al ratón.
- **Animación nueva de Kila** (1.3): `Marcha.Clavar` la deja sin respirar ni mover la cabeza desde que se gira hacia Mikel hasta que se vuelve (`CabinaNight.BeginTurn`).
- **Vídeo de referencia de la cinta** (fran, para buscar el sonido): clic en 2,0 s, corte a las puertas en 5,4 s y parada en 6,9 s; dura 8,9 s. Hoy no se mueve nada en la consola, al ponerla suena un interruptor corto y al pararla, nada. Se graba con `CabinaVideo.cs` (`-dfcabinavideo`) y `herramientas\noche8_cinta_video.py`. ![[noche8_cinta.mp4]]
- **Pendiente**: la sombra de la noche 4 la hace otro hilo; hasta que se junte con esta versión, en la campaña no se consigue el 873. Además, no hay magnetófono modelado en la consola ni hojas en el hueco de las puertas.

## Estudio A para esta noche (04-12-2026, Blender)
- Butacas más separadas (filas cada 1,15 m y pasillo central de 1,6 m), puerta nueva en la cabina (pared oeste, al sur) y humedades: goteras con charco, chorretones, moho y pintura abombada. Detalle en [[Pendientes]].
- Puntos de goteo: `N8_Gotera_0..6` (el 6 está en el techo de la cabina). Exportación: `herramientas\export_mapa_v3_n8\unity_prep`.
- Al pasarlo a Unity: en `CabinaNight` los ojos de Kila se separan 0,9 m por fila; ahora las filas están a 1,15 m. (Ya no aplica: los ojos se quitaron el 31-12.)

---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 7]] · Siguiente: [[Noche 9]] · [[00 Índice]]

## Retoques del 1-1-2027 por la tarde (compilado y probado con el bot, sin jugar a mano)

Versión en `Build\Noche8Puerta` (rama `claude/project-thread-688d1j`), con el minijuego de [[Kila y la miel]], los sonidos nuevos (también los de la puerta) y la lámpara de la oficina. Botón propio en [[Probar minijuegos]]; la de la mañana sigue en `Build\WindowsN8`.

- **Linterna** (fran: «baja el hombro… que lo cojo de un punto medio»): el antebrazo entra como antes de la mañana; la mano va a mitad del mango. La manga ya no sale mordida. ![[juego_mano_linterna.jpg]]
- **Coro** (fran: «que se le escuche solo cuando está ya en la última fase y a lo lejos»): el panel es mudo. Canta en el archivo desde `coroP` 0,75 (quedan 25 s para que salga), entra poco a poco y se corta al sobrecargar. Medido: entre −26 y −27 dB en el panel, el ordenador y la puerta; desde el ordenador el bot lo echa a los 10 s. Calla durante el canto del 873, que ya no sale en una partida normal. Prueba: `n8_lejos` (sola y con sonido).
- **Pasillo de azulejos** (pasillo este, de la oficina al archivo): una luz más en el tubo encendido, `PasilloLuz.cs`, a 200 candelas. La imagen sale un 40-45 % más clara y el fondo sigue negro. ![[juego_pasillo_antes_despues.jpg]]
- **Butacas del Estudio A**: aprobadas por fran **para todas las noches**. 74, de cuatro variantes y con tres detalles según la distancia (`herramientas/butacas.py`). `DFButacas.cs` las pone en `Noche` y `Paseo`; las viejas (`st2_seats`) no se dibujan, pero conservan su colisión, así que los caminos no cambian. Ocupan lo mismo que las viejas, con 1 cm de diferencia. Mismos fps y misma luz en la CAM 1A (por esa cámara casi no se ven, como antes). Se han escondido 7 abrigos planos que atravesaban los respaldos nuevos. ![[juego_butacas_linterna.jpg]] ![[juego_butacas_linterna_antes.jpg]]
- **Fondo del menú**: `menu_bg.jpg` sigue con las butacas viejas. Propuesta, **sin poner**, a la espera de fran: ![[menu_fondo_propuesta.jpg]]
