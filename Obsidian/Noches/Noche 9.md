---
noche: 9
titulo: "Cierre de emisión"
amenazas: "14 · 13 · 12"
energia: "×1,3"
frecuencias: "1590 (R.: PURGAR), ALTA 1404"
estado: jugable
tags: [noche]
---
# Noche 9 · Cierre de emisión

> [!done] 04-12-2026 (fran): la puerta va en el hueco real de la sala (se busca el marco; bisagra en una jamba). Avisos del Locutor: pasos por el pasillo 6 s antes, su voz al llegar, golpes con la puerta cerrada, voz/acople con ella abierta; estática del walkie que se limpia al acercarte a su onda y **barra SEÑAL**. Más luz (+0,9 EV, luz junto a la puerta, linterna más fuerte). Si en la [[Noche 7]] imprimiste el plano o el informe falso, Mikel lo comenta al llegar; con el registro verdadero, al cantar ALTA te recuerda apuntarlo. Prueba n9_antena 17/17. No jugada a mano.

#noche

- **Locutor · Kila · Coro:** 14 · 13 · 12
- **Energía:** ×1,3
- **Frecuencias:** 1590 (R.: PURGAR), ALTA 1404
- **Resumen:** R. explica PURGAR; el Coro canta ALTA: 1404; aviso de asalto conjunto.

## Lo que dice el guion
R. le llama Mikel por primera vez y confiesa que reconoció la llamada falsa y calló. El parte técnico de Prieto (1983), junto al transmisor, da la idea de purgar: la misma onda, del revés. Cubero canta 1404. Después: última transmisión de R. y el fuelle bajo el suelo. Textos: [[Dialogos]].

## Sala del transmisor (mapa v2, 02-12, en Blender)
La sala de la antena (`room_antena_v2` en `build_art.py`; `DF_MAPA=old` vuelve a la anterior) ya está preparada para la calibración de tres fases. Mismas medidas (7 × 6 × 3,6 m), la misma puerta al vestíbulo, el mismo nodo del paseo y la CAM 5 en el mismo sitio.
- **Transmisor** de onda media de los 80 contra la pared sur: 4 armarios (EXCITADOR, FASES, ETAPA FINAL, ALIMENTACIÓN), válvulas encendidas tras cristal, relojes de aguja y el rótulo «TRANSMISOR ONDA MEDIA 1030 kHz 10 kW».
- **Panel de fases** (armario FASES): tres relojes con zona verde y tres deslizadores BAJA · MEDIA · ALTA. Los mandos se llaman `tx_fase_<baja|media|alta>_mando` y se mueven en vertical (de 1,07 a 1,43 m de altura); las agujas se llaman `tx_fase_<…>_aguja`. Marcadores para Unity: `N9_Fase_BAJA/MEDIA/ALTA` (centro de cada mando) y `N9_Aguja_BAJA/MEDIA/ALTA` (eje de giro de cada aguja; la malla sale aplanada, así que hay que girarla sobre ese punto).
- **Punto fijo de Mikel**: `N9_Vista_Fases`, `N9_Vista_Puerta` y `N9_Vista_Escalera` comparten posición y cada uno mira a lo suyo (la −Z del marcador es la dirección de la vista, como en las cámaras).
- Además: racks, cableado hasta una bandeja del techo, panel de la antena (ROE y selector), mesa de control con micro, escalera de gato a la cubierta con trampilla, calendario de diciembre de 1991, carteles «1030 kHz OM», «PELIGRO ALTA TENSIÓN» y «ACCESO A LA ANTENA».
- Falta pasarlo a Unity y programar el minijuego. Capturas: `dead-frequency-unity\Capturas\mapa\antes|despues\transmisor_*.png`.

## En el juego (02-12-2026), rehecha según fran
- Sala del transmisor (`AntenaNight`). **Dos vistas**: TRANSMISOR y PUERTA. Mirando a la puerta, un clic acerca a Mikel a ella; ya cerca, un clic en la puerta la cierra o la abre; con el ratón en el borde de abajo se vuelve atrás.
- **Calibración** (como antes): tres deslizadores BAJA, MEDIA y ALTA. Con 3 calibraciones queda `n9_calibrado`; si no, la [[Noche 10]] empieza en el 25 %.
- **El Locutor** en la puerta: se le echa encontrando **su frecuencia en el walkie** (abajo a la derecha: ◀ ▶ y la rueda) y manteniéndola 1,5 s. Con la puerta cerrada hay 25 s; abierta, 13 s (29-12: de 8 a 11 porque ahora llega andando, y a 13 por el tiempo que se lleva la linterna del Coro).
- **La puerta no puede quedarse cerrada**: si llega el Coro con ella cerrada, la revienta (queda rota 40 s) y además hay que echarlo con la linterna (cada vez aguanta más). El **ALTA 1404** se oye de fondo si se deshizo su sombra en la [[Noche 5]].
- **Kila**: entra riendo, corre a un armario de válvulas y desajusta la aguja de una fase. **Nunca mata.** Se la echa cortando un momento esa fase con su interruptor (ON/OFF), y esa fase pierde lo avanzado. Si se la deja más de 20 s, **roba el walkie** y lo esconde por la sala: hay que encontrarlo con la linterna y hacerle clic.
- Ya no hay escalera.
- Prueba: `n9_antena` (14 comprobaciones).
---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 8]] · Siguiente: [[Noche 10]] · [[00 Índice]]

> [!warning] 1-1-2027 (fran): el 1404 ya no se consigue aquí; sale de [[Kila y la miel]], en la [[Noche 8]]. Lo que sigue queda sustituido.

> [!warning] 31-12-2026 (fran): el Coro ya no canta el 1404 al echarlo. Se oye de fondo, sin que aparezca, solo si se deshizo su sombra en la [[Noche 5]]. Suena dos veces, y mientras no llega nadie.
