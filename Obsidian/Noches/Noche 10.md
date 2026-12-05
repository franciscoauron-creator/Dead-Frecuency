---
noche: 10
titulo: "DEAD FREQUENCY (jefe)"
amenazas: "11 · 11 · 10"
energia: "×1,15"
frecuencias: "Frecuencia muerta que se mueve (PURGAR)"
estado: pendiente
tags: [noche]
---
# Noche 10 · DEAD FREQUENCY (jefe)

#noche

- **Locutor · Kila · Coro:** 11 · 11 · 10
- **Energía:** ×1,15
- **Frecuencias:** Frecuencia muerta que se mueve (PURGAR)
- **Resumen:** El transmisor toma a Mikel; corrupción 0-100 %; sintonía y PURGAR.

## Lo que dice el guion
El transmisor se enciende solo e intenta emitir usando a Mikel como portadora. Corrupción 0-100 %: localizar la frecuencia muerta que se mueve y PURGAR (invertir fase). Más corrupción: botones de puertas intercambiados, cortes de cámara. 100 % = derrota. 06:00: se evalúa si calmó al Coro en 7, 8 y 9 y si tiene los tres números en orden (finales «El sótano» y «El fémur»).

## En el juego (02-12-2026)
- Ya es jugable: `GameFlow.LastNight = 10`. Las partidas que acabaron en la 9 con la beta siguen en la 10.
- Jefe `DeadFrequencyBoss`. La **CORRUPCIÓN** se muestra arriba, en una barra blanca y negra que parpadea en rojo oscuro a partir del 75 %. Sube un 0,2 %/s, más deprisa con animatrónicos en las puertas o en la oficina.
- **Frecuencia muerta**: suena en el dial, entre 620 y 1580 kHz, y se desplaza 10 kHz cada 2-4 s. Con la radio sintonizada encima, el botón **PURGAR** quita un 18 % y la hace saltar a otro punto. Fallar la purga suma un 6 %.
- Tramos: ≥ 30 % cortes de cámara · ≥ 50 % los botones verde y rojo de las persianas se intercambian · ≥ 75 % la radio se apaga sola · 100 % GAME OVER.
- Si la noche 9 quedó sin calibrar (bandera `n9_sin_calibrar`) se empieza en el 25 %.
- Al ganarla sale el final: «El sótano» si se tienen 612, 873 y 1404; si no, «El fémur» (`Flow.EndingFor`).
- Pruebas: `n10_jefe` (15 comprobaciones) y `n10_noche` (el bot llega a las 6 AM purgando).
- Falta: la cinta de R. y la transmisión de esta noche (`CommunicationEvents` está vacío).

---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 9]] · Siguiente: — · [[00 Índice]]