---
actualizado: 2026-12-31
tags: [pruebas]
---
# Probar minijuegos a mano

Vuelve al [[00 Índice]] · [[Pruebas]] · [[Estado del proyecto]]

## Cómo se abre
Doble clic en **`D:\Juego de cloud\Probar minijuegos.lnk`**. Sale una ventana con un botón por minijuego; cada botón abre el juego compilado (`Build\Windows`) **directamente en ese minijuego, con sonido**, sin pasar por el menú ni por las noches anteriores. La noche 8 abre `Build\WindowsN8` hasta que esa versión se instale (31-12).

- **Proteger mi partida guardada** (marcada por defecto): antes de abrir el juego copia la partida y la libreta del Coro, y al cerrarlo las deja como estaban. Probar no te sube de noche, no te da banderas y no te apunta códigos.
- **En ventana**: 1600 × 900 en vez de pantalla completa.
- Para probar otro, cierra el juego con **Alt+F4**. No sigas la campaña desde el menú de ese juego: los argumentos de prueba siguen puestos y mezclarían la noche.
- Las noches de oficina empiezan con la cinta de R.: **SALTAR ▶▶** para ir al grano.
- Al ganar o perder, la noche se repite sola (no avanza a la siguiente).
- No hace falta Unity ni recompilar: usa los argumentos de arranque que ya tenía el juego. Si se recompila, el lanzador abre la versión nueva.
- Desde la 1.3 también están **el sótano con El Oyente** y su **entorno de pruebas**, que ya no salen en el menú del juego.
- Desde la consola: `herramientas\probar_minijuegos.ps1 -Lista` (lista y argumentos) o `-Abrir n9` (abre uno sin ventana).
- Script: `herramientas\probar_minijuegos.ps1`.

## Qué comprobar en cada uno
| Botón | Argumentos | Qué mirar |
|---|---|---|
| Noche 1 · Oficina básica | `-dfnight 1` | Botones verde y rojo de las persianas, luces, cámaras (CAM 6: reiniciar los fusibles), radio en 1030 y REALIMENTAR al Locutor. Llegar a las 6 AM. |
| Noche 2 · Kila | `-dfnight 2` | Kila por cualquier puerta; la llamada en 1030 (responder la irrita, callar la calma). |
| Noche 3 · El archivo (3D) | `-dfarchivo` | Flechas y pestañas para las 4 vistas, linterna sobre la cara del Coro, WALKIE con ◀ ▶ y la rueda cuando el Locutor sale en una puerta, clic en la lista del escritorio (cintas y portafolios). |
| Noche 4 · El Coro | `-dfnight 4` | Frenar al Coro con luz, buscarlo por las cámaras, darse la vuelta y darle una sobretensión a su sala; salta el fusible de la luz y todo queda a oscuras hasta reiniciarlo en la CAM 6; reiniciar las cámaras que se caen; llamada del Coro en 610 y trampa de «¿R.?» en 1570 (responder quema fusibles). |
| Noche 5 · ON AIR | `-dfnight 5` | Hacia los 24 s empieza el directo: solo funciona CAM 1A, sintonizar su frecuencia, oír los 4 dígitos y teclearlos en el panel antes de que acabe el segmento (40 s). Fallo = −5 s; 3 pérdidas de audiencia = ataque. |
| Noche 6 · Terminal y tracking (3D) | `-dfcontrol` | Clic en cada BLOQUE, arrastrar el TRACKING (o rueda) hasta que la onda cuadre y se lea. Mover el tracking adelanta al Coro; en la PUERTA, linterna sobre él (cada vez aguanta más). 12 s sin echarlo = GAME OVER. Kila se asoma por el rincón del PANEL: linterna (ratón) encima 1,2 s. |
| Noche 7 · Osciloscopio | `-dfnight 7` | Hacia los 40 s llama «¿R.?» (5 por noche): sintonizarla y mirar la onda (limpia = R. en 1590, tiembla = imitador). Buscar la frecuencia que pide y mantenerla 3 s. El Coro canta BAJA 612; la libreta se abre con la T. La llamada falsa de 1580 («abre la persiana izquierda») llega hacia la mitad de la noche. |
| Noche 8 · La sala de control (3D) | `-dfsala` | Abre `Build\Noche8Puerta` (1-1-2027, tarde), con los sonidos de la puerta, con el minijuego de [[Kila y la miel]] en el escritorio del ordenador. WASD y ratón. Clic para sentarse en la mesa, el panel del Coro o el ordenador; clic en la franja de arriba para levantarse. Buscar las tres cosas en el ordenador mientras se atiende al Locutor, se vigila al Coro y se está quieto cuando Kila se asoma. Detalle en [[Noche 8]]. |
| Noche 8 · La de la mañana del 1-1-2027 | `-dfsala -dfsombramedia` | Abre `Build\WindowsN8`, para comparar. |
| Noche 9 · Transmisor de 3 fases (3D) | `-dfantena` | Los tres deslizadores BAJA, MEDIA y ALTA hasta la zona verde. El Locutor en la puerta: su frecuencia en el walkie 1,5 s. Kila desajusta una fase: cortarla con su interruptor; si pasa de 20 s roba el walkie (buscarlo con la linterna). El Coro revienta la puerta cerrada; linterna → ALTA 1404. |
| Noche 10 · DEAD FREQUENCY | `-dfnight 10` | Barra de CORRUPCIÓN arriba; buscar la frecuencia muerta (se mueve 10 kHz cada 2-4 s) y PURGAR encima. Tramos: 30 % cortes de cámara, 50 % botones de persiana cambiados, 75 % la radio se apaga sola. |
| Noche 10 · en el 25 % | `-dfnight 10 -dfsincalibrar` | Lo mismo, pero empieza en el 25 % (noche 9 sin calibrar). |

## Limitaciones
- Lo que va por horas (la llamada falsa de la noche 7 hacia la mitad, las de 8 y 9, las 6 AM) hay que esperarlo: el lanzador no adelanta el reloj. Si hace falta, se puede añadir un argumento para adelantar eventos (necesita recompilar en Unity).
- La noche 5 en 3D (`DirectoNight`) está aparcada desde el 30-11 y no tiene botón.
- Las pruebas automáticas siguen siendo `run_tests.ps1` (ver [[Pruebas]]); el lanzador es solo para jugar a mano.

## Comprobado (03-12-2026)
Cada botón abre su minijuego sin excepciones (lo arranqué en silencio con `-dfmute` y miré una captura de cada uno). La protección de la partida se probó cambiando la partida y la libreta con el juego abierto: al cerrarlo quedaron como estaban. No lo he jugado a mano.
