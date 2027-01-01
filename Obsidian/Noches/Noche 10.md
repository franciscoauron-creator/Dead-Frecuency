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
Cinta: «No me quedan cintas. Solo la de ella, y esa no la toco.» La señal habla con la voz de Mikel al 30, 50, 75 y 90 % de corrupción; el Locutor se despide de la temporada. Al 100 %, Mikel presenta el programa. 06:00: final «El sótano» con 612, 873 y 1404; si no, «El fémur». Textos: [[Dialogos]].

## En el juego (02-12-2026)
- Ya es jugable: `GameFlow.LastNight = 10`. Las partidas que acabaron en la 9 con la beta siguen en la 10.
- Jefe `DeadFrequencyBoss`. La **CORRUPCIÓN** se muestra arriba, en una barra blanca y negra que parpadea en rojo oscuro a partir del 75 %. Sube un 0,2 %/s, más deprisa con animatrónicos en las puertas o en la oficina.
- **Frecuencia muerta**: suena en el dial, entre 620 y 1580 kHz, y se desplaza 10 kHz cada 2-4 s. Con la radio sintonizada encima, el botón **PURGAR** quita un 18 % y la hace saltar a otro punto. Fallar la purga suma un 6 %.
- Tramos: ≥ 30 % cortes de cámara · ≥ 50 % los botones verde y rojo de las persianas se intercambian · ≥ 75 % la radio se apaga sola · 100 % GAME OVER.
- 29-12: cuadro de cámaras y Coro suelto, como en la [[Noche 4]], apagón incluido. Desgaste de fusibles ×0,7 (antes 1,15).
- **El Operador** (29-12, instalado en `Build\Windows` el 30-12, 02:22): con el mismo ritmo que en la [[Noche 4]], pero empieza a tirar cámaras a la 1:00 (allí, hacia la 1:20). Con sus valores de partida el bot perdía siempre (0 de 4); con los actuales gana 5 de 6.
- Si la noche 9 quedó sin calibrar (bandera `n9_sin_calibrar`) se empieza en el 25 %.
- Al ganarla sale el final: «El sótano» si se tienen 612, 873 y 1404; si no, «El fémur» (`Flow.EndingFor`).
- Pruebas: `n10_jefe` (15 comprobaciones) y `n10_noche` (el bot llega a las 6 AM purgando).
- 29-12-2026: ya tiene cinta de R. (`briefing_n10`) y voces de la señal y del Locutor.

---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 9]] · Siguiente: — · [[00 Índice]]