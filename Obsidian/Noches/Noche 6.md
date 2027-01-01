---
noche: 6
titulo: "Retransmisión"
amenazas: "8 · 7 · 6"
energia: "×1,15"
frecuencias: "1590 (R.)"
estado: jugable
tags: [noche]
---
# Noche 6 · Retransmisión

> [!warning] 1-1-2027 (fran): el terminal lleva **KILOS**, el mismo sistema que el de la [[Noche 8]], con sus propios archivos. Los cuatro bloques están en `CINTA_13-11-83` (`BLOQUE_1` a `BLOQUE_4`) y se descifran igual, con la barra de tracking dentro de la ventana. En el escritorio está [[Kila y la miel]], que da el **612**; no hace falta para acabar la noche. Código: `ControlNight.cs`, `KilosNoches.cs`. Compilado y con las pruebas automáticas pasadas ([[Pruebas]]); **sin jugar a mano.**

> [!done] 04-12-2026 (fran: «solo está el Coro» y «la cabina y el terminal son inútiles»): ahora están los tres. **CABINA**: el Locutor aparece tras el cristal (luz roja EN EL AIRE); se le echa con su frecuencia en el walkie (◀ ▶ o rueda, barra SEÑAL, mantener 1,5 s; 24 s o te saca al aire). **TERMINAL**: Kila bajo la consola (risa, dos ojos); linterna en sus ojos 1,2 s (18 s o te alcanza; mientras está, la onda del tracking salta). Descifrar un bloque recargaba CALMAR (retirado el 29-12). Sala más clara (+1 EV, luz de techo con parpadeo, linterna más ancha y fuerte). Prueba n6_control 15/15. No jugada a mano.

> [!done] 08-12-2026 (fran: «no se puede echar a Kila porque no se la ve»): Kila ya no es un par de ojos bajo el terminal. Ahora está en la vista **PANEL**: su modelo sale de detrás del extremo izquierdo del panel de señales (el rincón junto a la estantería) y se asoma inclinada, balanceándose, con los ojos encendidos y una luz tenue en la cara. Aviso: «Una risita junto al panel de señales…». Se la echa con la linterna (el ratón) encima, de la cabeza a la cintura, 1,2 s con la vista PANEL; desde otra vista no vale. Sigue: 18 s o te alcanza, y mientras está la onda del tracking salta. Captura: `Pruebas_integracion_kila\n6_control\control_kila.png`. Prueba n6_control 18/18. No jugada a mano.

#noche

- **Locutor · Kila · Coro:** 8 · 7 · 6
- **Energía:** ×1,15
- **Frecuencias:** 1590 (R.)
- **Resumen:** El Coro aguanta más la linterna cada vez; terminal del control y PARA_MIKEL.TXT.

## Lo que dice el guion
El terminal guarda el registro del 13-11-83: 64 entradas, 63 cuerpos. Charla con R. por el walkie (preguntar por el 83, por el anuncio o cortar). Después: PLANTILLA, MANTENIMIENTO, PARA_QUIEN_QUEDE.TXT (los tres tonos) y la llamada a su madre con la voz robada de Mikel. Textos: [[Dialogos]].

## En el juego (02-12-2026), primera versión 3D
- Se juega en la **sala de control** (escena del paseo, `ControlNight`; `Flow.IsWalkNight` incluye la 6). Mikel entra andando desde el vestíbulo y se sienta con cuatro vistas fijas: TERMINAL, PUERTA, PANEL y CABINA (el cristal de la sala de grabación).
- **Auditoría del terminal**: 4 bloques del registro del 13/11/83, que salen corruptos. Se descifran arrastrando el TRACKING (o con la rueda) hasta que la onda cuadra; mover el tracking hace que el Coro venga antes. Leerlos todos deja la bandera `n6_auditoria`.
- **El Coro** llega por la puerta. Con la vista en la PUERTA se le echa manteniendo la **linterna** sobre él (29-12; antes, CALMAR): 1,5 s la primera vez y 0,6 s más cada una, hasta 3,9; se le olvida a los 40 s. Si sigue ahí a los 12 s, GAME OVER. Descifrar un bloque lo devuelve a 1,5 s y lo retrasa.
- Se gana al llegar a las 6 AM (6 horas de 50 s).
- Prueba: `n6_control` (9 comprobaciones).
- Pendiente: ajustar la sala en Blender (la pletina y el mando de tracking modelados en el terminal; la puerta vigilada se ve poco y la sala está muy oscura), la llamada de R. en 1590 y el Locutor.

---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 5]] · Siguiente: [[Noche 7]] · [[00 Índice]]